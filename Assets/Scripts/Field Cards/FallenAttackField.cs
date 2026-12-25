using System.Linq;
using UnityEngine;

// Champions of one faction are stronger the more of their kind lie in their owner's discard pile.
[CreateAssetMenu(fileName = "New Fallen Attack", menuName = "Cards/Field/Fallen Attack")]
public class FallenAttackField : FieldData {
    [Header("Effect")]
    [Tooltip("Attack for each of them.")]
    public int attack = 1;
    public int mostAttack = 4;

    static int Fallen(FieldInPlay field) =>
        field.Owner.Discard.Count(c => c.Data is ChampionData champion && (string.IsNullOrEmpty(field.Data.faction) || champion.faction == field.Data.faction));

    int Total(FieldInPlay field) => Mathf.Min(attack * Fallen(field), mostAttack);

    public override int AttackBonus(FieldInPlay field, ChampionInPlay champion) => Includes(champion) ? Total(field) : 0;

    public override void OnPlayed(MatchState match, FieldInPlay field) {
        foreach (var champion in field.Owner.Field)
            if (AttackBonus(field, champion) > 0) match.Report(champion, EffectKind.Attack, Total(field));
    }

    public override float Heat(FieldInPlay field) => (float)Total(field) / mostAttack;
    public override string Status(FieldInPlay field) => "Now giving +" + Total(field) + " attack (" + Fallen(field) + " in the pile)";
}
