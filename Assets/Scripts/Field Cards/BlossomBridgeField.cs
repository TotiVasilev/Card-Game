using UnityEngine;

// The first champion of its faction that is played each turn arrives with Edge.
[CreateAssetMenu(menuName = "Cards/Field/Blossom Bridge")]
public class BlossomBridgeField : FieldData {
    [Tooltip("Edge it gets.")]
    public int edge = 1;

    public override EffectLook Look => EffectLook.FromAbove;

    public override void OnDeployed(MatchState match, FieldInPlay field, ChampionInPlay champion, AbilityUse use) {
        if (field.UsesThisTurn > 0 || !Includes(champion) || !champion.Data.usesEdge) return;
        field.UsesThisTurn++;
        match.Sharpen(champion, edge);
    }
}
