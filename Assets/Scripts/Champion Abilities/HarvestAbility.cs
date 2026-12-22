using UnityEngine;

// Grows whenever another champion is defeated.
[CreateAssetMenu(fileName = "New Harvest", menuName = "Cards/Ability/Harvest")]
public class HarvestAbility : ChampionAbility {
    public int[] attack = { 1, 2, 2 };
    public int[] healing = { 0, 2, 2 };
    [Tooltip("Life the opponent loses when this champion defeats another one in a fight and survives.")]
    public int[] lifeLoss = { 0, 0, 3 };

    public override void OnDefeated(MatchState match, ChampionInPlay self, ChampionInPlay fallen, ChampionInPlay killer, AbilityUse use) {
        self.Harvested += attack[self.Level];
        self.AddBonus(attack[self.Level], 0);
        match.Report(self, EffectKind.Attack, attack[self.Level]);
        match.Heal(self, healing[self.Level]);
        if (killer == self && lifeLoss[self.Level] > 0) match.DamagePlayer(match.EnemyOf(self.Card.Owner), lifeLoss[self.Level], use);
    }

    public override Buff Status(ChampionInPlay self) => self.Harvested == 0 ? default
        : new Buff(displayName, new Sign("+" + self.Harvested, Icon.Attack), "+" + self.Harvested + " attack from the fallen");
}
