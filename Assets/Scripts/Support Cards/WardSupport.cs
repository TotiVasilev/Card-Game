using UnityEngine;

// Protects a champion from the next damage it would take.
[CreateAssetMenu(fileName = "New Ward", menuName = "Cards/Support/Ward")]
public class WardSupport : SupportData {
    public override bool Stays => true;
    public override bool CanTarget(ChampionInPlay champion) => !champion.Warded;
    public override void Apply(MatchState match, PlayerState user, ChampionInPlay target, Card choice) => target.Warded = true;
    public override Sign[] Signs(ChampionInPlay champion) => new[] { new Sign("", Icon.Ward) };
    public override string Summary => "Blocks the next damage";
    public override string Requirement => "You need a champion without a ward to use " + displayName + ".";
}
