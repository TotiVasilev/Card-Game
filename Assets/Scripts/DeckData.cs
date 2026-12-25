using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// A deck list. Each entry is one copy of a card, so listing every card once gives a one-of-each deck.
[CreateAssetMenu(menuName = "Cards/Deck")]
public class DeckData : ScriptableObject {
    // For decks the player builds. The ready-made ones may be larger.
    public const int MinCards = 20, MaxCards = 40, LongestTitle = 22;

    [Header("In the menu")]
    public string displayName;
    [Tooltip("One word for the deck, for small buttons.")]
    public string shortName;
    [TextArea] public string description;
    [Tooltip("The final form of this champion is the picture of the deck.")]
    public ChampionData cover;
    [Tooltip("Height in that picture to show, from 0 to 1.")]
    [Range(0, 1)] public float coverFocus = .7f;

    [Header("Cards")]
    public List<CardData> cards = new List<CardData>();

    public string Title => string.IsNullOrEmpty(displayName) ? name : displayName;
    public string ShortTitle => string.IsNullOrEmpty(shortName) ? Title : shortName;

    // True for decks that a player has built.
    public bool IsOwn { get; set; }

    // Everything that breaks the deck rules. Empty when the deck is allowed.
    public List<string> Problems() {
        var problems = new List<string>();
        if (cards.Count < MinCards) problems.Add(Cards(MinCards - cards.Count) + " missing. A deck has at least " + MinCards + ".");
        if (cards.Count > MaxCards) problems.Add(Cards(cards.Count - MaxCards) + " too many. The limit is " + MaxCards + ".");
        if (!cards.Exists(c => c is ChampionData { isTroop: false })) problems.Add("A deck needs a champion.");
        if (cards.Contains(null)) problems.Add("There is an empty entry.");
        foreach (var group in cards.Where(c => c).GroupBy(c => c))
            if (group.Count() > 1) problems.Add(group.Key.CardName + " is in the deck " + group.Count() + " times, but only once is allowed.");
        return problems;
    }

    static string Cards(int count) => count == 1 ? "1 card" : count + " cards";

    [ContextMenu("Check Deck Rules")]
    void CheckRules() {
        var problems = Problems();
        if (problems.Count == 0) Debug.Log(name + " follows the deck rules (" + cards.Count + " cards).", this);
        else Debug.LogWarning(name + ":\n" + string.Join("\n", problems), this);
    }
}
