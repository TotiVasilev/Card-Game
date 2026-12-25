using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Every card there is: all cards of the ready-made decks and the extra cards, each of them once and always in the same order.
public static class CardCatalog {
    static List<CardData> all;
    static Dictionary<string, CardData> byId;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() { all = null; byId = null; }

    public static IReadOnlyList<CardData> All {
        get {
            if (all == null) {
                all = DeckList.Get.decks.SelectMany(d => d.cards).Concat(DeckList.Get.extraCards).Where(c => c).Distinct().ToList();
                byId = new Dictionary<string, CardData>();
                foreach (var card in all) byId.TryAdd(IdOf(card), card);
            }
            return all;
        }
    }

    // What a card is called in saved games. Renaming the file of a card takes it away from everybody who has it.
    public static string IdOf(CardData card) => card.name;

    // Null for cards that don't exist any more.
    public static CardData Find(string id) => All.Count > 0 && id != null && byId.TryGetValue(id, out var card) ? card : null;

    // The faction it was made for. Cards that fit everywhere have none.
    public static string FactionOf(CardData card) => card switch {
        ChampionData champion => champion.faction,
        EquipmentData item => item.signature && DeckList.Get.OwnerOf(item) is { } owner ? owner.faction : "",
        FieldData => HomeOf(card),
        _ => ""
    };

    // Field cards belong to the deck they come with, also when they work for everybody.
    static string HomeOf(CardData card) => DeckList.Get.decks.Find(d => d.cards.Contains(card)) is { } deck ? FactionOf(deck) : "";
    public static string FactionOf(DeckData deck) => deck.cards.OfType<ChampionData>().FirstOrDefault() is { } champion ? champion.faction : "";

    static readonly string[] kinds = { "Champions", "Signature items", "Troops", "Equipment", "Support", "Fields" };
    public static IReadOnlyList<string> Kinds => kinds;

    // The place of a card's kind in that list, which is also the order in which decks are shown.
    public static int KindOf(CardData card) => card switch {
        ChampionData champion => champion.isTroop ? 2 : 0,
        EquipmentData item => item.signature ? 1 : 3,
        FieldData => 5,
        _ => 4
    };

    // Sorted by kind, and signature items in the order of their champions.
    public static IEnumerable<CardData> Sorted(IEnumerable<CardData> cards) {
        var order = new Dictionary<CardData, int>();
        for (int i = 0; i < All.Count; i++) order[all[i]] = i;
        int Place(CardData card) => order.TryGetValue(card is EquipmentData { signature: true } item && DeckList.Get.OwnerOf(item) is { } owner ? owner : card, out int place) ? place : 0;
        return cards.OrderBy(KindOf).ThenBy(Place);
    }
}
