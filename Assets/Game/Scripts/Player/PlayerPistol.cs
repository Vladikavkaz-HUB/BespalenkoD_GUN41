using System;
using System.Collections;
using UnityEngine;
using Zenject;

[DefaultExecutionOrder(100)]
public sealed class PlayerPistol : MonoBehaviour
{
    [SerializeField] private WeaponConfig _config;
    [SerializeField] private LayerMask _hitMask = Physics.DefaultRaycastLayers;

    public event Action<int, bool> AmmoChanged;
    public event Action<int> KillCountChanged;

    private readonly RaycastHit[] _hits = new RaycastHit[32];
    private IGameInput _input;
    private Transform _view;
    private Coroutine _reload;
    private float _nextShot;
    private int _rounds;
    private int _kills;
    private bool _cursorWasLocked;

    [Inject]
    private void Construct(
        IGameInput input, [Inject(Id = GameplayInstaller.CameraId)] Transform view)
    {
        _input = input;
        _view = view;
    }

    private void Start()
    {
        _rounds = _config.MagazineSize;
        AmmoChanged?.Invoke(_rounds, false);
        KillCountChanged?.Invoke(_kills);
    }

    private void LateUpdate()
    {
        bool cursorLocked = Cursor.lockState == CursorLockMode.Locked;
        bool canFire = cursorLocked && _cursorWasLocked;
        _cursorWasLocked = cursorLocked;
        if (Time.timeScale == 0f || !canFire || _reload != null)
            return;

        if (_input.ReloadPressed && _rounds < _config.MagazineSize)
        {
            _reload = StartCoroutine(Reload());
            return;
        }

        if (!_input.FirePressed || _rounds == 0 || Time.time < _nextShot)
            return;

        _nextShot = Time.time + _config.ShotInterval;
        AmmoChanged?.Invoke(--_rounds, false);

        int count = Physics.RaycastNonAlloc(_view.position, _view.forward, _hits,
            _config.Range, _hitMask, QueryTriggerInteraction.Ignore);
        Collider nearest = null;
        float distance = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = _hits[i];
            if (hit.distance >= distance || hit.collider.transform.IsChildOf(transform))
                continue;

            nearest = hit.collider;
            distance = hit.distance;
        }

        if (nearest == null)
            return;

        Damageable target = nearest.GetComponentInParent<Damageable>();
        if (target != null && target.ApplyDamage(_config.Damage))
            KillCountChanged?.Invoke(++_kills);
    }

    private IEnumerator Reload()
    {
        AmmoChanged?.Invoke(_rounds, true);
        yield return new WaitForSeconds(_config.ReloadDuration);
        _rounds = _config.MagazineSize;
        _reload = null;
        AmmoChanged?.Invoke(_rounds, false);
    }

    private void OnDisable()
    {
        if (_reload == null)
            return;

        StopCoroutine(_reload);
        _reload = null;
        AmmoChanged?.Invoke(_rounds, false);
    }
}
