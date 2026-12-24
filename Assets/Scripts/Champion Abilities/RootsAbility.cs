using UnityEngine;

// Gets tougher at the start of its owner's turns, a few times in every form.
[CreateAssetMenu(fileName = "New Roots", menuName = "Cards/Ability/Roots")]
public class RootsAbility : ChampionAbility {
    public int[] defense = { 1, 2, 3 };
    [Tooltip("How often in each form.")]
    [Min(1)] public int times = 3;

    public override void OnGrown(MatchState match, ChampionInPlay self, int levelBefore, AbilityUse use) => self.RootedTimes = 0;

    public override void OnTurnStart(MatchState match, ChampionInPlay self, AbilityUse use) {
        if (self.RootedTimes >= times) return;
        self.RootedTimes++;
        self.Rooted += defense[self.Level];
        self.AddBonus(0, defense[self.Level]);
        match.Report(self, EffectKind.Defense, defense[self.Level]);
    }

    public override Buff Status(ChampionInPlay self) => self.Rooted == 0 ? default
        : new Buff(displayName, new Sign("+" + self.Rooted, Icon.Defense), "+" + self.Rooted + " defense from its roots"
            + (self.RootedTimes < times ? ", still growing" : ""));
}
