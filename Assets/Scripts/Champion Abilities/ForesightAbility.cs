using UnityEngine;

// Its owner draws whenever it comes into a new form.
[CreateAssetMenu(fileName = "New Foresight", menuName = "Cards/Ability/Foresight")]
public class ForesightAbility : ChampionAbility {
    [Tooltip("Cards when it is played, and when it reaches the signature and the final form.")]
    public int[] cards = { 1, 1, 2 };

    public override void OnGrown(MatchState match, ChampionInPlay self, int levelBefore, AbilityUse use) {
        for (int i = 0; i < cards[self.Level]; i++) {
            var card = self.Card.Owner.Draw();
            if (card != null) use.Drawn.Add(card);
        }
    }
}
