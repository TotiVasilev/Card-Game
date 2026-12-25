using UnityEngine;

// The first attack by a champion of one faction each turn is stronger.
[CreateAssetMenu(fileName = "New First Strike", menuName = "Cards/Field/First Strike")]
public class FirstStrikeField : FieldData {
    [Header("Effect")]
    public int damage = 5;

    public override int AttackDamage(FieldInPlay field, ChampionInPlay attacker) => Includes(attacker) && field.UsesThisTurn == 0 ? damage : 0;
    public override string Status(FieldInPlay field) => field.UsesThisTurn > 0 ? "Already used this turn" : "Ready";
}
