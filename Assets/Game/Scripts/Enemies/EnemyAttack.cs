internal sealed class EnemyAttack : IEnemyState
{
    private readonly MeleeEnemy _enemy;

    public EnemyAttack(MeleeEnemy enemy) => _enemy = enemy;

    public void Enter() => _enemy.StartAttackCycle();

    public void Tick()
    {
        if (!_enemy.HasLivingTarget)
            _enemy.Idle();
        else if (!_enemy.IsInAttackRange || !_enemy.CanSeeTarget)
            _enemy.Chase();
        else
            _enemy.FaceTarget();
    }

    public void Exit() => _enemy.StopAttackCycle();
}
