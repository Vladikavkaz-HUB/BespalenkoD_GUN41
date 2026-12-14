internal sealed class EnemyStateMachine
{
    private IEnemyState _current;

    public void SwitchTo(IEnemyState next)
    {
        if (ReferenceEquals(_current, next))
            return;

        _current?.Exit();
        _current = next;
        _current?.Enter();
    }

    public void Tick() => _current?.Tick();
}
