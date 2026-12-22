using UnityEngine;

// Lets a champion attack one more time this turn, even if it was only just played.
[CreateAssetMenu(fileName = "New Extra Attack", menuName = "Cards/Support/Extra Attack")]
public class ExtraAttackSupport : SupportData {
    public override void Apply(MatchState match, PlayerState user, ChampionInPlay target, Card choice) => target.AttacksLeft++;
    public override string Preview => "Extra attack";
    public override string PreviewOn(ChampionInPlay champion) => champion.AttacksLeft > 0 ? "Attacks again" : "Can attack now";
    public override float Value(MatchState match, PlayerState user, ChampionInPlay target, Card choice) => target.Attack;
}
