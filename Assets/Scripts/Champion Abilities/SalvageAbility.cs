using UnityEngine;

// Makes something out of the first champion its player loses each turn.
[CreateAssetMenu(fileName = "New Salvage", menuName = "Cards/Ability/Salvage")]
public class SalvageAbility : ChampionAbility {
    public int[] draws = { 1, 1, 1 };
    [Tooltip("Healing for the other champions of its player.")]
    public int[] healing = { 0, 3, 3 };
    [Tooltip("The defeated champion goes to its owner's hand instead of the discard pile.")]
    public bool[] returns = { false, false, true };

    public override void OnDefeated(MatchState match, ChampionInPlay self, ChampionInPlay fallen, ChampionInPlay killer, AbilityUse use) {
        var owner = self.Card.Owner;
        if (fallen.Card.Owner != owner || self.UsesThisTurn > 0) return;
        self.UsesThisTurn++;
        for (int i = 0; i < draws[self.Level]; i++) {
            var card = owner.Draw();
            if (card != null) use.Drawn.Add(card);
        }
        foreach (var other in owner.Field) if (other != self) match.Heal(other, healing[self.Level]);
        if (returns[self.Level]) match.ReturnToHand(fallen, use);
    }
}
