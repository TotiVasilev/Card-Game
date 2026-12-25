using UnityEngine;

// Champions of its faction that are played beside it are stronger for good.
[CreateAssetMenu(fileName = "New Brood Mother", menuName = "Cards/Ability/Brood Mother")]
public class BroodMotherAbility : ChampionAbility {
    [Tooltip("Attack and defense.")]
    public int[] bonus = { 2, 3, 4 };

    public override void OnAllyPlayed(MatchState match, ChampionInPlay self, ChampionInPlay played, AbilityUse use) {
        if (played.Data.faction == self.Data.faction) match.Raise(played, bonus[self.Level], displayName);
    }
}
