using UnityEngine;

// Sends out ghosts whenever it comes into a new form. Each of them explodes on a random enemy.
[CreateAssetMenu(fileName = "New Ghosts", menuName = "Cards/Ability/Ghosts")]
public class GhostsAbility : ChampionAbility {
    [Tooltip("Damage of every ghost.")]
    public int[] damage = { 2, 3, 4 };
    [Tooltip("Ghosts when it is played, and when it reaches the signature and the final form.")]
    public int[] ghosts = { 1, 2, 3 };

    public override void OnGrown(MatchState match, ChampionInPlay self, int levelBefore, AbilityUse use) {
        var enemies = match.EnemyOf(self.Card.Owner).Field;
        int level = self.Level;
        for (int i = 0; i < ghosts[level] && enemies.Count > 0; i++)
            match.DealDamage(enemies[match.Random.Next(enemies.Count)], damage[level]);
    }
}
