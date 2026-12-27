using UnityEngine;

// Arrives with some Edge and has all of it with every new form. In the final form a Perfect Strike leaves some behind.
[CreateAssetMenu(menuName = "Cards/Abilities/Quick Draw")]
public class QuickDrawAbility : ChampionAbility {
    [Tooltip("Edge it gets with the base, signature and final form.")]
    public int[] edge = { 1, 2, 2 };
    [Tooltip("Edge it still has after a Perfect Strike, in each form.")]
    public int[] kept = { 0, 0, 1 };

    public override void OnGrown(MatchState match, ChampionInPlay self, int levelBefore, AbilityUse use) => match.Sharpen(self, edge[self.Level]);

    public override void OnAttacked(MatchState match, ChampionInPlay self, AttackResult attack, AbilityUse use) {
        if (attack.Perfect && MatchState.IsInPlay(self)) match.Sharpen(self, kept[self.Level]);
    }
}
