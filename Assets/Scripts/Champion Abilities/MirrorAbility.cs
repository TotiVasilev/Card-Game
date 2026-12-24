using UnityEngine;

// Enemies that attack a champion of its faction hurt themselves.
[CreateAssetMenu(fileName = "New Mirror", menuName = "Cards/Ability/Mirror")]
public class MirrorAbility : ChampionAbility {
    public int[] damage = { 1, 2, 4 };

    public override int Reflects(ChampionInPlay self, ChampionInPlay attacked) =>
        attacked.Data.faction == self.Data.faction ? damage[self.Level] : 0;

    public override void OnAttackedBy(MatchState match, ChampionInPlay self, AttackResult attack, AbilityUse use) {
        int amount = Reflects(self, attack.Target);
        if (amount > 0) match.DealDamage(attack.Attacker, amount);
    }
}
