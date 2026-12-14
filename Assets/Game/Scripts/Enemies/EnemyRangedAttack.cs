internal sealed class EnemyRangedAttack : IEnemyState
{
    private readonly MeleeEnemy _enemy;

    public EnemyRangedAttack(MeleeEnemy enemy) => _enemy = enemy;

    public void Enter()
    {
        _enemy.StopMoving();
        _enemy.StartAttackCycle();
    }

    public void Tick()
    {
        if (!_enemy.HasLivingTarget)
            _enemy.Idle();
        else if (!_enemy.CanSeeTarget || !_enemy.IsInAttackRange)
            _enemy.Chase();
        else
            _enemy.FaceTarget();
    }

    public void Exit() => _enemy.StopAttackCycle();
}
