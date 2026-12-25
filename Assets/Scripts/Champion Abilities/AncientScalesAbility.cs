using UnityEngine;

// No single hit can do much to it.
[CreateAssetMenu(fileName = "New Ancient Scales", menuName = "Cards/Ability/Ancient Scales")]
public class AncientScalesAbility : ChampionAbility {
    [Tooltip("The most damage of one hit.")]
    public int[] most = { 5, 8, 12 };

    public override int MostDamage(ChampionInPlay self) => most[self.Level];
}
