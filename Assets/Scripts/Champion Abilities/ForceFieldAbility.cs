using UnityEngine;

// A shield takes the first damage of every round.
[CreateAssetMenu(fileName = "New Force Field", menuName = "Cards/Ability/Force Field")]
public class ForceFieldAbility : ChampionAbility {
    public int[] shield = { 2, 4, 8 };

    public override void OnGrown(MatchState match, ChampionInPlay self, int levelBefore, AbilityUse use) => Renew(match, self);
    public override void OnTurnStart(MatchState match, ChampionInPlay self, AbilityUse use) => Renew(match, self);

    void Renew(MatchState match, ChampionInPlay self) {
        if (self.Shield >= shield[self.Level]) return;
        self.Shield = shield[self.Level];
        match.Report(self, EffectKind.Shield, self.Shield);
    }

    public override Buff Status(ChampionInPlay self) => self.Shield == 0 ? default
        : new Buff(displayName, new Sign(self.Shield.ToString(), Icon.Barrier), "Absorbs the next " + self.Shield + " damage");
}
