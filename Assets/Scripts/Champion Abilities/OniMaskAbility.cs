using UnityEngine;

// Its Perfect Strike is stronger than those of the others, but it hurts the champion itself. Later its anger grows when
// enemies hurt it.
[CreateAssetMenu(menuName = "Cards/Abilities/Oni Mask")]
public class OniMaskAbility : ChampionAbility {
    [Tooltip("How many times its damage a Perfect Strike deals.")]
    public int factor = 3;
    [Tooltip("Damage a Perfect Strike does to the champion itself, for the base, signature and final form.")]
    public int[] recoil = { 3, 3, 3 };
    [Tooltip("How often in each enemy turn it gets Edge when it is hurt, in each form.")]
    public int[] rages = { 0, 1, 2 };

    public override int StrikeFactor(ChampionInPlay self) => factor;
    public override int Recoil(ChampionInPlay self) => self.CanStrike ? recoil[self.Level] : 0;

    public override void OnHurt(MatchState match, ChampionInPlay self, AbilityUse use) {
        if (match.Active == self.Card.Owner || self.CanStrike || self.UsesThisTurn >= rages[self.Level]) return;
        self.UsesThisTurn++;
        match.Sharpen(self, 1);
    }
}
