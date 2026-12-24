using UnityEngine;

// Champions of one faction get tougher every turn while this card is in play.
[CreateAssetMenu(fileName = "New Growing Defense", menuName = "Cards/Field/Growing Defense")]
public class GrowingDefenseField : FieldData {
    [Header("Effect")]
    [Tooltip("Total defense bonus on the turn it is played, on its owner's next turn, and so on. The last one stays.")]
    public int[] totals = { 1, 2, 3, 4, 5, 6 };

    int Total(FieldInPlay field) => totals[Mathf.Min(field.Turns, totals.Length - 1)];

    public override int DefenseBonus(FieldInPlay field, ChampionInPlay champion) => Includes(champion) ? Total(field) : 0;

    public override void OnPlayed(MatchState match, FieldInPlay field) => Report(match, field, Total(field));

    public override void OnTurnStart(MatchState match, FieldInPlay field) {
        if (match.Active != field.Owner) return;
        int before = Total(field);
        field.Turns++;
        if (Total(field) > before) Report(match, field, Total(field) - before);
    }

    void Report(MatchState match, FieldInPlay field, int gained) {
        foreach (var champion in field.Owner.Field)
            if (Includes(champion)) match.Report(champion, EffectKind.Defense, gained);
    }

    public override string Status(FieldInPlay field) => "Now giving +" + Total(field) + " defense";
}
