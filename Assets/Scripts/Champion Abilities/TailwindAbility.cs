using System.Linq;
using UnityEngine;

// Its owner can trade cards without spending actions, which lifts the whole faction in the end.
[CreateAssetMenu(fileName = "New Tailwind", menuName = "Cards/Ability/Tailwind")]
public class TailwindAbility : ChampionAbility {
    [Tooltip("Trades that cost no action each turn.")]
    public int[] trades = { 1, 2, 2 };
    [Tooltip("Attack that champions of its faction get until the end of the turn for each of these trades.")]
    public int[] attack = { 0, 0, 2 };

    public override int FreeTrades(ChampionInPlay self) => trades[self.Level];

    public override void OnTraded(MatchState match, ChampionInPlay self, int number, AbilityUse use) {
        if (number > trades[self.Level] || attack[self.Level] <= 0) return;
        foreach (var champion in self.Card.Owner.Field.Where(c => c.Data.faction == self.Data.faction)) {
            champion.TurnAttack += attack[self.Level];
            champion.Lifted += attack[self.Level];
            champion.LiftedBy = displayName;
            match.Report(champion, EffectKind.Attack, attack[self.Level]);
        }
    }
}
