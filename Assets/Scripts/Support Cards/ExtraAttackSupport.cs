using UnityEngine;

// Lets a champion attack one more time this turn, even if it was only just played.
[CreateAssetMenu(fileName = "New Extra Attack", menuName = "Cards/Support/Extra Attack")]
public class ExtraAttackSupport : SupportData {
    public override void Apply(MatchState match, PlayerState user, ChampionInPlay target, Card choice) => target.AttacksLeft++;
    public override bool Lingers => true;
    public override bool StillAffects(ChampionInPlay champion) => champion.Ready;
    public override string Summary => "One extra attack this turn";
    public override Sign[] Signs(ChampionInPlay champion) => new[] { new Sign("+1", Icon.ExtraAttack) };
    public override float Value(MatchState match, PlayerState user, ChampionInPlay target, Card choice) => target.Attack;
}
