using UnityEngine;

// Champions of one faction are stronger the more cards lie in their owner's discard pile.
[CreateAssetMenu(fileName = "New Discard Attack", menuName = "Cards/Field/Discard Attack")]
public class DiscardAttackField : FieldData {
    [Header("Effect")]
    [Tooltip("This many cards in the discard pile give 1 attack.")]
    public int cardsPerAttack = 3;
    public int mostAttack = 6;

    int Total(FieldInPlay field) => Mathf.Min(field.Owner.Discard.Count / cardsPerAttack, mostAttack);

    public override int AttackBonus(FieldInPlay field, ChampionInPlay champion) =>
        string.IsNullOrEmpty(faction) || champion.Data.faction == faction ? Total(field) : 0;

    public override void OnPlayed(MatchState match, FieldInPlay field) {
        foreach (var champion in field.Owner.Field)
            if (AttackBonus(field, champion) > 0) match.Report(champion, EffectKind.Attack, Total(field));
    }

    public override string Status(FieldInPlay field) =>
        "Now giving +" + Total(field) + " attack (" + field.Owner.Discard.Count + (field.Owner.Discard.Count == 1 ? " card" : " cards") + " in the pile)";
}
