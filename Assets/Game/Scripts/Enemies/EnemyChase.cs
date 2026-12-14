internal sealed class EnemyChase : IEnemyState
{
    private readonly MeleeEnemy _enemy;

    public EnemyChase(MeleeEnemy enemy) => _enemy = enemy;

    public void Enter() { }

    public void Tick()
    {
        if (!_enemy.HasLivingTarget || !_enemy.HasKnownTarget)
        {
            _enemy.Idle();
            return;
        }

        if (_enemy.CanSeeTarget && _enemy.IsInAttackRange)
            _enemy.Attack();
        else
            _enemy.MoveTowardsLastSeen();
    }

    public void Exit() => _enemy.StopMoving();
}
