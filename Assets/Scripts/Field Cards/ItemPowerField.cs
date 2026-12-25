using UnityEngine;

// Champions of one faction are stronger while they hold an item.
[CreateAssetMenu(fileName = "New Item Power", menuName = "Cards/Field/Item Power")]
public class ItemPowerField : FieldData {
    [Header("Effect")]
    [Tooltip("Attack and defense.")]
    public int bonus = 2;

    int Bonus(ChampionInPlay champion) => Includes(champion) && champion.Equipment.Count > 0 ? bonus : 0;

    public override int AttackBonus(FieldInPlay field, ChampionInPlay champion) => Bonus(champion);
    public override int DefenseBonus(FieldInPlay field, ChampionInPlay champion) => Bonus(champion);

    public override void OnPlayed(MatchState match, FieldInPlay field) {
        foreach (var champion in field.Owner.Field)
            if (Bonus(champion) > 0) match.Report(champion, EffectKind.Both, bonus);
    }
}
