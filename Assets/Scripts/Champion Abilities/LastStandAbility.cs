using UnityEngine;

// Stronger while its side is outnumbered.
[CreateAssetMenu(fileName = "New Last Stand", menuName = "Cards/Ability/Last Stand")]
public class LastStandAbility : ChampionAbility {
    [Tooltip("Attack while the enemy has more champions in play.")]
    public int[] attack = { 2, 4, 8 };

    public override bool CountsHand => true;
    public override int OwnAttack(ChampionInPlay self) {
        var owner = self.Card.Owner;
        return owner.Enemy != null && owner.Enemy.Field.Count > owner.Field.Count ? attack[self.Level] : 0;
    }

    public override Buff Status(ChampionInPlay self) => OwnAttack(self) == 0 ? default
        : new Buff(displayName, new Sign("+" + OwnAttack(self), Icon.Attack), "+" + OwnAttack(self) + " attack while outnumbered");
}
