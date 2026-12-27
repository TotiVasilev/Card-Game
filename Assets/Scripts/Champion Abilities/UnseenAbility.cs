using UnityEngine;

// Attacks again after a Perfect Strike, once each turn. At first the strike has to defeat an enemy.
[CreateAssetMenu(menuName = "Cards/Abilities/Unseen")]
public class UnseenAbility : ChampionAbility {
    [Tooltip("Whether the Perfect Strike has to defeat an enemy, for the base, signature and final form.")]
    public bool[] needsDefeat = { true, false, false };
    [Tooltip("Edge it gets back at the same time, in each form.")]
    public int[] edge = { 0, 0, 1 };

    public override void OnAttacked(MatchState match, ChampionInPlay self, AttackResult attack, AbilityUse use) {
        if (!attack.Perfect || self.UsesThisTurn > 0 || !MatchState.IsInPlay(self) || needsDefeat[self.Level] && !attack.TargetDefeated) return;
        self.UsesThisTurn++;
        self.AttacksLeft++;
        match.Report(self, EffectKind.ExtraAttack, 1);
        match.Sharpen(self, edge[self.Level]);
    }
}
