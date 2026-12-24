using System.Linq;
using UnityEngine;

// Is stronger for every other champion of its faction beside it.
[CreateAssetMenu(fileName = "New Pack", menuName = "Cards/Ability/Pack")]
public class PackAbility : ChampionAbility {
    [Tooltip("For each of the others.")]
    public int[] attack = { 1, 2, 3 };

    public override int OwnAttack(ChampionInPlay self) => attack[self.Level] * Others(self);

    static int Others(ChampionInPlay self) => self.Card.Owner.Field.Count(c => c != self && c.Data.faction == self.Data.faction);

    public override Buff Status(ChampionInPlay self) => Others(self) == 0 ? default
        : new Buff(displayName, new Sign("+" + OwnAttack(self), Icon.Attack), "+" + OwnAttack(self) + " attack from the pack");
}
