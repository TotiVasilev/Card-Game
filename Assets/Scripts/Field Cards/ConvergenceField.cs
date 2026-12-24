using System.Linq;
using UnityEngine;

// Champions of one faction are stronger for every one of them in play.
[CreateAssetMenu(fileName = "New Convergence", menuName = "Cards/Field/Convergence")]
public class ConvergenceField : FieldData {
    [Header("Effect")]
    [Tooltip("Attack and defense for each different champion.")]
    public int forEach = 1;
    [Tooltip("More than this many don't count.")]
    public int most = 4;

    int Bonus(FieldInPlay field) => forEach * Mathf.Min(most, field.Owner.Field.Where(Includes).Select(c => c.Data).Distinct().Count());

    public override int AttackBonus(FieldInPlay field, ChampionInPlay champion) => Includes(champion) ? Bonus(field) : 0;
    public override int DefenseBonus(FieldInPlay field, ChampionInPlay champion) => Includes(champion) ? Bonus(field) : 0;

    public override void OnPlayed(MatchState match, FieldInPlay field) {
        foreach (var champion in field.Owner.Field.Where(Includes)) match.Report(champion, EffectKind.Attack, Bonus(field));
    }

    public override float Heat(FieldInPlay field) => (float)Bonus(field) / (forEach * most);
    public override string Status(FieldInPlay field) => Bonus(field) == 0 ? "Waiting for a champion" : "Now giving +" + Bonus(field) + " attack and defense";
}
