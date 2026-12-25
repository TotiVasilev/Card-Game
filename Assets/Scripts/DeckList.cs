using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Every deck in the game. There is one asset, "Decks" in the Resources folder: a deck in this list shows up in the menu.
[CreateAssetMenu(fileName = "Decks", menuName = "Cards/Deck List")]
public class DeckList : ScriptableObject {
    public List<DeckData> decks = new List<DeckData>();
    [Tooltip("Cards that are in none of the decks, for example new equipment or support cards. They can be summoned, exchanged and put into own decks like all others.")]
    public List<CardData> extraCards = new List<CardData>();

    const string ChosenKey = "Chosen deck";
    static DeckList loaded;

    public static DeckList Get => loaded ? loaded : loaded = Resources.Load<DeckList>("Decks");

    // The deck the player plays with. It is remembered for the next time the game is started. If it can't be used any
    // more, for example because cards were taken out of it, another one takes its place.
    public DeckData Chosen {
        get {
            var usable = Collection.Mine.UsableDecks;
            return usable.Find(d => d.name == PlayerPrefs.GetString(ChosenKey)) ?? (usable.Count > 0 ? usable[0] : decks[0]);
        }
        set => PlayerPrefs.SetString(ChosenKey, value.name);
    }

    // The champion a signature item belongs to, and the signature item of a champion. Null if there is none.
    public ChampionData OwnerOf(EquipmentData item) => item.signature ? Card<ChampionData>(c => c.championId == item.requiredChampionId) : null;
    public EquipmentData SignatureOf(ChampionData champion) => champion.isTroop ? null : Card<EquipmentData>(c => c.signature && c.requiredChampionId == champion.championId);

    T Card<T>(System.Predicate<T> wanted) where T : CardData {
        foreach (var deck in decks)
            foreach (var card in deck.cards)
                if (card is T found && wanted(found)) return found;
        return null;
    }

    // The computer plays another deck than the player, if there is one.
    public DeckData OpponentOf(DeckData mine) {
        var others = decks.Where(d => d != mine).ToList();
        return others.Count == 0 ? mine : others[Random.Range(0, others.Count)];
    }
}
