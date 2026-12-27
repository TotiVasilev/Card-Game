using UnityEngine;

// Makes illusions with every form. Each of them takes a hit for the champions of its faction.
[CreateAssetMenu(menuName = "Cards/Abilities/Foxfire")]
public class FoxfireAbility : ChampionAbility {
    [Tooltip("Illusions it has when it reaches the base, signature and final form.")]
    public int[] illusions = { 1, 2, 3 };

    public override EffectLook Look => EffectLook.FromAbove;
    public override void OnGrown(MatchState match, ChampionInPlay self, int levelBefore, AbilityUse use) => match.Conjure(self, illusions[self.Level]);

    public override Buff Status(ChampionInPlay self) => self.Illusions <= 0 ? default
        : new Buff(displayName, new Sign(self.Illusions.ToString(), Icon.Illusion), self.Illusions == 1 ? "An illusion takes the next hit on your Silent Blades champions" : "Illusions take the next " + self.Illusions + " hits on your Silent Blades champions");
}
