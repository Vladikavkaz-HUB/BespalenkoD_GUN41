using UnityEngine;

public abstract class WeaponPattern : ScriptableObject
{
    internal abstract void Fire(PlayerPistol source);
}
