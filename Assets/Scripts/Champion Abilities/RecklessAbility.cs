using UnityEngine;

// Hits harder than its attack says, and hurts itself every time.
[CreateAssetMenu(fileName = "New Reckless", menuName = "Cards/Ability/Reckless")]
public class RecklessAbility : ChampionAbility {
    public int[] extraDamage = { 2, 4, 8 };
    [Tooltip("Damage each attack does to the champion itself.")]
    public int[] recoil = { 1, 2, 3 };
    [Tooltip("Can attack again after defeating a champion, once each turn.")]
    public bool[] attacksAgain = { false, false, true };

    public override int AttackDamage(ChampionInPlay self) => extraDamage[self.Level];
    public override int Recoil(ChampionInPlay self) => recoil[self.Level];

    public override void OnDefeated(MatchState match, ChampionInPlay self, ChampionInPlay fallen, ChampionInPlay killer, AbilityUse use) {
        // Only for its own attacks, not when it hits back.
        if (killer != self || !attacksAgain[self.Level] || self.UsesThisTurn > 0 || match.Active != self.Card.Owner) return;
        self.UsesThisTurn++;
        self.AttacksLeft++;
        match.Report(self, EffectKind.ExtraAttack, 1);
    }
}
