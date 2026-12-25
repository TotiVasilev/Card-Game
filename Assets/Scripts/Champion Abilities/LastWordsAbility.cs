using System.Linq;
using UnityEngine;

// When it falls, the strongest of its friends becomes stronger for good.
[CreateAssetMenu(fileName = "New Last Words", menuName = "Cards/Ability/Last Words")]
public class LastWordsAbility : ChampionAbility {
    [Tooltip("Attack and defense for the champion of its player with the most attack.")]
    public int[] bonus = { 2, 4, 8 };

    public override void OnFallen(MatchState match, ChampionInPlay self, AbilityUse use) {
        var friend = self.Card.Owner.Field.OrderByDescending(c => c.Attack).ThenBy(c => c.Card.Slot).FirstOrDefault();
        if (friend != null) match.Raise(friend, bonus[self.Level], displayName);
    }
}
