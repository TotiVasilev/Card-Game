using UnityEngine;

// The other champions of its player are stronger.
[CreateAssetMenu(fileName = "New Rally", menuName = "Cards/Ability/Rally")]
public class RallyAbility : ChampionAbility {
    public int[] attack = { 1, 2, 3 };

    public override int AttackBonus(ChampionInPlay self, ChampionInPlay other) => attack[self.Level];

    public override void OnGrown(MatchState match, ChampionInPlay self, int levelBefore, AbilityUse use) {
        int gained = attack[self.Level] - (levelBefore < 0 ? 0 : attack[levelBefore]);
        if (gained <= 0) return;
        foreach (var other in self.Card.Owner.Field)
            if (other != self) match.Report(other, EffectKind.Attack, gained);
    }
}
