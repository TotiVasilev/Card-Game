using UnityEngine;

// Champions it hits are weaker in their next turn, or can't attack in it at all.
[CreateAssetMenu(fileName = "New Deep Cold", menuName = "Cards/Ability/Deep Cold")]
public class DeepColdAbility : ChampionAbility {
    [Tooltip("Attack they are missing. 0 when they are frozen instead.")]
    public int[] chill = { 2, 0, 0 };
    [Tooltip("Also freezes champions that attack it.")]
    public bool[] freezesAttackers = { false, false, true };

    public override void OnAttacked(MatchState match, ChampionInPlay self, AttackResult attack, AbilityUse use) {
        if (attack.DamageDealt <= 0 || !MatchState.IsInPlay(attack.Target)) return;
        if (chill[self.Level] <= 0) { Freeze(match, attack.Target); return; }
        match.Chill(attack.Target, chill[self.Level], displayName);
        match.Report(attack.Target, EffectKind.Chill, chill[self.Level]);
    }

    public override void OnAttackedBy(MatchState match, ChampionInPlay self, AttackResult attack, AbilityUse use) {
        if (attack.Target == self && freezesAttackers[self.Level]) Freeze(match, attack.Attacker);
    }

    void Freeze(MatchState match, ChampionInPlay champion) {
        match.Freeze(champion, displayName);
        match.Report(champion, EffectKind.Freeze, 1);
    }
}
