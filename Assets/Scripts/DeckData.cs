using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// A deck list. Each entry is one copy of a card, so listing every card once gives a one-of-each deck.
[CreateAssetMenu(menuName = "Cards/Deck")]
public class DeckData : ScriptableObject {
    public const int MaxCards = 30, MaxCopies = 1, MaxEquipmentCopies = 2;

    [Header("In the menu")]
    public string displayName;
    [TextArea] public string description;
    [Tooltip("The final form of this champion is the picture of the deck.")]
    public ChampionData cover;
    [Tooltip("Height in that picture to show, from 0 to 1.")]
    [Range(0, 1)] public float coverFocus = .7f;

    [Header("Cards")]
    public List<CardData> cards = new List<CardData>();

    public string Title => string.IsNullOrEmpty(displayName) ? name : displayName;

    // Universal equipment can be in a deck twice. Everything else, signature items included, only once.
    public static int CopiesAllowed(CardData card) =>
        card is EquipmentData item && !item.signature ? MaxEquipmentCopies : MaxCopies;

    // Everything that breaks the deck rules. Empty when the deck is allowed.
    public List<string> Problems() {
        var problems = new List<string>();
        if (cards.Count > MaxCards) problems.Add(cards.Count + " cards, but the limit is " + MaxCards + ".");
        if (cards.Contains(null)) problems.Add("There is an empty entry.");
        foreach (var group in cards.Where(c => c).GroupBy(c => c))
            if (group.Count() > CopiesAllowed(group.Key))
                problems.Add(group.Count() + " copies of " + group.Key.CardName + ", but the limit is " + CopiesAllowed(group.Key) + ".");
        return problems;
    }

    [ContextMenu("Check Deck Rules")]
    void CheckRules() {
        var problems = Problems();
        if (problems.Count == 0) Debug.Log(name + " follows the deck rules (" + cards.Count + " cards).", this);
        else Debug.LogWarning(name + ":\n" + string.Join("\n", problems), this);
    }
}
