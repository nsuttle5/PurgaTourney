
using UnityEngine;
 
[CreateAssetMenu(menuName = "Rumble/Player Data", fileName = "PlayerData")]
public class PlayerData : ScriptableObject
{
    public string displayName = "Player";
 
    [Header("Dialogue Presentation")]
    [Tooltip("Shown on this character's side of the screen in conversations.")]
    public Sprite portrait;
    public Color bubbleColor = new Color(0.12f, 0.15f, 0.16f, 0.9f);
    public Color bubbleTextColor = Color.white;
 
    [Header("Loadout")]
    [Tooltip("Slot 0 is the starter weapon, in front of the player. The ring spaces itself evenly for however many slots exist.")]
    public WeaponData[] weaponSlots = new WeaponData[6];
}