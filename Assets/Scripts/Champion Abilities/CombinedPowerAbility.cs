using System.Linq;
using UnityEngine;

// Becomes stronger for good with every new form, for each other champion of its owner.
[CreateAssetMenu(fileName = "New Combined Power", menuName = "Cards/Ability/Combined Power")]
public class CombinedPowerAbility : ChampionAbility {
    [Tooltip("Attack and defense for each other champion when it is played, and when it reaches the signature and the final form.")]
    public int[] bonus = { 1, 2, 3 };

    public override void OnGrown(MatchState match, ChampionInPlay self, int levelBefore, AbilityUse use) {
        int friends = self.Card.Owner.Field.Count(c => c != self);
        if (friends > 0) match.Raise(self, friends * bonus[self.Level], displayName);
    }
}
