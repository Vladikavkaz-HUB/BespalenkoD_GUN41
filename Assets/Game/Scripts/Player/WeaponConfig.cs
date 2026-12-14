using UnityEngine;

public sealed class WeaponConfig : ScriptableObject
{
    [SerializeField, Min(1)] private int _damage = 34;
    [SerializeField, Min(1)] private int _magazineSize = 12;
    [SerializeField, Min(0.01f)] private float _shotInterval = 0.2f;
    [SerializeField, Min(0.01f)] private float _reloadDuration = 0.8f;
    [SerializeField, Min(0.1f)] private float _range = 75f;

    [SerializeField] private string _displayName = "Pistol";
    [SerializeField] private WeaponPattern _pattern;

    public string DisplayName => _displayName;
    public WeaponPattern Pattern => _pattern;

    public int Damage => _damage;
    public int MagazineSize => _magazineSize;
    public float ShotInterval => _shotInterval;
    public float ReloadDuration => _reloadDuration;
    public float Range => _range;
}
