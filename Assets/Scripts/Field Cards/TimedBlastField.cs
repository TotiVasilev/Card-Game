using System.Linq;
using UnityEngine;

// Counts the turns of both players and hurts every champion when the time is up. Then it starts again.
[CreateAssetMenu(fileName = "New Timed Blast", menuName = "Cards/Field/Timed Blast")]
public class TimedBlastField : FieldData {
    [Header("Effect")]
    [Min(1)] public int everyTurns = 3;
    public int damage = 4;

    int TurnsLeft(FieldInPlay field) => everyTurns - field.Turns % everyTurns;

    public override void OnTurnStart(MatchState match, FieldInPlay field) {
        field.Turns++;
        if (field.Turns % everyTurns == 0) match.DealDamage(match.Human.Field.Concat(match.Opponent.Field), damage);
    }

    public override EffectLook Look => EffectLook.Blast;
    public override string Counter(FieldInPlay field) => TurnsLeft(field).ToString();
    public override float Heat(FieldInPlay field) => 1 - (TurnsLeft(field) - 1f) / Mathf.Max(1, everyTurns - 1);
    public override string Status(FieldInPlay field) => TurnsLeft(field) == 1 ? "Blows up next turn" : "Blows up in " + TurnsLeft(field) + " turns";
}
