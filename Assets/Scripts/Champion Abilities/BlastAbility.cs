using System.Linq;
using UnityEngine;

// Explodes when it is defeated and hurts every champion on both sides.
[CreateAssetMenu(fileName = "New Blast", menuName = "Cards/Ability/Blast")]
public class BlastAbility : ChampionAbility {
    public int[] damage = { 2, 4, 8 };
    [Tooltip("Life the opponent loses in the explosion.")]
    public int[] lifeLoss = { 0, 0, 3 };

    public override EffectLook Look => EffectLook.Blast;

    public override void OnFallen(MatchState match, ChampionInPlay self, AbilityUse use) {
        match.DealDamage(match.Human.Field.Concat(match.Opponent.Field), damage[self.Level]);
        if (lifeLoss[self.Level] > 0) match.DamagePlayer(match.EnemyOf(self.Card.Owner), lifeLoss[self.Level], use);
    }
}
