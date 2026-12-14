using UnityEngine;

public sealed class ArenaGrenade : MonoBehaviour
{
    private PlayerPistol _owner;
    private float _detonation;
    private float _radius;
    private float _impulse;
    private int _damage;

    internal void Arm(PlayerPistol owner, float fuse, float radius, float impulse, int damage)
    {
        _owner = owner;
        _detonation = Time.time + fuse;
        _radius = radius;
        _impulse = impulse;
        _damage = damage;
    }

    private void Update()
    {
        if (Time.time < _detonation)
            return;

        if (_owner != null && _owner.isActiveAndEnabled)
            _owner.Explode(transform.position, _radius, _impulse, _damage);
        Destroy(gameObject);
    }
}
