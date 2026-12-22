using UnityEngine;

// Damages an enemy champion.
[CreateAssetMenu(fileName = "New Damage", menuName = "Cards/Support/Damage")]
public class DamageSupport : SupportData {
    [Header("Effect")]
    public int damage = 4;

    public override SupportTarget Target => SupportTarget.EnemyChampion;
    public override void Apply(MatchState match, PlayerState user, ChampionInPlay target, Card choice) => match.DealDamage(target, damage);
    public override string Preview => "-" + damage;
    public override string PreviewOn(ChampionInPlay champion) =>
        champion.Warded ? "Blocked" : "-" + damage + (damage >= champion.Health ? "\nDefeated" : "");

    public override float Value(MatchState match, PlayerState user, ChampionInPlay target, Card choice) =>
        target.Warded ? 0 : target.Attack + (damage >= target.Health ? 100 : 0);
}
