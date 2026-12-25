using System;
using System.Collections.Generic;
using System.Linq;

// What the player's next summons depend on.
[Serializable]
public class Luck {
    // Summons since the last ultra rare card, since the last one that was at least super rare, and toward the wish.
    public int sinceUltra, sinceSuper, sinceWish;
    // The champion the player hopes for. It comes together with its signature item.
    public string wish = "";
}

// One card that came out of a summon.
public class Summoned {
    public CardData Card;
    public Rarity Rarity;
    // False when the player had it already. Then it turned into this many echoes.
    public bool IsNew;
    public int Echoes;
}

// The rules of summoning. All chances are shown to the player on the summon page.
public static class Summoning {
    public const int Price = 100, Many = 10;
    public const float UltraChance = .05f, SuperChance = .15f, RareChance = .35f;
    // The chance of an ultra rare card grows after this many summons without one, until it is certain.
    public const int GrowsAfter = 20, Certain = 30;
    // At least one of this many summons in a row is super rare or better.
    public const int SuperWithin = 10;
    // How often an ultra rare card is part of the wish, and after how many summons the player has all of the wish.
    public const float WishChance = .5f;
    public const int WishWithin = 50;

    // The chance that the next summon is ultra rare.
    public static float UltraChanceNow(Luck luck) {
        int next = luck.sinceUltra + 1;
        return next >= Certain ? 1 : UltraChance + Math.Max(0, next - GrowsAfter) * (1 - UltraChance) / (Certain - GrowsAfter);
    }

    // One summon. Wanted is what is still missing of the wish: a champion, its signature item, or both.
    public static CardData Draw(Luck luck, IReadOnlyList<CardData> wanted, Random random) {
        if (wanted.Count > 0) luck.sinceWish++;
        // The last summons before the limit bring whatever is missing by then.
        if (wanted.Count > Math.Max(0, WishWithin - luck.sinceWish)) {
            luck.sinceUltra = luck.sinceSuper = 0;
            return wanted[wanted.Count - 1];
        }
        return Pick(Roll(luck, random), wanted, random);
    }

    public static Rarity Roll(Luck luck, Random random) {
        double roll = random.NextDouble();
        float ultra = UltraChanceNow(luck);
        luck.sinceUltra++;
        luck.sinceSuper++;
        var rarity = roll < ultra ? Rarity.UltraRare
            : roll < ultra + SuperChance || luck.sinceSuper >= SuperWithin ? Rarity.SuperRare
            : roll < ultra + SuperChance + RareChance ? Rarity.Rare : Rarity.Common;
        if (rarity == Rarity.UltraRare) luck.sinceUltra = 0;
        if (rarity >= Rarity.SuperRare) luck.sinceSuper = 0;
        return rarity;
    }

    static CardData Pick(Rarity rarity, IReadOnlyList<CardData> wanted, Random random) {
        if (rarity == Rarity.UltraRare && wanted.Count > 0 && random.NextDouble() < WishChance) return wanted[random.Next(wanted.Count)];
        var cards = CardCatalog.All.Where(c => Rarities.Of(c) == rarity && !wanted.Contains(c)).ToList();
        return cards[random.Next(cards.Count)];
    }
}
