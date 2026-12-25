using UnityEngine;

// It eats every enemy that it defeats in a fight: that heals it, and its owner draws a card.
[CreateAssetMenu(fileName = "New Candy Beam", menuName = "Cards/Ability/Candy Beam")]
public class CandyBeamAbility : ChampionAbility {
    [Tooltip("Health for every enemy that it defeats in a fight.")]
    public int[] healing = { 3, 6, 12 };
    [Min(0)] public int cards = 1;

    public override void OnDefeated(MatchState match, ChampionInPlay self, ChampionInPlay fallen, ChampionInPlay killer, AbilityUse use) {
        if (killer != self || fallen.Card.Owner == self.Card.Owner) return;
        match.Heal(self, healing[self.Level]);
        for (int i = 0; i < cards; i++) {
            var card = self.Card.Owner.Draw();
            if (card != null) use.Drawn.Add(card);
        }
    }
}
