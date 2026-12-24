using UnityEngine;

// Every hit does less damage to it.
[CreateAssetMenu(fileName = "New Hide", menuName = "Cards/Ability/Hide")]
public class HideAbility : ChampionAbility {
    public int[] armor = { 1, 2, 4 };

    public override int Armor(ChampionInPlay self) => armor[self.Level];
}
