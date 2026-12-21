using System.Collections.Generic;
using UnityEngine;

// A deck list. Each entry is one copy of a card, so listing every card once gives a one-of-each deck.
[CreateAssetMenu(menuName = "Cards/Deck")]
public class DeckData : ScriptableObject {
    public List<CardData> cards = new List<CardData>();
}
