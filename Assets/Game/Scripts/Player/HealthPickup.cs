using UnityEngine;

[RequireComponent(typeof(CombatHud))]
public sealed class HealthPickup : MonoBehaviour
{
    private Damageable _player;
    [SerializeField] private Vector3 _position = new Vector3(3f, 0.4f, -3f);
    [SerializeField, Min(1)] private int _healing = 40;
    [SerializeField, Min(0.1f)] private float _radius = 1.15f;
    private GameObject _marker;

    private void Start()
    {
        _player = GetComponent<CombatHud>().PlayerHealth;
        _marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        _marker.name = "Medkit";
        _marker.transform.SetPositionAndRotation(_position, Quaternion.Euler(0f, 30f, 0f));
        _marker.transform.localScale = new Vector3(0.55f, 0.4f, 0.55f);
        _marker.GetComponent<Collider>().enabled = false;
        var properties = new MaterialPropertyBlock();
        properties.SetColor("_BaseColor", new Color(0.1f, 0.85f, 0.38f));
        _marker.GetComponent<Renderer>().SetPropertyBlock(properties);
    }

    private void Update()
    {
        if (!_player.isActiveAndEnabled || Time.timeScale == 0f ||
            (_player.transform.position - _position).sqrMagnitude > _radius * _radius ||
            !_player.RestoreHealth(_healing))
            return;

        _marker.SetActive(false);
        enabled = false;
    }

    private void OnDestroy()
    {
        if (_marker != null)
            Destroy(_marker);
    }
}
