using System.Linq;
using UnityEngine;

// Heals its player's champions every turn. At its strongest it also saves one from being defeated.
[CreateAssetMenu(fileName = "New Healer", menuName = "Cards/Ability/Healer")]
public class HealerAbility : ChampionAbility {
    public int[] healing = { 2, 2, 4 };
    [Tooltip("Heals all champions instead of only the most damaged one.")]
    public bool[] everyone = { false, true, true };
    [Tooltip("Once per match, another champion that would be defeated stays at 1 defense.")]
    public bool[] saves = { false, false, true };

    public override void OnTurnStart(MatchState match, ChampionInPlay self, AbilityUse use) {
        var field = self.Card.Owner.Field;
        if (everyone[self.Level]) foreach (var champion in field) match.Heal(champion, healing[self.Level]);
        else match.Heal(field.OrderByDescending(c => c.Damage).First(), healing[self.Level]);
    }

    public override bool CanSave(ChampionInPlay self) => saves[self.Level] && !self.Card.Owner.SaveUsed;

    public override Buff Status(ChampionInPlay self) => CanSave(self)
        ? new Buff(displayName, new Sign("", Icon.Health), "Can still save another champion once") : default;
}
