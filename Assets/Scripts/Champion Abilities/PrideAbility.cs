using UnityEngine;

// The more enemies there are, the stronger it is.
[CreateAssetMenu(fileName = "New Pride", menuName = "Cards/Ability/Pride")]
public class PrideAbility : ChampionAbility {
    [Tooltip("Attack for each enemy in play.")]
    public int[] attack = { 1, 2, 3 };

    public override bool CountsHand => true;
    public override int OwnAttack(ChampionInPlay self) => self.Card.Owner.Enemy == null ? 0 : attack[self.Level] * self.Card.Owner.Enemy.Field.Count;

    public override Buff Status(ChampionInPlay self) => OwnAttack(self) == 0 ? default
        : new Buff(displayName, new Sign("+" + OwnAttack(self), Icon.Attack), "+" + OwnAttack(self) + " attack from the enemies in play");
}
