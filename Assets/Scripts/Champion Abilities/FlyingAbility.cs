using UnityEngine;

// Hard to hit back, and no champion can stand in its way in the end.
[CreateAssetMenu(fileName = "New Flying", menuName = "Cards/Ability/Flying")]
public class FlyingAbility : ChampionAbility {
    [Tooltip("How much less damage it takes when it is hit back after its own attack. 99 means none at all.")]
    public int[] lessHitBack = { 2, 99, 99 };
    [Tooltip("Can attack the player while they still have champions.")]
    public bool[] pastChampions = { false, false, true };

    public override int HitBack(ChampionInPlay self, int damage) => Mathf.Max(0, damage - lessHitBack[self.Level]);
    public override bool AttacksPastChampions(ChampionInPlay self) => pastChampions[self.Level];
}
