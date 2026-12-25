using UnityEngine;

// Nobody it has almost defeated gets away.
[CreateAssetMenu(fileName = "New No Mercy", menuName = "Cards/Ability/No Mercy")]
public class NoMercyAbility : ChampionAbility {
    [Tooltip("Enemies that survive its attack with this much health or less are defeated.")]
    public int[] health = { 2, 4, 7 };

    public override int Finishes(ChampionInPlay self) => health[self.Level];

    public override void OnAttacked(MatchState match, ChampionInPlay self, AttackResult attack, AbilityUse use) {
        var target = attack.Target;
        if (attack.DamageDealt > 0 && MatchState.IsInPlay(self) && MatchState.IsInPlay(target) && target.Health <= health[self.Level]) match.Finish(target);
    }
}
