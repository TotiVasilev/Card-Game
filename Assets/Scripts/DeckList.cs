using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Every deck in the game. There is one asset, "Decks" in the Resources folder: a deck in this list shows up in the menu.
[CreateAssetMenu(fileName = "Decks", menuName = "Cards/Deck List")]
public class DeckList : ScriptableObject {
    public List<DeckData> decks = new List<DeckData>();

    const string ChosenKey = "Chosen deck";
    static DeckList loaded;

    public static DeckList Get => loaded ? loaded : loaded = Resources.Load<DeckList>("Decks");

    // The deck the player plays with. It is remembered for the next time the game is started.
    public DeckData Chosen {
        get => decks.Find(d => d.name == PlayerPrefs.GetString(ChosenKey)) ?? decks[0];
        set => PlayerPrefs.SetString(ChosenKey, value.name);
    }

    // The computer plays another deck than the player, if there is one.
    public DeckData OpponentOf(DeckData mine) {
        var others = decks.Where(d => d != mine).ToList();
        return others.Count == 0 ? mine : others[Random.Range(0, others.Count)];
    }
}
