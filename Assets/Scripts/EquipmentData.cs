using UnityEngine;

[CreateAssetMenu(menuName = "Cards/Equipment")]
public class EquipmentData : CardData {
    public string displayName;
    [Tooltip("Signature items only fit the champion whose id matches Required Champion Id.")]
    public bool signature;
    public string requiredChampionId;
    public Sprite cardArtwork, slotIcon;

    public string faction;
    [TextArea] public string flavorText;
    public int attackBonus, defenseBonus;
    [TextArea] public string effect;

    public override string CardName => displayName;
}
