using UnityEngine;

// Every enemy it defeats in a fight makes it stronger for good.
[CreateAssetMenu(fileName = "New Absorption", menuName = "Cards/Ability/Absorption")]
public class AbsorptionAbility : ChampionAbility {
    [Tooltip("Attack and defense for every enemy that it defeats in a fight.")]
    public int[] bonus = { 1, 2, 4 };

    public override void OnDefeated(MatchState match, ChampionInPlay self, ChampionInPlay fallen, ChampionInPlay killer, AbilityUse use) {
        if (killer == self && fallen.Card.Owner != self.Card.Owner) match.Raise(self, bonus[self.Level], displayName);
    }
}
