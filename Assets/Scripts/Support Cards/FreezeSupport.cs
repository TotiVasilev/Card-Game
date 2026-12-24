using UnityEngine;

// Stops an enemy champion from attacking during its owner's next turn. It still hits back when attacked.
[CreateAssetMenu(fileName = "New Freeze", menuName = "Cards/Support/Freeze")]
public class FreezeSupport : SupportData {
    public override SupportTarget Target => SupportTarget.EnemyChampion;
    public override bool CanTarget(ChampionInPlay champion) => !champion.Frozen;
    public override void Apply(MatchState match, PlayerState user, ChampionInPlay target, Card choice) => match.Freeze(target, null);
    public override bool Lingers => true;
    public override string Summary => "Can't attack on its next turn";
    public override Sign[] Signs(ChampionInPlay champion) => new[] { new Sign("", Icon.Frozen) };
    public override float Value(MatchState match, PlayerState user, ChampionInPlay target, Card choice) => target.Attack;
}
