using UnityEngine;

// Brings a troop, and makes all troops of its owner stronger.
[CreateAssetMenu(fileName = "New Troop Ship", menuName = "Cards/Field/Troop Ship")]
public class TroopShipField : FieldData {
    [Header("Effect")]
    public int attack = 2;
    public int defense = 2;

    public override int AttackBonus(FieldInPlay field, ChampionInPlay champion) => champion.Data.isTroop ? attack : 0;
    public override int DefenseBonus(FieldInPlay field, ChampionInPlay champion) => champion.Data.isTroop ? defense : 0;
    public override void OnPlayed(MatchState match, FieldInPlay field) => match.DrawFor(field, card => card.Data is ChampionData { isTroop: true });
}
