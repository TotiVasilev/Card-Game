using System.Linq;
using UnityEngine;

// Trains the weakest champion of one faction again and again.
[CreateAssetMenu(fileName = "New Sacred World", menuName = "Cards/Field/Sacred World")]
public class SacredWorldField : FieldData {
    [Header("Effect")]
    [Tooltip("Counted in turns of its owner.")]
    [Min(1)] public int everyTurns = 2;
    [Min(1)] public int bonus = 4;

    int TurnsLeft(FieldInPlay field) => everyTurns - field.Turns % everyTurns;

    public override EffectLook Look => EffectLook.FromAbove;

    public override void OnTurnStart(MatchState match, FieldInPlay field) {
        if (match.Active != field.Owner) return;
        field.Turns++;
        if (field.Turns % everyTurns != 0) return;
        var weakest = field.Owner.Field.Where(Includes).OrderBy(c => c.Attack).ThenBy(c => c.Card.Slot).FirstOrDefault();
        if (weakest != null) match.Raise(weakest, bonus, displayName);
    }

    public override string Counter(FieldInPlay field) => TurnsLeft(field).ToString();
    public override float Heat(FieldInPlay field) => 1 - (TurnsLeft(field) - 1f) / Mathf.Max(1, everyTurns - 1);
    public override string Status(FieldInPlay field) =>
        TurnsLeft(field) == 1 ? "The training ends on its owner's next turn" : "The training ends in " + TurnsLeft(field) + " of its owner's turns";
}
