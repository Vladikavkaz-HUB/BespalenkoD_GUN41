using UnityEngine;
using Zenject;

[RequireComponent(typeof(CharacterController))]
public sealed class PlayerMovement : MonoBehaviour
{
    [SerializeField, Min(0f)] private float _moveSpeed = 5f;
    [SerializeField, Min(0f)] private float _turnSpeed = 540f;
    [SerializeField] private float _gravity = -20f;
    [SerializeField] private float _groundedVelocity = -2f;

    [SerializeField, Min(0f)] private float _sprintSpeed = 7.5f;
    [SerializeField, Min(0f)] private float _crouchSpeed = 2.4f;
    [SerializeField, Min(0f)] private float _jumpHeight = 1.15f;
    [SerializeField, Range(0.5f, 1f)] private float _crouchHeightRatio = 0.6f;
    [SerializeField] private LayerMask _groundMask = Physics.DefaultRaycastLayers;

    private CharacterController _controller;
    private float _standingHeight;
    private Vector3 _standingCenter;
    private bool _isCrouched;
    private IGameInput _input;
    private Transform _cameraTransform;
    private float _verticalVelocity;

    [Inject]
    private void Construct(
        IGameInput input,
        [Inject(Id = GameplayInstaller.CameraId)] Transform cameraTransform)
    {
        _input = input;
        _cameraTransform = cameraTransform;
    }

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _standingHeight = _controller.height;
        _standingCenter = _controller.center;
    }

    private void Update()
    {
        float deltaTime = Time.deltaTime;
        if (deltaTime <= 0f)
            return;

        UpdateStance();
        Vector2 move = _input.Move;

        Vector3 forward = Vector3.ProjectOnPlane(
            _cameraTransform.forward, Vector3.up).normalized;
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        Vector3 direction = Vector3.ClampMagnitude(
            forward * move.y + right * move.x, 1f);

        if (_controller.isGrounded && _verticalVelocity <= 0f)
        {
            _verticalVelocity = !_isCrouched && _input.JumpPressed
                ? Mathf.Sqrt(-2f * _gravity * _jumpHeight)
                : _groundedVelocity;

            Vector3 center = transform.TransformPoint(_controller.center);
            if (Physics.Raycast(center, Vector3.down, out RaycastHit ground,
                    _controller.height * 0.5f + _controller.skinWidth, _groundMask,
                    QueryTriggerInteraction.Ignore) &&
                Vector3.Angle(ground.normal, Vector3.up) <= _controller.slopeLimit)
                direction = Vector3.ProjectOnPlane(direction, ground.normal);
        }
        else
            _verticalVelocity += _gravity * deltaTime;

        float speed = _isCrouched ? _crouchSpeed :
            _input.SprintHeld && !_input.IsAiming ? _sprintSpeed : _moveSpeed;
        Vector3 velocity = direction * speed
            + Vector3.up * _verticalVelocity;
        _controller.Move(velocity * deltaTime);

        Vector3 facing = _input.IsAiming ? forward : Vector3.ProjectOnPlane(direction, Vector3.up);
        if (facing.sqrMagnitude > 0f)
        {
            Quaternion target = Quaternion.LookRotation(facing, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, target, _turnSpeed * deltaTime);
        }
    }

    private void UpdateStance()
    {
        bool crouch = _input.CrouchHeld;
        if (crouch == _isCrouched)
            return;

        if (!crouch)
        {
            Vector3 center = transform.TransformPoint(_controller.center);
            float raise = _standingHeight - _controller.height;
            Vector3 top = center + Vector3.up * (_controller.height * 0.5f - _controller.radius);
            float radius = Mathf.Max(0.01f, _controller.radius - _controller.skinWidth);
            if (Physics.SphereCast(top, radius, Vector3.up, out _, raise,
                    _groundMask, QueryTriggerInteraction.Ignore))
                return;
        }

        _isCrouched = crouch;
        _controller.height = crouch ? Mathf.Max(_controller.radius * 2f,
            _standingHeight * _crouchHeightRatio) : _standingHeight;
        _controller.center = _standingCenter - Vector3.up *
            ((_standingHeight - _controller.height) * 0.5f);
    }
}
