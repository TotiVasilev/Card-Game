using System.Linq;
using UnityEngine;

// Draws cards, or random signature items from anywhere in the deck.
[CreateAssetMenu(fileName = "New Draw", menuName = "Cards/Support/Draw")]
public class DrawSupport : SupportData {
    [Header("Effect")]
    public int cards = 1;
    public bool signatureItemsOnly;

    public override SupportTarget Target => SupportTarget.None;

    bool Wanted(Card card) => !signatureItemsOnly || card.Data is EquipmentData item && item.signature;

    public override bool CanUse(MatchState match, PlayerState user) => user.Deck.Any(Wanted);

    public override void Apply(MatchState match, PlayerState user, ChampionInPlay target, Card choice) {
        for (int i = 0; i < cards && user.Deck.Any(Wanted); i++) match.DrawRandom(user, Wanted);
    }

    public override string Requirement => signatureItemsOnly ? "There are no signature items left in your deck." : "Your deck is empty.";
}
