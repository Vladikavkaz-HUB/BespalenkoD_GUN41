using TMPro;
using UnityEngine;

public sealed class CombatHud : MonoBehaviour
{
    [SerializeField] private PlayerPistol _pistol;
    [SerializeField] private TMP_Text _ammoText;
    [SerializeField] private TMP_Text _killText;

    [SerializeField] private Damageable _playerHealth;
    [SerializeField] private TMP_Text _healthText;

    internal PlayerPistol Weapon => _pistol;
    internal Damageable PlayerHealth => _playerHealth;

    private ArenaRound _round;

    private void Awake() => _round = GetComponent<ArenaRound>();

    private void OnEnable()
    {
        _playerHealth.HealthChanged += ShowHealth;
        _pistol.AmmoChanged += ShowAmmo;
        _pistol.KillCountChanged += ShowKills;
    }

    private void OnDisable()
    {
        _playerHealth.HealthChanged -= ShowHealth;
        _pistol.AmmoChanged -= ShowAmmo;
        _pistol.KillCountChanged -= ShowKills;
    }

    private void Start() => ShowHealth(_playerHealth.Health);

    private void ShowHealth(int health)
    {
        _healthText.SetText("HP: {0}", health);
        _round?.ObserveHealth(health);
    }

    private void ShowAmmo(int rounds, bool reloading)
    {
        if (reloading)
            _ammoText.text = "Reloading...";
        else
            _ammoText.text = $"{_pistol.WeaponName}: {rounds} / {_pistol.ReserveLabel}";
    }

    private void ShowKills(int kills)
    {
        _killText.SetText("Kills: {0}", kills);
        _round?.ObserveKills(kills);
    }
}
