using System.Linq;
using UnityEngine;

// Hits the strongest enemy again and again. It waits when there is nobody to hit.
[CreateAssetMenu(fileName = "New Timed Strike", menuName = "Cards/Field/Timed Strike")]
public class TimedStrikeField : FieldData {
    [Header("Effect")]
    [Tooltip("Counted in turns of its owner.")]
    [Min(1)] public int everyTurns = 3;
    public int damage = 6;

    int TurnsLeft(FieldInPlay field) => everyTurns - field.Turns % everyTurns;

    public override void OnTurnStart(MatchState match, FieldInPlay field) {
        if (match.Active != field.Owner) return;
        var target = match.EnemyOf(field.Owner).Field.OrderByDescending(c => c.Health).ThenBy(c => c.Card.Slot).FirstOrDefault();
        bool ready = TurnsLeft(field) == 1;
        if (ready && target == null) return;
        field.Turns++;
        if (ready) match.DealDamage(target, damage);
    }

    public override EffectLook Look => EffectLook.FromAbove;
    public override string Counter(FieldInPlay field) => TurnsLeft(field).ToString();
    public override float Heat(FieldInPlay field) => 1 - (TurnsLeft(field) - 1f) / Mathf.Max(1, everyTurns - 1);
    public override string Status(FieldInPlay field) =>
        TurnsLeft(field) == 1 ? "Fires on its owner's next turn" : "Fires in " + TurnsLeft(field) + " of its owner's turns";
}
