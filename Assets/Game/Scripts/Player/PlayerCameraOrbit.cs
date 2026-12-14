using Cinemachine;
using UnityEngine;
using Zenject;

[RequireComponent(typeof(CinemachineVirtualCamera))]
[DefaultExecutionOrder(-100)]
public sealed class PlayerCameraOrbit : MonoBehaviour
{
    [SerializeField] private float _sensitivity = 0.12f;
    [SerializeField] private float _aimSensitivity = 0.055f;
    [SerializeField] private float _aimDistance = 2.2f;
    [SerializeField] private float _aimFieldOfView = 42f;
    [SerializeField] private float _blendSpeed = 12f;
    [SerializeField] private float _pivotHeight = 1.15f;
    [SerializeField] private Vector2 _pitchLimits = new Vector2(-40f, 65f);

    private IGameInput _input;
    private CinemachineVirtualCamera _camera;
    private Cinemachine3rdPersonFollow _body;
    private Transform _follow;
    private Transform _lookAt;
    private Transform _pivot;
    private float _yaw;
    private float _pitch;
    private float _defaultDistance;
    private float _defaultFieldOfView;

    [Inject]
    private void Construct(IGameInput input) => _input = input;

    private void Start()
    {
        _camera = GetComponent<CinemachineVirtualCamera>();
        _body = _camera.GetCinemachineComponent<Cinemachine3rdPersonFollow>();
        _follow = _camera.Follow;
        _lookAt = _camera.LookAt;
        _yaw = _follow.eulerAngles.y;
        _defaultDistance = _body.CameraDistance;
        _defaultFieldOfView = _camera.m_Lens.FieldOfView;
        _pivot = new GameObject("Camera orbit pivot").transform;
        _camera.Follow = _pivot;
        _camera.LookAt = null;
        UpdatePivot();
    }

    private void Update()
    {
        if (Time.timeScale == 0f)
            return;

        if (_input.ReleaseCursorPressed)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (Application.isFocused && _input.CaptureCursorPressed)
        {
            CaptureCursor();
        }
    }

    private void LateUpdate()
    {
        bool aiming = Cursor.lockState == CursorLockMode.Locked && _input.IsAiming;
        Vector2 look = Cursor.lockState == CursorLockMode.Locked ? _input.Look : Vector2.zero;
        float sensitivity = aiming ? _aimSensitivity : _sensitivity;
        _yaw = Mathf.Repeat(_yaw + look.x * sensitivity, 360f);
        _pitch = Mathf.Clamp(_pitch - look.y * sensitivity, _pitchLimits.x, _pitchLimits.y);
        float blend = 1f - Mathf.Exp(-_blendSpeed * Time.unscaledDeltaTime);
        _body.CameraDistance = Mathf.Lerp(
            _body.CameraDistance, aiming ? _aimDistance : _defaultDistance, blend);
        _camera.m_Lens.FieldOfView = Mathf.Lerp(
            _camera.m_Lens.FieldOfView, aiming ? _aimFieldOfView : _defaultFieldOfView, blend);
        UpdatePivot();
    }

    private void UpdatePivot()
    {
        _pivot.SetPositionAndRotation(
            _follow.position + Vector3.up * _pivotHeight, Quaternion.Euler(_pitch, _yaw, 0f));
    }

    private static void CaptureCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void OnDestroy()
    {
        if (_camera != null)
        {
            _camera.Follow = _follow;
            _camera.LookAt = _lookAt;
        }

        if (_pivot != null)
            Destroy(_pivot.gameObject);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
