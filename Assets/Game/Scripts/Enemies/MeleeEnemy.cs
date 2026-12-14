using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

[RequireComponent(typeof(NavMeshAgent))]
public sealed class MeleeEnemy : MonoBehaviour
{
    [SerializeField] private Damageable _target;
    [SerializeField] private LayerMask _visibilityMask = Physics.DefaultRaycastLayers;
    [SerializeField, Min(0.1f)] private float _visionRadius = 13f;
    [SerializeField, Range(0f, 180f)] private float _halfVisionAngle = 75f;
    [SerializeField, Min(0f)] private float _awarenessRadius = 8f;
    [SerializeField, Min(0.01f)] private float _scanInterval = 0.15f;
    [SerializeField, Min(0f)] private float _memoryDuration = 2.5f;
    [SerializeField, Min(0.1f)] private float _attackRange = 1.8f;
    [SerializeField, Min(1)] private int _attackDamage = 15;
    [SerializeField, Min(0.01f)] private float _windup = 0.45f;
    [SerializeField, Min(0.01f)] private float _recovery = 0.75f;

    [SerializeField] private bool _ranged;
    [SerializeField, Min(1)] private int _burstSize = 3;
    [SerializeField, Min(0.01f)] private float _burstInterval = 0.16f;

    private NavMeshAgent _agent;
    private EnemyStateMachine _machine;
    private EnemyIdle _idle;
    private EnemyChase _chase;
    private IEnemyState _attack;
    private Coroutine _attackCycle;
    private Vector3 _lastSeen;
    private float _nextScan;
    private float _rememberUntil;
    private Color _gizmoColor;

    internal bool HasLivingTarget => _target != null && _target.isActiveAndEnabled && _target.Health > 0;
    internal bool CanSeeTarget { get; private set; }
    internal bool HasKnownTarget => Time.time < _rememberUntil;
    internal bool IsInAttackRange => HasLivingTarget &&
        (_target.transform.position - transform.position).sqrMagnitude <= _attackRange * _attackRange;

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _agent.stoppingDistance = _attackRange * 0.75f;
        _machine = new EnemyStateMachine();
        _idle = new EnemyIdle(this);
        _chase = new EnemyChase(this);
        _attack = _ranged ? (IEnemyState)new EnemyRangedAttack(this) : new EnemyAttack(this);
    }

    private void OnEnable()
    {
        _nextScan = 0f;
        _rememberUntil = 0f;
        CanSeeTarget = false;
        Idle();
    }

    private void Start()
    {
        if (!TryFindStart(out NavMeshHit start))
        {
            foreach (NavMeshSurface surface in NavMeshSurface.activeSurfaces)
                if (surface.agentTypeID == _agent.agentTypeID)
                    surface.BuildNavMesh();

            if (!TryFindStart(out start))
            {
                Debug.LogError("No navigation surface near " + name, this);
                enabled = false;
                return;
            }
        }

        transform.position = start.position + Vector3.up * _agent.baseOffset;
        _agent.enabled = true;
        StopMoving();
    }

    private bool TryFindStart(out NavMeshHit hit) =>
        NavMesh.SamplePosition(transform.position, out hit, 3f, new NavMeshQueryFilter
        {
            agentTypeID = _agent.agentTypeID,
            areaMask = _agent.areaMask
        });

    private void Update()
    {
        if (Time.time >= _nextScan)
        {
            _nextScan = Time.time + _scanInterval;
            CanSeeTarget = DetectTarget();
            if (CanSeeTarget)
            {
                _lastSeen = _target.transform.position;
                _rememberUntil = Time.time + _memoryDuration;
            }

            if (HasKnownTarget && _agent.enabled && _agent.isOnNavMesh && !_agent.isStopped)
                _agent.SetDestination(_lastSeen);
        }

        _machine.Tick();
    }

    internal void Idle()
    {
        _gizmoColor = Color.green;
        _machine.SwitchTo(_idle);
    }

    internal void Chase()
    {
        _gizmoColor = Color.yellow;
        _machine.SwitchTo(_chase);
    }

    internal void Attack()
    {
        _gizmoColor = Color.red;
        _machine.SwitchTo(_attack);
    }

    internal void MoveTowardsLastSeen()
    {
        if (!_agent.enabled || !_agent.isOnNavMesh || !_agent.isStopped)
            return;

        _agent.isStopped = false;
        _agent.SetDestination(_lastSeen);
    }

    internal void StopMoving()
    {
        if (_agent.enabled && _agent.isOnNavMesh)
            _agent.isStopped = true;
    }

    internal void FaceTarget()
    {
        Vector3 flat = Vector3.ProjectOnPlane(_target.transform.position - transform.position, Vector3.up);
        if (flat.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(flat), _agent.angularSpeed * Time.deltaTime);
    }

    internal void StartAttackCycle() => _attackCycle = StartCoroutine(AttackCycle());

    internal void StopAttackCycle()
    {
        if (_attackCycle != null)
            StopCoroutine(_attackCycle);
        _attackCycle = null;
    }

    private IEnumerator AttackCycle()
    {
        var windup = new WaitForSeconds(_windup);
        var recovery = new WaitForSeconds(_recovery);
        var burstDelay = new WaitForSeconds(_burstInterval);
        int hitsPerAttack = _ranged ? _burstSize : 1;
        while (HasLivingTarget)
        {
            yield return windup;
            for (int shot = 0; shot < hitsPerAttack; shot++)
            {
                if (!IsInAttackRange || !DetectTarget())
                    break;

                _target.ApplyDamage(_attackDamage);
                if (shot + 1 < hitsPerAttack)
                    yield return burstDelay;
            }
            yield return recovery;
        }

        _attackCycle = null;
    }

    private bool DetectTarget()
    {
        if (!HasLivingTarget)
            return false;

        Vector3 offset = _target.transform.position - transform.position;
        if (offset.sqrMagnitude > _visionRadius * _visionRadius)
            return false;

        if (offset.sqrMagnitude > _awarenessRadius * _awarenessRadius &&
            Vector3.Angle(transform.forward, offset) > _halfVisionAngle)
            return false;

        Vector3 origin = transform.position;
        return Physics.Linecast(origin, _target.transform.position, out RaycastHit hit,
            _visibilityMask, QueryTriggerInteraction.Ignore) &&
            hit.collider.transform.IsChildOf(_target.transform);
    }

    private void OnDisable()
    {
        _machine?.SwitchTo(null);
        StopMoving();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Application.isPlaying ? _gizmoColor : Color.green;
        Vector3 origin = transform.position;
        Gizmos.DrawWireSphere(origin, _visionRadius);
        Gizmos.DrawWireSphere(origin, _attackRange);
        Vector3 previous = origin + Quaternion.AngleAxis(-_halfVisionAngle, Vector3.up)
            * transform.forward * _visionRadius;
        Gizmos.DrawLine(origin, previous);
        const int segments = 16;
        for (int i = 1; i <= segments; i++)
        {
            float angle = Mathf.Lerp(-_halfVisionAngle, _halfVisionAngle, (float)i / segments);
            Vector3 next = origin + Quaternion.AngleAxis(angle, Vector3.up) * transform.forward * _visionRadius;
            Gizmos.DrawLine(previous, next);
            previous = next;
        }
        Gizmos.DrawLine(origin, previous);
        if (CanSeeTarget && HasLivingTarget)
            Gizmos.DrawLine(origin, _target.transform.position);
    }
}
