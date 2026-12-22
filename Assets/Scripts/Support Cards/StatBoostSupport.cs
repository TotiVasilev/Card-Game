using UnityEngine;

// Raises a champion's attack, defense or both, for as long as it stays on the board or only for this turn.
[CreateAssetMenu(fileName = "New Stat Boost", menuName = "Cards/Support/Stat Boost")]
public class StatBoostSupport : SupportData {
    [Header("Effect")]
    public int attackBonus;
    public int defenseBonus;
    [Tooltip("The attack bonus ends with the turn. Leave the defense bonus at 0 for these cards.")]
    public bool onlyThisTurn;

    public override bool Stays => !onlyThisTurn;

    public override void Apply(MatchState match, PlayerState user, ChampionInPlay target, Card choice) {
        if (onlyThisTurn) target.TurnAttack += attackBonus;
        else target.AddBonus(attackBonus, defenseBonus);
    }

    public override string Preview =>
        attackBonus == 0 ? "+" + defenseBonus + " defense"
        : defenseBonus == 0 ? "+" + attackBonus + " attack"
        : "+" + attackBonus + " / +" + defenseBonus;

    // A bonus for one turn is wasted on a champion that can't attack.
    public override float Value(MatchState match, PlayerState user, ChampionInPlay target, Card choice) =>
        onlyThisTurn && !target.Ready ? 0 : base.Value(match, user, target, choice);
}
