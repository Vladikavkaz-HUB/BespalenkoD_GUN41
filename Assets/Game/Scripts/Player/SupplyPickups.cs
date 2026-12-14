using DG.Tweening;
using UnityEngine;

[RequireComponent(typeof(CombatHud))]
public sealed class SupplyPickups : MonoBehaviour
{
    private string _notice;
    private float _noticeUntil;
    [SerializeField] private float _radius = 1.2f;
    private CombatHud _hud;
    private Transform[] _supplies;

    private void Start()
    {
        _hud = GetComponent<CombatHud>();
        _supplies = new Transform[]
        {
            Make("Rifle crate", new Vector3(2f, 0.5f, -1.5f), new Color(0.18f, 0.64f, 1f)),
            Make("Shotgun crate", new Vector3(-2f, 0.5f, -1.5f), new Color(0.18f, 0.64f, 1f)),
            Make("Launcher crate", new Vector3(2f, 0.5f, 1.5f), new Color(0.18f, 0.64f, 1f)),
            Make("Rail crate", new Vector3(-2f, 0.5f, 1.5f), new Color(0.18f, 0.64f, 1f)),
            Make("Ammo crate", new Vector3(-4f, 0.5f, 10f), new Color(0.9f, 0.35f, 0.12f))
        };
    }

    private Transform Make(string label, Vector3 position, Color color)
    {
        var item = GameObject.CreatePrimitive(PrimitiveType.Cube);
        item.name = label;
        item.transform.SetParent(transform, true);
        item.transform.position = position;
        item.transform.localScale = Vector3.one * 0.45f;
        item.GetComponent<Collider>().enabled = false;
        var properties = new MaterialPropertyBlock();
        properties.SetColor("_BaseColor", color);
        item.GetComponent<Renderer>().SetPropertyBlock(properties);
        item.transform.DOMoveY(position.y + 0.16f, 0.75f).SetLoops(-1, LoopType.Yoyo)
            .SetEase(Ease.InOutSine).SetLink(item);
        return item.transform;
    }

    private void Update()
    {
        if (Time.timeScale == 0f || !_hud.PlayerHealth.isActiveAndEnabled)
            return;

        Vector3 position = _hud.PlayerHealth.transform.position;
        for (int i = 0; i < _supplies.Length; i++)
        {
            Transform item = _supplies[i];
            if (item == null || (item.position - position).sqrMagnitude > _radius * _radius)
                continue;

            bool collected = i < 4 ? _hud.Weapon.Unlock(i + 1) : _hud.Weapon.RefillReserve();
            if (!collected)
                continue;

            _notice = $"Collected: {item.name}";
            _noticeUntil = Time.unscaledTime + 2f;
            _supplies[i] = null;
            item.DOScale(Vector3.zero, 0.18f).SetLink(item.gameObject)
                .OnComplete(() => Destroy(item.gameObject));
        }
    }

    private void OnGUI()
    {
        if (Time.timeScale > 0f && Time.unscaledTime < _noticeUntil)
            GUI.Box(new Rect(12f, 64f, 205f, 25f), _notice);
    }
}
