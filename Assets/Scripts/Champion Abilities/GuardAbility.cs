using UnityEngine;

// Takes the hit when another champion is attacked, and strikes back.
[CreateAssetMenu(fileName = "New Guard", menuName = "Cards/Ability/Guard")]
public class GuardAbility : ChampionAbility {
    [Tooltip("How often in each enemy turn.")]
    public int[] timesPerTurn = { 1, 1, 99 };
    [Tooltip("How much less damage it takes when it does this.")]
    public int[] armor = { 0, 3, 3 };

    public override bool CanGuard(ChampionInPlay self) => self.GuardsThisTurn < timesPerTurn[self.Level];
    public override int GuardArmor(ChampionInPlay self) => armor[self.Level];
}
