using UnityEngine;

// Whoever it fights keeps losing health.
[CreateAssetMenu(fileName = "New Poison", menuName = "Cards/Ability/Poison")]
public class PoisonAbility : ChampionAbility {
    [Tooltip("Health lost at the start of every turn.")]
    public int[] poison = { 1, 2, 4 };

    public override int Poison(ChampionInPlay self) => poison[self.Level];
}
