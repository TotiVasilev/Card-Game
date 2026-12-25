using UnityEngine;

// Enemies with less health than it have less attack.
[CreateAssetMenu(fileName = "New Dread", menuName = "Cards/Ability/Dread")]
public class DreadAbility : ChampionAbility {
    public int[] loss = { 2, 3, 4 };

    public override int EnemyAttackLoss(ChampionInPlay self, ChampionInPlay enemy) => enemy.Health < self.Health ? loss[self.Level] : 0;

    public override void OnGrown(MatchState match, ChampionInPlay self, int levelBefore, AbilityUse use) {
        foreach (var enemy in self.Card.Owner.Enemy.Field)
            if (EnemyAttackLoss(self, enemy) > 0) match.Report(enemy, EffectKind.Dread, loss[self.Level]);
    }
}
