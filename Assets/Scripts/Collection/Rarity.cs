using UnityEngine;

// How special a card is. It follows from what the card is, so new cards don't need anything set.
public enum Rarity { Common, Rare, SuperRare, UltraRare }

public static class Rarities {
    static readonly string[] names = { "Common", "Rare", "Super Rare", "Ultra Rare" };
    static readonly Color[] colors = { new Color(.74f, .8f, .88f), new Color(.3f, .64f, 1), new Color(.74f, .38f, 1), new Color(1, .74f, .28f) };
    // What a card becomes when the player has it already, and what a card costs in the exchange.
    static readonly int[] echoes = { 5, 20, 60, 200 }, prices = { 40, 120, 300, 800 }, crystals = { 50, 150, 400, 1000 };

    // Items and support cards are common, troops rare, field cards super rare, and champions and their signature items ultra rare.
    public static Rarity Of(CardData card) => card switch {
        ChampionData champion => champion.isTroop ? Rarity.Rare : Rarity.UltraRare,
        EquipmentData item => item.signature ? Rarity.UltraRare : Rarity.Common,
        FieldData => Rarity.SuperRare,
        _ => Rarity.Common
    };

    public static string Name(this Rarity rarity) => names[(int)rarity];
    public static Color Color(this Rarity rarity) => colors[(int)rarity];
    public static int Echoes(this Rarity rarity) => echoes[(int)rarity];
    public static int Price(this Rarity rarity) => prices[(int)rarity];
    // What it adds to the price of a ready-made deck.
    public static int Crystals(this Rarity rarity) => crystals[(int)rarity];
}
