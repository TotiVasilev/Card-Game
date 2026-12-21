using UnityEngine;

// Common base for every card that can be put in a deck.
public abstract class CardData : ScriptableObject {
    public abstract string CardName { get; }
}
