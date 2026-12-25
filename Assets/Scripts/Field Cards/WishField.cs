using UnityEngine;

// Grants a wish again and again: a defeated champion comes back to its owner's hand.
[CreateAssetMenu(fileName = "New Wish", menuName = "Cards/Field/Wish")]
public class WishField : FieldData {
    [Header("Effect")]
    [Tooltip("Counted in turns of its owner. The wish waits until there is somebody to bring back.")]
    [Min(1)] public int everyTurns = 3;

    int TurnsLeft(FieldInPlay field) => everyTurns - field.Turns % everyTurns;

    public override void OnTurnStart(MatchState match, FieldInPlay field) {
        if (match.Active != field.Owner) return;
        if (TurnsLeft(field) == 1 && !match.ReturnFallen(field, card => card.Data is ChampionData)) return;
        field.Turns++;
    }

    public override string Counter(FieldInPlay field) => TurnsLeft(field).ToString();
    public override float Heat(FieldInPlay field) => 1 - (TurnsLeft(field) - 1f) / Mathf.Max(1, everyTurns - 1);
    public override string Status(FieldInPlay field) =>
        TurnsLeft(field) == 1 ? "The wish is granted on its owner's next turn" : "The wish is granted in " + TurnsLeft(field) + " of its owner's turns";
}
