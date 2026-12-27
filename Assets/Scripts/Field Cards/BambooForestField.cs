using UnityEngine;

// Champions of its faction take less damage from every hit.
[CreateAssetMenu(menuName = "Cards/Field/Bamboo Forest")]
public class BambooForestField : FieldData {
    [Tooltip("How much less damage every hit does to them.")]
    public int armor = 2;
    public override int Armor(FieldInPlay field, ChampionInPlay champion) => Includes(champion) ? armor : 0;
}
