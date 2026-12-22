using UnityEngine;

// Heals its owner's damaged champions at the start of their turn.
[CreateAssetMenu(fileName = "New Healing", menuName = "Cards/Field/Healing")]
public class HealingField : FieldData {
    [Header("Effect")]
    public int healing = 2;

    public override void OnTurnStart(MatchState match, FieldInPlay field) {
        if (match.Active != field.Owner) return;
        foreach (var champion in field.Owner.Field) match.Heal(champion, healing);
    }
}
