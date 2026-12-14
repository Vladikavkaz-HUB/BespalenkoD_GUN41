using UnityEngine;

public sealed class RailPattern : WeaponPattern
{
    [SerializeField, Min(1)] private int _penetration = 3;
    [SerializeField, Min(0.01f)] private float _chargeTime = 0.3f;

    internal override void Fire(PlayerPistol source) => source.BeginCharge(_chargeTime, _penetration);
}
