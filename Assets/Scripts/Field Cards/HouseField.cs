using System.Linq;
using UnityEngine;

// Heals the most damaged champion at the start of its owner's turn. When nobody is hurt, its owner draws a card.
[CreateAssetMenu(fileName = "New House", menuName = "Cards/Field/House")]
public class HouseField : FieldData {
    [Header("Effect")]
    [Min(1)] public int healing = 6;

    public override void OnTurnStart(MatchState match, FieldInPlay field) {
        if (match.Active != field.Owner) return;
        var hurt = field.Owner.Field.Where(c => c.Damage > 0).OrderByDescending(c => c.Damage).ThenBy(c => c.Card.Slot).FirstOrDefault();
        if (hurt != null) match.Heal(hurt, healing);
        else match.DrawFor(field, 1);
    }

    public override string Status(FieldInPlay field) => field.Owner.Field.Exists(c => c.Damage > 0) ? "Someone needs a rest" : "Nobody is hurt";
}
