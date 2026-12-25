using UnityEngine;

// Brings its owner an item from the deck when it is played, and then again and again.
[CreateAssetMenu(fileName = "New Timed Item", menuName = "Cards/Field/Timed Item")]
public class TimedItemField : FieldData {
    [Header("Effect")]
    [Tooltip("Counted in turns of its owner.")]
    [Min(1)] public int everyTurns = 2;

    int TurnsLeft(FieldInPlay field) => everyTurns - field.Turns % everyTurns;

    static void Deliver(MatchState match, FieldInPlay field) => match.DrawFor(field, card => card.Data is EquipmentData { signature: false });

    public override void OnPlayed(MatchState match, FieldInPlay field) => Deliver(match, field);

    public override void OnTurnStart(MatchState match, FieldInPlay field) {
        if (match.Active != field.Owner) return;
        field.Turns++;
        if (field.Turns % everyTurns == 0) Deliver(match, field);
    }

    public override string Counter(FieldInPlay field) => TurnsLeft(field).ToString();
    public override float Heat(FieldInPlay field) => 1 - (TurnsLeft(field) - 1f) / Mathf.Max(1, everyTurns - 1);
    public override string Status(FieldInPlay field) =>
        TurnsLeft(field) == 1 ? "An item is ready on its owner's next turn" : "An item is ready in " + TurnsLeft(field) + " of its owner's turns";
}
