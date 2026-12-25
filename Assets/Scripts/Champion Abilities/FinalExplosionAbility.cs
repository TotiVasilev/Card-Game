using System.Linq;
using UnityEngine;

// When it falls, it takes the strongest enemy with it.
[CreateAssetMenu(fileName = "New Final Explosion", menuName = "Cards/Ability/Final Explosion")]
public class FinalExplosionAbility : ChampionAbility {
    [Tooltip("Damage to the enemy champion with the most attack.")]
    public int[] damage = { 4, 8, 16 };

    public override EffectLook Look => EffectLook.Blast;

    public override void OnFallen(MatchState match, ChampionInPlay self, AbilityUse use) {
        var strongest = match.EnemyOf(self.Card.Owner).Field.OrderByDescending(c => c.Attack).ThenBy(c => c.Card.Slot).FirstOrDefault();
        if (strongest != null) match.DealDamage(strongest, damage[self.Level]);
    }
}
