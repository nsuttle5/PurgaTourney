using UnityEngine;

/// <summary>Player definition. Assets > Create > Rumble > Player Data.</summary>
[CreateAssetMenu(menuName = "Rumble/Player Data", fileName = "PlayerData")]
public class PlayerData : ScriptableObject
{
    public string displayName = "Player";

    [Tooltip("Slot 0 is the starter weapon, placed in front of the player. Remaining slots go clockwise.")]
    public WeaponData[] weaponSlots = new WeaponData[6];
}
