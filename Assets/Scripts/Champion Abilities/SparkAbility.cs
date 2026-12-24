using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Hits champions at the start of its owner's turn, and not only those of the opponent.
[CreateAssetMenu(fileName = "New Spark", menuName = "Cards/Ability/Spark")]
public class SparkAbility : ChampionAbility {
    [Tooltip("Hits one random champion on either side, itself included, instead of choosing by side.")]
    public bool[] anyone = { true, false, false };
    [Tooltip("Damage to a random enemy, or to anyone.")]
    public int[] damage = { 2, 3, 5 };
    [Tooltip("Damage to another random champion of its own player.")]
    public int[] ownDamage = { 0, 1, 2 };
    [Tooltip("Hits every enemy and every other champion of its player instead of one of each.")]
    public bool[] everyone = { false, false, true };

    public override EffectLook Look => EffectLook.Lightning;

    public override void OnTurnStart(MatchState match, ChampionInPlay self, AbilityUse use) {
        var own = self.Card.Owner.Field;
        var enemies = match.EnemyOf(self.Card.Owner).Field;
        if (anyone[self.Level]) {
            match.DealDamage(Pick(match, own.Concat(enemies)), damage[self.Level]);
            return;
        }
        // Everybody is chosen before the first one is hit.
        var hitEnemies = everyone[self.Level] ? enemies.ToList() : Pick(match, enemies);
        var others = own.Where(c => c != self);
        var hitOwn = everyone[self.Level] ? others.ToList() : Pick(match, others);
        match.DealDamage(hitEnemies, damage[self.Level]);
        match.DealDamage(hitOwn, ownDamage[self.Level]);
    }

    static List<ChampionInPlay> Pick(MatchState match, IEnumerable<ChampionInPlay> from) {
        var all = from.ToList();
        return all.Count == 0 ? all : new List<ChampionInPlay> { all[match.Random.Next(all.Count)] };
    }
}
