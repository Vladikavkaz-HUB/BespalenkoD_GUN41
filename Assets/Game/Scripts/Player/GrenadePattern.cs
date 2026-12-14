using UnityEngine;

public sealed class GrenadePattern : WeaponPattern
{
    [SerializeField, Min(0.1f)] private float _speed = 12f;
    [SerializeField, Min(0.1f)] private float _fuse = 1.4f;
    [SerializeField, Min(0.1f)] private float _radius = 3.5f;
    [SerializeField, Min(0f)] private float _impulse = 6f;

    internal override void Fire(PlayerPistol source) => source.LaunchGrenade(_speed, _fuse, _radius, _impulse);
}
