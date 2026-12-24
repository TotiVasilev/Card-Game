using UnityEngine;

// Hits champions harder that have already lost health.
[CreateAssetMenu(fileName = "New Bloodscent", menuName = "Cards/Ability/Bloodscent")]
public class BloodscentAbility : ChampionAbility {
    public int[] extraDamage = { 2, 4, 8 };

    public override int DamageAgainst(ChampionInPlay self, ChampionInPlay enemy) => enemy.Damage > 0 ? extraDamage[self.Level] : 0;
}
