internal sealed class EnemyIdle : IEnemyState
{
    private readonly MeleeEnemy _enemy;

    public EnemyIdle(MeleeEnemy enemy) => _enemy = enemy;

    public void Enter() => _enemy.StopMoving();

    public void Tick()
    {
        if (_enemy.CanSeeTarget)
            _enemy.Chase();
    }

    public void Exit() { }
}
