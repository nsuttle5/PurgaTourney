using UnityEngine;

/// <summary>What kind of weapon this is. One per weapon.</summary>
public enum WeaponType
{
    Projectile,  // Fired shots that travel: bullets, arrows, darts
    Melee,       // Short-range swings and slashes in front of the slot
    Magic,       // Spell-like attacks: homing orbs, waves, seeking effects
    Deployable,  // Placed in the world and left behind: mines, turrets, damage zones
    Orbital,     // Objects that circle the player: blades, shields, satellites
    Aura         // Persistent area centred on the player, damaging whatever stands in it
}

/// <summary>Damage flavour. Separate from type, so you can have fire melee and fire magic.</summary>
public enum WeaponElement { Physical, Fire, Ice, Electric, Poison, Arcane }

public static class WeaponTypeInfo
{
    /// <summary>Colour used for placeholder visuals so weapon types are easy to tell apart while prototyping.</summary>
    public static Color GetColor(WeaponType type)
    {
        switch (type)
        {
            case WeaponType.Projectile: return new Color(1.00f, 0.85f, 0.20f); // yellow
            case WeaponType.Melee:      return new Color(0.90f, 0.25f, 0.25f); // red
            case WeaponType.Magic:      return new Color(0.65f, 0.35f, 1.00f); // purple
            case WeaponType.Deployable: return new Color(0.30f, 0.85f, 0.40f); // green
            case WeaponType.Orbital:    return new Color(0.30f, 0.80f, 1.00f); // cyan
            case WeaponType.Aura:       return new Color(1.00f, 0.55f, 0.15f); // orange
            default:                    return Color.white;
        }
    }
}
