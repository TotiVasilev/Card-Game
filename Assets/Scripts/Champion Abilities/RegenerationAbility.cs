using UnityEngine;

// Heals itself every turn.
[CreateAssetMenu(fileName = "New Regeneration", menuName = "Cards/Ability/Regeneration")]
public class RegenerationAbility : ChampionAbility {
    public int[] healing = { 2, 4, 8 };

    public override void OnTurnStart(MatchState match, ChampionInPlay self, AbilityUse use) => match.Heal(self, healing[self.Level]);
}
