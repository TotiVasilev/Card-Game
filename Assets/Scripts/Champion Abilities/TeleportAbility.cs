using UnityEngine;

// Attacks in the turn it is played, and once more in every turn in which it comes into a new form.
[CreateAssetMenu(fileName = "New Teleport", menuName = "Cards/Ability/Teleport")]
public class TeleportAbility : ChampionAbility {
    [Tooltip("Attacks when it is played, and when it reaches the signature and the final form.")]
    public int[] attacks = { 1, 1, 1 };

    public override void OnGrown(MatchState match, ChampionInPlay self, int levelBefore, AbilityUse use) {
        int more = attacks[self.Level];
        if (more <= 0 || self.Frozen) return;
        self.AttacksLeft += more;
        match.Report(self, EffectKind.ExtraAttack, more);
    }
}
