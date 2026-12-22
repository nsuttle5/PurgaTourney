using UnityEngine;

public enum WeaponType
{
    Projectile,
    Melee,
    Magic,
    Deployable,
    Orbital,
    Aura
}

public enum WeaponElement { Physical, Fire, Ice, Electric, Poison, Arcane }

public static class WeaponTypeInfo
{
    public static Color GetColor(WeaponType type)
    {
        switch (type)
        {
            case WeaponType.Projectile: return new Color(1.00f, 0.85f, 0.20f);
            case WeaponType.Melee:      return new Color(0.90f, 0.25f, 0.25f);
            case WeaponType.Magic:      return new Color(0.65f, 0.35f, 1.00f);
            case WeaponType.Deployable: return new Color(0.30f, 0.85f, 0.40f);
            case WeaponType.Orbital:    return new Color(0.30f, 0.80f, 1.00f);
            case WeaponType.Aura:       return new Color(1.00f, 0.55f, 0.15f);
            default:                    return Color.white;
        }
    }
}
