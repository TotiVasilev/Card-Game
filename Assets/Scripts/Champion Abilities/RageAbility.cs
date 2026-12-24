using UnityEngine;

// Gets stronger every time it takes damage and survives.
[CreateAssetMenu(fileName = "New Rage", menuName = "Cards/Ability/Rage")]
public class RageAbility : ChampionAbility {
    public int[] attack = { 1, 2, 4 };
    public int[] healing = { 0, 0, 2 };

    public override void OnHurt(MatchState match, ChampionInPlay self, AbilityUse use) {
        self.Harvested += attack[self.Level];
        self.AddBonus(attack[self.Level], 0);
        match.Report(self, EffectKind.Attack, attack[self.Level]);
        match.Heal(self, healing[self.Level]);
    }

    public override Buff Status(ChampionInPlay self) => self.Harvested == 0 ? default
        : new Buff(displayName, new Sign("+" + self.Harvested, Icon.Attack), "+" + self.Harvested + " attack from the hits it took");
}
