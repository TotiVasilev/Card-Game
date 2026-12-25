using UnityEngine;

// Hits champions harder that are stronger than itself.
[CreateAssetMenu(fileName = "New Hidden Power", menuName = "Cards/Ability/Hidden Power")]
public class HiddenPowerAbility : ChampionAbility {
    [Tooltip("Damage on top for enemies with more attack than it has.")]
    public int[] extraDamage = { 2, 4, 8 };

    public override int DamageAgainst(ChampionInPlay self, ChampionInPlay enemy) => enemy.Attack > self.Attack ? extraDamage[self.Level] : 0;
}
