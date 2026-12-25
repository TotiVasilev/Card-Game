using UnityEngine;

// Stronger with every card in its owner's hand.
[CreateAssetMenu(fileName = "New Hoard", menuName = "Cards/Ability/Hoard")]
public class HoardAbility : ChampionAbility {
    [Tooltip("The most attack it can get.")]
    public int[] most = { 3, 5, 8 };

    public override bool CountsHand => true;

    public override int OwnAttack(ChampionInPlay self) => Mathf.Min(self.Card.Owner.Hand.Count, most[self.Level]);

    public override Buff Status(ChampionInPlay self) => OwnAttack(self) == 0 ? default
        : new Buff(displayName, new Sign("+" + OwnAttack(self), Icon.Attack), "+" + OwnAttack(self) + " attack from the cards in hand");
}
