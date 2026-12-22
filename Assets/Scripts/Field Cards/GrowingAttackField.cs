using UnityEngine;

// Champions of one faction get stronger every turn while this card is in play.
[CreateAssetMenu(fileName = "New Growing Attack", menuName = "Cards/Field/Growing Attack")]
public class GrowingAttackField : FieldData {
    [Header("Effect")]
    [Tooltip("Total attack bonus on the turn it is played, on its owner's next turn, and so on. The last one stays.")]
    public int[] totals = { 1, 3, 6, 9 };

    int Total(FieldInPlay field) => totals[Mathf.Min(field.Turns, totals.Length - 1)];

    public override int AttackBonus(FieldInPlay field, ChampionInPlay champion) =>
        string.IsNullOrEmpty(faction) || champion.Data.faction == faction ? Total(field) : 0;

    public override void OnPlayed(MatchState match, FieldInPlay field) => Report(match, field, Total(field));

    public override void OnTurnStart(MatchState match, FieldInPlay field) {
        if (match.Active != field.Owner) return;
        int before = Total(field);
        field.Turns++;
        if (Total(field) > before) Report(match, field, Total(field) - before);
    }

    void Report(MatchState match, FieldInPlay field, int gained) {
        foreach (var champion in field.Owner.Field)
            if (AttackBonus(field, champion) > 0) match.Report(champion, EffectKind.Attack, gained);
    }

    public override string Status(FieldInPlay field) => "Now giving +" + Total(field) + " attack";
}
