using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

[DefaultExecutionOrder(100)]
public sealed class PlayerPistol : MonoBehaviour
{
    [SerializeField] private WeaponConfig _config;
    [SerializeField] private LayerMask _hitMask = Physics.DefaultRaycastLayers;

    [SerializeField] private WeaponConfig[] _additionalWeapons;
    [SerializeField] private float _meleeRange = 2f;
    [SerializeField, Range(0f, 90f)] private float _meleeHalfAngle = 50f;
    [SerializeField] private int _meleeDamage = 45;
    [SerializeField] private float _meleeCooldown = 0.55f;

    public event Action<int, bool> AmmoChanged;
    public string WeaponName => _current.DisplayName;
    public event Action<int> KillCountChanged;

    private readonly RaycastHit[] _hits = new RaycastHit[32];
    private readonly Collider[] _nearby = new Collider[32];
    private readonly HashSet<Damageable> _affected = new HashSet<Damageable>();
    private WeaponConfig _current;
    private int[] _magazines;
    private int[] _reserves;
    private bool[] _unlocked;
    private int _slot;
    private Coroutine _attack;
    private Animation _meleeAnimation;
    private AnimationClip _meleeClip;
    private bool _meleePending;
    private const string MeleeClipName = "MeleeSwing";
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

    public string ReserveLabel => _slot == 0 ? "INF" : _reserves[_slot].ToString();

    private void Start()
    {
        PrepareMeleeAnimation();
        _current = _config;
        _magazines = new int[_additionalWeapons.Length + 1];
        _reserves = new int[_magazines.Length];
        _unlocked = new bool[_magazines.Length];
        _unlocked[0] = true;
        _magazines[0] = _config.MagazineSize;
        for (int i = 0; i < _additionalWeapons.Length; i++)
            _magazines[i + 1] = _additionalWeapons[i].MagazineSize;
        _rounds = _magazines[0];
        AmmoChanged?.Invoke(_rounds, false);
        KillCountChanged?.Invoke(_kills);
    }

    private void LateUpdate()
    {
        bool cursorLocked = Cursor.lockState == CursorLockMode.Locked;
        bool canFire = cursorLocked && _cursorWasLocked;
        _cursorWasLocked = cursorLocked;
        if (Time.timeScale == 0f || !canFire)
            return;

        int slot = _input.WeaponSlot;
        if (slot >= 0 && slot < _magazines.Length && slot != _slot && _unlocked[slot])
            Select(slot);

        if (_reload != null || _attack != null || _meleePending)
            return;

        if (_input.MeleePressed && Time.time >= _nextShot)
        {
            _nextShot = Time.time + _meleeCooldown;
            _meleePending = _meleeAnimation.Play(MeleeClipName);
            return;
        }

        if (_input.ReloadPressed && _rounds < _current.MagazineSize && (_slot == 0 || _reserves[_slot] > 0))
        {
            _reload = StartCoroutine(Reload());
            return;
        }

        if (!_input.FirePressed || _rounds == 0 || Time.time < _nextShot)
            return;

        _nextShot = Time.time + _current.ShotInterval;
        ConsumeRound();
        if (_current.Pattern == null)
            Trace(_view.forward);
        else
            _current.Pattern.Fire(this);
    }

    public bool Unlock(int slot)
    {
        if (slot <= 0 || slot >= _unlocked.Length || _unlocked[slot])
            return false;

        _unlocked[slot] = true;
        _reserves[slot] = _additionalWeapons[slot - 1].MagazineSize * 2;
        Select(slot);
        return true;
    }

    public bool RefillReserve()
    {
        bool replenished = false;
        for (int slot = 1; slot < _unlocked.Length; slot++)
        {
            int cap = _additionalWeapons[slot - 1].MagazineSize * 3;
            if (!_unlocked[slot] || _reserves[slot] >= cap)
                continue;

            _reserves[slot] = cap;
            replenished = true;
        }

        if (replenished)
            AmmoChanged?.Invoke(_rounds, _reload != null);
        return replenished;
    }

