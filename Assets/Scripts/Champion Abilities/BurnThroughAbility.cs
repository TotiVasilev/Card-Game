using UnityEngine;

// What its attack doesn't need to defeat a champion goes on to the enemy player.
[CreateAssetMenu(fileName = "New Burn Through", menuName = "Cards/Ability/Burn Through")]
public class BurnThroughAbility : ChampionAbility {
    [Tooltip("The most damage that goes on to the player.")]
    public int[] most = { 3, 6, 10 };

    public override int BurnsThrough(ChampionInPlay self) => most[self.Level];

    public override void OnAttacked(MatchState match, ChampionInPlay self, AttackResult attack, AbilityUse use) {
        int damage = Mathf.Min(attack.Leftover, most[self.Level]);
        if (attack.TargetDefeated && damage > 0) match.DamagePlayer(match.EnemyOf(self.Card.Owner), damage, use);
    }
}
