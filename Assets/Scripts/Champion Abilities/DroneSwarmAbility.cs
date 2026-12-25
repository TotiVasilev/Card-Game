using System.Linq;
using UnityEngine;

// Hits the weakest enemy at the start of its owner's turn.
[CreateAssetMenu(fileName = "New Drone Swarm", menuName = "Cards/Ability/Drone Swarm")]
public class DroneSwarmAbility : ChampionAbility {
    public int[] damage = { 1, 2, 4 };

    public override void OnTurnStart(MatchState match, ChampionInPlay self, AbilityUse use) {
        var weakest = match.EnemyOf(self.Card.Owner).Field.OrderBy(c => c.Health).ThenBy(c => c.Card.Slot).FirstOrDefault();
        if (weakest != null) match.DealDamage(weakest, damage[self.Level]);
    }
}
