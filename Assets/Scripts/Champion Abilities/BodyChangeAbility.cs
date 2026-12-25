using System.Linq;
using UnityEngine;

// Takes the strength of the strongest enemy whenever it comes into a new form.
[CreateAssetMenu(fileName = "New Body Change", menuName = "Cards/Ability/Body Change")]
public class BodyChangeAbility : ChampionAbility {
    [Tooltip("The most attack it takes.")]
    public int[] attack = { 2, 3, 5 };

    public override void OnGrown(MatchState match, ChampionInPlay self, int levelBefore, AbilityUse use) {
        var victim = self.Card.Owner.Enemy.Field.OrderByDescending(c => c.Attack).ThenBy(c => c.Card.Slot).FirstOrDefault();
        if (victim != null) match.StealAttack(self, victim, attack[self.Level], displayName);
    }

    public override Buff Status(ChampionInPlay self) => self.Harvested == 0 ? default
        : new Buff(displayName, new Sign("+" + self.Harvested, Icon.Attack), "+" + self.Harvested + " attack taken from enemies");
}
