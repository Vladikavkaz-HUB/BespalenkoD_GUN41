using UnityEngine;

public sealed class ShotgunPattern : WeaponPattern
{
    [SerializeField, Min(1)] private int _pellets = 9;
    [SerializeField, Min(0f)] private float _spread = 0.075f;

    internal override void Fire(PlayerPistol source)
    {
        for (int i = 0; i < _pellets; i++)
            source.Trace(source.Spread(_spread), falloff: true);
    }
}
