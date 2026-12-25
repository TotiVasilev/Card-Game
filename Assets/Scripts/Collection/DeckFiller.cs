using System.Collections.Generic;
using System.Linq;

// Completes a deck with cards that go well with what is in it already.
public static class DeckFiller {
    // More cards are allowed, but then the best ones are drawn less often.
    public const int Enough = 30;

    public static void Fill(DeckData deck, IEnumerable<CardData> from) {
        var free = CardCatalog.Sorted(from.Where(c => !deck.cards.Contains(c))).ToList();
        bool Add(CardData card) {
            if (!card || deck.cards.Count >= Enough || !free.Remove(card)) return false;
            deck.cards.Add(card);
            return true;
        }
        int Count(int kind) => deck.cards.Count(c => CardCatalog.KindOf(c) == kind);

        // The factions of the deck so far. Without any, the one with the most champions decides.
        var factions = deck.cards.OfType<ChampionData>().GroupBy(c => c.faction).OrderByDescending(g => g.Count()).Select(g => g.Key).ToList();
        if (factions.Count == 0) factions = free.OfType<ChampionData>().Where(c => !c.isTroop).GroupBy(c => c.faction).OrderByDescending(g => g.Count()).Select(g => g.Key).Take(1).ToList();
        int Strange(CardData card) {
            int place = factions.IndexOf(CardCatalog.FactionOf(card));
            return place < 0 ? factions.Count : place;
        }

        // Whoever is in the deck gets what belongs to them.
        void Complete() {
            foreach (var champion in deck.cards.OfType<ChampionData>().ToList()) Add(DeckList.Get.SignatureOf(champion));
            foreach (var item in deck.cards.OfType<EquipmentData>().ToList()) Add(DeckList.Get.OwnerOf(item));
        }
        // The best of a kind until the deck has enough of them.
        void AddKind(int kind, int enough) {
            foreach (var card in free.Where(c => CardCatalog.KindOf(c) == kind).OrderBy(Strange).ThenByDescending(Worth).ToList())
                if (Count(kind) < enough) Add(card);
        }

        Complete();
        AddKind(0, 5);
        Complete();
        AddKind(2, 4);
        AddKind(3, 7);
        AddKind(4, 7);
        foreach (var field in free.OfType<FieldData>().Where(f => Strange(f) < factions.Count).OrderBy(Strange).ToList()) if (Count(5) < 2) Add(field);
        // Whatever there is, when that wasn't enough.
        foreach (int kind in new[] { 0, 2, 3, 4, 5 }) AddKind(kind, Enough);
    }

    static float Worth(CardData card) => card switch {
        ChampionData champion => champion.finalForm.attack + champion.finalForm.defense + (champion.ability ? 3 : 0) + (Collection.Mine.Has(DeckList.Get.SignatureOf(champion)) ? 100 : 0)
            + champion.baseForm.attack + champion.baseForm.defense,
        EquipmentData item => item.attackBonus + item.defenseBonus,
        _ => 0
    };
}
