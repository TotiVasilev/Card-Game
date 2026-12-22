using UnityEngine;

// Stops an enemy champion from attacking during its owner's next turn. It still hits back when attacked.
[CreateAssetMenu(fileName = "New Freeze", menuName = "Cards/Support/Freeze")]
public class FreezeSupport : SupportData {
    public override SupportTarget Target => SupportTarget.EnemyChampion;
    public override bool CanTarget(ChampionInPlay champion) => !champion.Frozen;
    public override void Apply(MatchState match, PlayerState user, ChampionInPlay target, Card choice) => target.Frozen = true;
    public override string Preview => "Frozen";
    public override float Value(MatchState match, PlayerState user, ChampionInPlay target, Card choice) => target.Attack;
}
