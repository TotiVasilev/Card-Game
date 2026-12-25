using UnityEngine;

// Losing a friend makes it stronger for good.
[CreateAssetMenu(fileName = "New Super Saiyan", menuName = "Cards/Ability/Super Saiyan")]
public class SuperSaiyanAbility : ChampionAbility {
    [Tooltip("Attack and defense for every other champion of its player that is defeated.")]
    public int[] bonus = { 2, 3, 5 };

    public override void OnDefeated(MatchState match, ChampionInPlay self, ChampionInPlay fallen, ChampionInPlay killer, AbilityUse use) {
        if (fallen.Card.Owner == self.Card.Owner) match.Raise(self, bonus[self.Level], displayName);
    }
}
