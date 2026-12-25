using UnityEngine;

// Its next attack is stronger after a turn without one. New champions rest in the turn they are played.
[CreateAssetMenu(fileName = "New Overcharge", menuName = "Cards/Ability/Overcharge")]
public class OverchargeAbility : ChampionAbility {
    public int[] damage = { 3, 6, 12 };

    public override int AttackDamage(ChampionInPlay self) => self.Charged ? damage[self.Level] : 0;

    public override void OnTurnStart(MatchState match, ChampionInPlay self, AbilityUse use) {
        if (!self.Rested || self.Charged) return;
        self.Charged = true;
        match.Report(self, EffectKind.Charge, damage[self.Level]);
    }

    public override Buff Status(ChampionInPlay self) => !self.Charged ? default
        : new Buff(displayName, new Sign("+" + damage[self.Level], Icon.Charge), "+" + damage[self.Level] + " damage with its next attack");
}