    private void Select(int slot)
    {
        CancelActions();
        _magazines[_slot] = _rounds;
        _slot = slot;
        _current = slot == 0 ? _config : _additionalWeapons[slot - 1];
        _rounds = _magazines[slot];
        AmmoChanged?.Invoke(_rounds, false);
    }

    private void ConsumeRound() => AmmoChanged?.Invoke(--_rounds, false);

    internal Vector3 Spread(float amount)
    {
        Vector2 offset = UnityEngine.Random.insideUnitCircle * amount;
        return (_view.forward + _view.right * offset.x + _view.up * offset.y).normalized;
    }

    internal void Trace(Vector3 direction, bool falloff = false, int penetration = 1)
    {
        int count = Physics.RaycastNonAlloc(_view.position, direction, _hits,
            _current.Range, _hitMask, QueryTriggerInteraction.Ignore);
        for (int i = 1; i < count; i++)
        {
            RaycastHit hit = _hits[i];
            int j = i;
            while (j > 0 && _hits[j - 1].distance > hit.distance)
            {
                _hits[j] = _hits[j - 1];
                j--;
            }
            _hits[j] = hit;
        }

        _affected.Clear();
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = _hits[i];
            if (hit.collider.transform.IsChildOf(transform))
                continue;

            Damageable target = hit.collider.GetComponentInParent<Damageable>();
            if (target == null)
                break;
            if (!_affected.Add(target))
                continue;

            int damage = falloff
                ? Mathf.Max(1, Mathf.RoundToInt(_current.Damage * (1f - 0.8f * hit.distance / _current.Range)))
                : _current.Damage;
            ApplyHit(target, damage);
            if (--penetration == 0)
                break;
        }
    }

    internal void BeginBurst(int rounds, float interval, float spread) =>
        _attack = StartCoroutine(Burst(rounds, interval, spread));

    private IEnumerator Burst(int rounds, float interval, float spread)
    {
        Trace(Spread(spread));
        var delay = new WaitForSeconds(interval);
        for (int i = 1; i < rounds; i++)
        {
            yield return delay;
            if (_rounds == 0)
                break;
            ConsumeRound();
            Trace(Spread(spread * (i + 1)));
        }
        // Keep a coroutine boundary even when a configuration uses one round.
        yield return null;
        _attack = null;
    }

    internal void BeginCharge(float delay, int penetration) =>
        _attack = StartCoroutine(Charge(delay, penetration));

    private IEnumerator Charge(float delay, int penetration)
    {
        yield return new WaitForSeconds(delay);
        Trace(_view.forward, penetration: penetration);
        _attack = null;
    }

    internal void LaunchGrenade(float speed, float fuse, float radius, float impulse)
    {
        Vector3 launch = transform.position + Vector3.up + transform.forward * 0.65f;
        var grenade = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        grenade.name = "Grenade";
        grenade.transform.position = launch;
        grenade.transform.localScale = Vector3.one * 0.22f;
        var collider = grenade.GetComponent<Collider>();
        var body = grenade.AddComponent<Rigidbody>();
        var material = new PhysicMaterial("Grenade bounce") { bounciness = 0.6f };
        collider.sharedMaterial = material;
        Destroy(material, fuse + 0.1f);
        if (TryGetComponent(out CharacterController controller))
            Physics.IgnoreCollision(collider, controller);
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.velocity = (_view.forward + Vector3.up * 0.28f).normalized * speed;
        grenade.AddComponent<ArenaGrenade>().Arm(this, fuse, radius, impulse, _current.Damage);
    }

    internal void Explode(Vector3 origin, float radius, float impulse, int damage)
    {
        _affected.Clear();
        int count = Physics.OverlapSphereNonAlloc(origin, radius, _nearby, _hitMask,
            QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider hit = _nearby[i];
            if (hit.transform.IsChildOf(transform))
                continue;

            Vector3 destination = hit.bounds.center;
            if (Physics.Linecast(origin, destination, out RaycastHit blocker, _hitMask,
                    QueryTriggerInteraction.Ignore) && blocker.collider != hit)
                continue;

            hit.attachedRigidbody?.AddExplosionForce(impulse, origin, radius);
            Damageable target = hit.GetComponentInParent<Damageable>();
            if (target != null && _affected.Add(target))
                ApplyHit(target, damage);
        }
    }

    private void PrepareMeleeAnimation()
    {
        Transform holder = transform.Find("WeaponHolder");
        if (holder == null)
            throw new InvalidOperationException("The Player prefab has no WeaponHolder.");

        _meleeAnimation = gameObject.AddComponent<Animation>();
        _meleeAnimation.playAutomatically = false;
        _meleeClip = new AnimationClip { name = MeleeClipName, legacy = true, wrapMode = WrapMode.Once };
        float x = holder.localPosition.x;
        float z = holder.localPosition.z;
        _meleeClip.SetCurve("WeaponHolder", typeof(Transform), "localPosition.x",
            new AnimationCurve(new Keyframe(0f, x), new Keyframe(0.10f, x - 0.18f),
                new Keyframe(0.20f, x + 0.23f), new Keyframe(0.36f, x)));
        _meleeClip.SetCurve("WeaponHolder", typeof(Transform), "localPosition.z",
            new AnimationCurve(new Keyframe(0f, z), new Keyframe(0.10f, z - 0.22f),
                new Keyframe(0.20f, z + 0.40f), new Keyframe(0.36f, z)));
        _meleeClip.AddEvent(new AnimationEvent { time = 0.20f, functionName = nameof(Strike) });
        _meleeAnimation.AddClip(_meleeClip, MeleeClipName);
    }

    public void Strike()
    {
        if (!_meleePending)
            return;

        _meleePending = false;
        ApplyMeleeDamage();
    }

    private void ApplyMeleeDamage()
    {
        int count = Physics.OverlapSphereNonAlloc(transform.position, _meleeRange, _nearby,
            _hitMask, QueryTriggerInteraction.Ignore);
        float threshold = Mathf.Cos(_meleeHalfAngle * Mathf.Deg2Rad);
        _affected.Clear();
        for (int i = 0; i < count; i++)
        {
            Damageable target = _nearby[i].GetComponentInParent<Damageable>();
            if (target == null || target.transform.IsChildOf(transform) || !_affected.Add(target))
                continue;

            Vector3 offset = (target.transform.position - transform.position).normalized;
            if (Vector3.Dot(transform.forward, offset) < threshold)
                continue;
            if (Physics.Linecast(transform.position, target.transform.position, out RaycastHit blocker,
                    _hitMask, QueryTriggerInteraction.Ignore) &&
                !blocker.collider.transform.IsChildOf(target.transform))
                continue;

            bool fromBehind = Vector3.Dot(target.transform.forward, offset) > 0.5f;
            ApplyHit(target, fromBehind ? _meleeDamage * 2 : _meleeDamage);
        }
    }

    private void ApplyHit(Damageable target, int damage)
    {
        if (target.ApplyDamage(damage))
            KillCountChanged?.Invoke(++_kills);
    }

    private IEnumerator Reload()
    {
        AmmoChanged?.Invoke(_rounds, true);
        yield return new WaitForSeconds(_current.ReloadDuration);
        int missing = _current.MagazineSize - _rounds;
        int filled = _slot == 0 ? missing : Mathf.Min(missing, _reserves[_slot]);
        if (_slot != 0)
            _reserves[_slot] -= filled;
        _rounds += filled;
        _reload = null;
        AmmoChanged?.Invoke(_rounds, false);
    }

    private void OnDisable()
    {
        _meleePending = false;
        CancelActions();
    }

    private void OnDestroy()
    {
        if (_meleeClip != null)
            Destroy(_meleeClip);
    }

    private void CancelActions()
    {
        if (_attack != null)
            StopCoroutine(_attack);
        if (_reload != null)
            StopCoroutine(_reload);
        _attack = null;
        _reload = null;
    }
}
