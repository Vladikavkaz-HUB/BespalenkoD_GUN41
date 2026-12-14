using UnityEngine;
using Zenject;

[RequireComponent(typeof(CombatHud))]
public sealed class ArenaMinimap : MonoBehaviour
{
    [SerializeField] private LayerMask _geometryMask = 1;
    [SerializeField] private MeleeEnemy[] _enemies;
    [SerializeField] private Vector3 _keycard = new Vector3(3.5f, 0f, 9.5f);
    [SerializeField] private Vector3 _extraction = new Vector3(0f, 0f, 21f);
    [SerializeField, Min(1f)] private float _localRadius = 13f;
    [SerializeField, Min(1f)] private float _arenaRadius = 26f;
    [SerializeField, Min(1f)] private float _cameraHeight = 32f;

    private Camera _camera;
    private RenderTexture _map;
    private Transform _player;
    private IGameInput _input;
    private bool _expanded;

    [Inject]
    private void Construct(IGameInput input) => _input = input;

    private void Start()
    {
        _player = GetComponent<CombatHud>().PlayerHealth.transform;
        var overhead = new GameObject("Minimap camera");
        overhead.transform.SetParent(transform, true);
        _map = new RenderTexture(384, 384, 16) { name = "Minimap view" };
        _camera = overhead.AddComponent<Camera>();
        _camera.orthographic = true;
        _camera.clearFlags = CameraClearFlags.SolidColor;
        _camera.backgroundColor = new Color(0.10f, 0.13f, 0.16f);
        _camera.cullingMask = _geometryMask;
        _camera.targetTexture = _map;
        _camera.allowHDR = false;
        _camera.allowMSAA = false;
        _camera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        UpdateCamera();
    }

    private void LateUpdate()
    {
        if (_input.MapPressed && Time.timeScale > 0f)
            _expanded = !_expanded;
        UpdateCamera();
    }

    private void UpdateCamera()
    {
        Vector3 center = _expanded ? Vector3.zero : _player.position;
        _camera.transform.position = new Vector3(center.x, _cameraHeight, center.z);
        _camera.orthographicSize = _expanded ? _arenaRadius : _localRadius;
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || Time.timeScale == 0f || _map == null)
            return;

        float size = _expanded ? Mathf.Min(Screen.width, Screen.height) * 0.72f :
            Mathf.Min(150f, Screen.width * 0.25f);
        var rect = _expanded ? new Rect((Screen.width - size) / 2f, (Screen.height - size) / 2f, size, size)
            : new Rect(Screen.width - size - 12f, 30f, size, size);
        GUI.DrawTexture(rect, _map);
        Color previous = GUI.color;
        if (_enemies != null)
        {
            foreach (MeleeEnemy enemy in _enemies)
                if (enemy != null && enemy.isActiveAndEnabled &&
                    (_expanded || (enemy.transform.position - _player.position).sqrMagnitude <= _localRadius * _localRadius))
                    DrawMarker(rect, enemy.transform.position, new Color(1f, 0.25f, 0.2f), false);
        }
        DrawMarker(rect, _keycard, Color.yellow, true);
        DrawMarker(rect, _extraction, Color.green, true);
        Vector2 position = MapPoint(rect, _player.position, true);
        Matrix4x4 matrix = GUI.matrix;
        GUIUtility.RotateAroundPivot(_player.eulerAngles.y, position);
        GUI.color = Color.cyan;
        GUI.DrawTexture(new Rect(position.x - 2f, position.y - 7f, 4f, 12f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(position.x - 5f, position.y - 4f, 10f, 3f), Texture2D.whiteTexture);
        GUI.matrix = matrix;
        GUI.color = previous;
        if (_expanded)
            GUI.Box(new Rect(rect.x, rect.yMax + 3f, size, 37f), "Blue: player   Red: enemies\nYellow: keycard   Green: exit");
    }

    private void DrawMarker(Rect rect, Vector3 world, Color color, bool pinToEdge)
    {
        Vector3 viewport = _camera.WorldToViewportPoint(world);
        if (!pinToEdge && (viewport.x < 0f || viewport.x > 1f || viewport.y < 0f || viewport.y > 1f))
            return;

        Vector2 point = MapPoint(rect, world, pinToEdge);
        GUI.color = color;
        GUI.DrawTexture(new Rect(point.x - 3f, point.y - 3f, 6f, 6f), Texture2D.whiteTexture);
    }

    private Vector2 MapPoint(Rect rect, Vector3 world, bool clamp)
    {
        Vector3 viewport = _camera.WorldToViewportPoint(world);
        float x = clamp ? Mathf.Clamp(viewport.x, 0.035f, 0.965f) : viewport.x;
        float y = clamp ? Mathf.Clamp(viewport.y, 0.035f, 0.965f) : viewport.y;
        return new Vector2(rect.x + x * rect.width, rect.y + (1f - y) * rect.height);
    }

    private void OnDestroy()
    {
        if (_camera != null)
            _camera.targetTexture = null;
        if (_map != null)
        {
            _map.Release();
            Destroy(_map);
        }
    }
}
