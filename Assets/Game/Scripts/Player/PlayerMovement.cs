using UnityEngine;
using Zenject;

[RequireComponent(typeof(CharacterController))]
public sealed class PlayerMovement : MonoBehaviour
{
    [SerializeField, Min(0f)] private float _moveSpeed = 5f;
    [SerializeField, Min(0f)] private float _turnSpeed = 540f;
    [SerializeField] private float _gravity = -20f;
    [SerializeField] private float _groundedVelocity = -2f;

    private CharacterController _controller;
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
    }

    private void Update()
    {
        float deltaTime = Time.deltaTime;
        Vector2 move = _input.Move;

        Vector3 forward = Vector3.ProjectOnPlane(
            _cameraTransform.forward, Vector3.up).normalized;
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        Vector3 direction = Vector3.ClampMagnitude(
            forward * move.y + right * move.x, 1f);

        if (_controller.isGrounded && _verticalVelocity <= 0f)
            _verticalVelocity = _groundedVelocity;
        else
            _verticalVelocity += _gravity * deltaTime;

        Vector3 velocity = direction * _moveSpeed
            + Vector3.up * _verticalVelocity;
        _controller.Move(velocity * deltaTime);

        Vector3 facing = _input.IsAiming ? forward : direction;
        if (facing.sqrMagnitude > 0f)
        {
            Quaternion target = Quaternion.LookRotation(facing, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, target, _turnSpeed * deltaTime);
        }
    }
}