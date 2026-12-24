using UnityEngine;

// Its attacks also burn champions next to the one that is hit.
[CreateAssetMenu(fileName = "New Wildfire", menuName = "Cards/Ability/Wildfire")]
public class WildfireAbility : ChampionAbility {
    public int[] damage = { 2, 3, 6 };
    [Tooltip("Burns the champions on both sides instead of only one.")]
    public bool[] bothSides = { false, false, true };

    public override int Splash(ChampionInPlay self) => damage[self.Level];
    public override bool SplashesBothSides(ChampionInPlay self) => bothSides[self.Level];

    public override void OnAttacked(MatchState match, ChampionInPlay self, AttackResult attack, AbilityUse use) =>
        match.DealDamage(MatchState.SplashTargets(self, attack.Target), damage[self.Level]);
}
