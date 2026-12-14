using UnityEngine;

public sealed class RiflePattern : WeaponPattern
{
    [SerializeField, Min(1)] private int _rounds = 3;
    [SerializeField, Min(0.01f)] private float _interval = 0.075f;
    [SerializeField, Min(0f)] private float _spread = 0.018f;

    internal override void Fire(PlayerPistol source) => source.BeginBurst(_rounds, _interval, _spread);
}
