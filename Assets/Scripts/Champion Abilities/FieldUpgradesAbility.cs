using UnityEngine;

// The others of its faction are stronger while they hold an item.
[CreateAssetMenu(fileName = "New Field Upgrades", menuName = "Cards/Ability/Field Upgrades")]
public class FieldUpgradesAbility : ChampionAbility {
    [Tooltip("Attack and defense.")]
    public int[] bonus = { 2, 3, 4 };

    int Bonus(ChampionInPlay self, ChampionInPlay other) =>
        other.Equipment.Count > 0 && other.Data.faction == self.Data.faction ? bonus[self.Level] : 0;

    public override int AttackBonus(ChampionInPlay self, ChampionInPlay other) => Bonus(self, other);
    public override int DefenseBonus(ChampionInPlay self, ChampionInPlay other) => Bonus(self, other);

    public override void OnGrown(MatchState match, ChampionInPlay self, int levelBefore, AbilityUse use) {
        int gained = bonus[self.Level] - (levelBefore < 0 ? 0 : bonus[levelBefore]);
        if (gained <= 0) return;
        foreach (var other in self.Card.Owner.Field)
            if (other != self && Bonus(self, other) > 0) match.Report(other, EffectKind.Both, gained);
    }
}
