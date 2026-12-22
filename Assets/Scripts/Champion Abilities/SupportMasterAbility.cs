using UnityEngine;

// Makes its player's support cards better.
[CreateAssetMenu(fileName = "New Support Master", menuName = "Cards/Ability/Support Master")]
public class SupportMasterAbility : ChampionAbility {
    [Tooltip("Cards drawn after the first support card of a turn.")]
    public int[] draws = { 1, 1, 1 };
    [Tooltip("Whether the first support card of a turn costs no action.")]
    public bool[] freeFirst = { false, true, true };
    [Tooltip("Damage to a random enemy champion after every support card.")]
    public int[] damage = { 0, 0, 3 };

    public override bool FreeFirstSupport(ChampionInPlay self) => freeFirst[self.Level];

    public override void OnSupportPlayed(MatchState match, ChampionInPlay self, bool firstThisTurn, AbilityUse use) {
        var owner = self.Card.Owner;
        if (firstThisTurn)
            for (int i = 0; i < draws[self.Level] && owner.Deck.Count > 0; i++) use.Drawn.Add(match.DrawRandom(owner, c => true));
        var enemies = match.EnemyOf(owner).Field;
        if (damage[self.Level] > 0 && enemies.Count > 0) match.DealDamage(enemies[match.Random.Next(enemies.Count)], damage[self.Level]);
    }
}
