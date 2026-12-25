using UnityEngine;

// Damages an enemy champion.
[CreateAssetMenu(fileName = "New Damage", menuName = "Cards/Support/Damage")]
public class DamageSupport : SupportData {
    [Header("Effect")]
    public int damage = 4;

    public override SupportTarget Target => SupportTarget.EnemyChampion;
    public override void Apply(MatchState match, PlayerState user, ChampionInPlay target, Card choice) => match.DealDamage(target, damage);
    public override Sign[] Signs(ChampionInPlay champion) => Sign.ForDamage(champion, damage);

    public override float Value(MatchState match, PlayerState user, ChampionInPlay target, Card choice) =>
        target.Warded || damage <= target.Shield ? 0 : target.Attack + (target.FallsTo(damage) ? 100 : 0);
}
