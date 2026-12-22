using UnityEngine;

// Raises a champion's attack, defense or both for as long as it stays on the board.
[CreateAssetMenu(fileName = "New Stat Boost", menuName = "Cards/Support/Stat Boost")]
public class StatBoostSupport : SupportData {
    [Header("Effect")]
    public int attackBonus;
    public int defenseBonus;

    public override void Apply(MatchState match, ChampionInPlay target) => target.AddBonus(attackBonus, defenseBonus);

    public override string Preview =>
        attackBonus == 0 ? "+" + defenseBonus + " defense"
        : defenseBonus == 0 ? "+" + attackBonus + " attack"
        : "+" + attackBonus + " / +" + defenseBonus;
}
