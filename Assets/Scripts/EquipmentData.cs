using UnityEngine;

[CreateAssetMenu(menuName = "Cards/Equipment")]
public class EquipmentData : CardData {
    public string displayName;
    [Tooltip("Signature items only fit the champion whose id matches Required Champion Id.")]
    public bool signature;
    public string requiredChampionId;
    public Sprite cardArtwork, slotIcon;

    [Header("Equipment Card Visuals")]
    public Sprite artworkLayer, borderLayer, nameplateLayer, factionEmblem, effectPanelLayer, attackBadgeLayer, defenseBadgeLayer;
    public string faction;
    [TextArea] public string flavorText;
    public int attackBonus, defenseBonus;
    public bool fireVisual;
    [TextArea] public string effect;

    public override string CardName => displayName;
}
