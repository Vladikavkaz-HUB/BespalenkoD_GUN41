using DG.Tweening;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(CombatHud), typeof(ArenaRound))]
public sealed class ArenaLayout : MonoBehaviour
{
    private string _objective;
    [SerializeField] private Vector3 _keyPosition = new Vector3(3.5f, 0.5f, 9.5f);
    [SerializeField] private Vector3 _exitPosition = new Vector3(0f, 0.5f, 21f);
    private CombatHud _hud;
    private ArenaRound _round;
    private Transform _geometry;
    private GameObject _key;
    private Transform _innerDoor;
    private Transform _outerDoor;
    private bool _hasKey;
    private bool _innerOpened;
    private bool _outerOpened;

    private void Start()
    {
        _hud = GetComponent<CombatHud>();
        _round = GetComponent<ArenaRound>();
        _geometry = new GameObject("Arena zones").transform;
        _geometry.SetParent(transform, true);

        AddPartition(-10f, new Color(0.35f, 0.52f, 0.69f));
        AddPartition(15f, new Color(0.49f, 0.38f, 0.25f));
        _innerDoor = Cube("Security door", new Vector3(0f, 1.65f, -10f),
            new Vector3(4f, 3.3f, 0.6f), new Color(0.2f, 0.55f, 0.82f), true).transform;
        _outerDoor = Cube("Extraction gate", new Vector3(0f, 1.65f, 15f),
            new Vector3(4f, 3.3f, 0.6f), new Color(0.78f, 0.43f, 0.13f), true).transform;
        _key = Cube("Keycard", _keyPosition, new Vector3(0.48f, 0.18f, 0.3f), Color.yellow, false);
        _key.transform.DORotate(new Vector3(0f, 360f, 0f), 2f, RotateMode.FastBeyond360)
            .SetEase(Ease.Linear).SetLoops(-1).SetLink(_key);
        Cube("Extraction", _exitPosition, new Vector3(2f, 0.15f, 2f), Color.green, false);

        AddLight("Staging light", new Vector3(0f, 4f, -16f), new Color(0.45f, 0.7f, 1f));
        AddLight("Extraction light", new Vector3(0f, 4f, 20f), new Color(1f, 0.66f, 0.35f));
        ShowObjective("Arena: defeat both enemies and pick up the keycard");
    }

    private void Update()
    {
        if (Time.timeScale == 0f || !_hud.PlayerHealth.isActiveAndEnabled)
            return;

        Vector3 position = _hud.PlayerHealth.transform.position;
        if (!_innerOpened && Near(position, _innerDoor.position, 3f))
        {
            _innerOpened = true;
            Open(_innerDoor);
        }

        if (!_hasKey && Near(position, _keyPosition, 1.3f))
        {
            _hasKey = true;
            _key.transform.DOScale(Vector3.zero, 0.2f).SetLink(_key)
                .OnComplete(() => _key.SetActive(false));
            ShowObjective("Keycard acquired. Clear the arena and head north");
        }

        if (_hasKey && _round.ArenaCleared && !_outerOpened &&
            Near(position, _outerDoor.position, 3f))
        {
            _outerOpened = true;
            Open(_outerDoor);
            ShowObjective("Extraction open. Enter the green marker");
        }

        if (_outerOpened && Near(position, _exitPosition, 1.5f))
            _round.CompleteExtraction();
    }

    private void ShowObjective(string text) => _objective = text;

    private void OnGUI()
    {
        if (Time.timeScale > 0f && !string.IsNullOrEmpty(_objective))
            GUI.Box(new Rect(12f, 35f, Mathf.Min(380f, Screen.width - 24f), 25f), _objective);
    }

    private static bool Near(Vector3 a, Vector3 b, float radius) =>
        new Vector2(a.x - b.x, a.z - b.z).sqrMagnitude <= radius * radius;

    private static void Open(Transform door)
    {
        var obstacle = door.GetComponent<NavMeshObstacle>();
        var body = door.GetComponent<Rigidbody>();
        float elevation = body.position.y;
        DOTween.To(() => elevation, height =>
            {
                elevation = height;
                Vector3 p = body.position;
                body.MovePosition(new Vector3(p.x, height, p.z));
            }, 5.2f, 0.8f).SetUpdate(UpdateType.Fixed).SetEase(Ease.InOutSine)
            .SetLink(door.gameObject).OnComplete(() => obstacle.enabled = false);
    }

    private void AddPartition(float z, Color color)
    {
        Vector3 size = new Vector3(22.5f, 3.3f, 0.65f);
        Cube("Partition", new Vector3(-13.25f, 1.65f, z), size, color, true);
        Cube("Partition", new Vector3(13.25f, 1.65f, z), size, color, true);
    }

    private GameObject Cube(string label, Vector3 position, Vector3 size, Color color, bool solid)
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = label;
        cube.transform.SetParent(_geometry, true);
        cube.transform.position = position;
        cube.transform.localScale = size;
        var properties = new MaterialPropertyBlock();
        properties.SetColor("_BaseColor", color);
        cube.GetComponent<Renderer>().SetPropertyBlock(properties);
        cube.GetComponent<Collider>().enabled = solid;
        if (solid)
        {
            cube.AddComponent<NavMeshObstacle>().carving = true;
            var body = cube.AddComponent<Rigidbody>();
            body.isKinematic = true;
        }

        return cube;
    }

    private void AddLight(string name, Vector3 position, Color color)
    {
        var lamp = new GameObject(name);
        lamp.transform.SetParent(_geometry, true);
        lamp.transform.position = position;
        var light = lamp.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.range = 12f;
        light.intensity = 3f;
    }
}
