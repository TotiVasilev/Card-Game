using System;
using System.Collections.Generic;

// The rules of the game. Nothing in this file knows about Unity objects on screen.

// One physical copy of a card. Both players can own a copy of the same CardData.
public class Card {
    public readonly CardData Data;
    public readonly PlayerState Owner;
    public Card(CardData data, PlayerState owner) { Data = data; Owner = owner; }
}

public class ChampionInPlay {
    public readonly Card Card;
    public readonly ChampionData Data;
    public EquipmentData Signature { get; private set; }
    public EquipmentData Universal { get; private set; }

    public ChampionInPlay(Card card) { Card = card; Data = (ChampionData)card.Data; }

    // Signature item evolves the champion; signature plus universal reaches the final form.
    public ChampionData.Form Form =>
        !Signature ? Data.baseForm : !Universal ? Data.signatureForm : Data.finalForm;

    public int Attack => Form.attack + (Signature ? Signature.attackBonus : 0) + (Universal ? Universal.attackBonus : 0);
    public int Defense => Form.defense + (Signature ? Signature.defenseBonus : 0) + (Universal ? Universal.defenseBonus : 0);

    public bool CanEquip(EquipmentData item) =>
        item.signature ? !Signature && item.requiredChampionId == Data.championId : !Universal;

    internal void Equip(EquipmentData item) {
        if (item.signature) Signature = item; else Universal = item;
    }
}

public class PlayerState {
    public readonly List<Card> Deck = new List<Card>();
    public readonly List<Card> Hand = new List<Card>();
    public readonly List<Card> Discard = new List<Card>();
    public readonly List<ChampionInPlay> Field = new List<ChampionInPlay>();

    internal Card Draw() {
        if (Deck.Count == 0) return null;
        var card = Deck[Deck.Count - 1];
        Deck.RemoveAt(Deck.Count - 1);
        Hand.Add(card);
        return card;
    }
}

public class MatchState {
    public const int StartingHand = 4, ActionsPerTurn = 3, FieldSize = 4;

    public readonly PlayerState Human = new PlayerState(), Opponent = new PlayerState();
    public PlayerState Active { get; private set; }
    public int Round { get; private set; }
    public int Actions { get; private set; }

    public MatchState(IReadOnlyList<CardData> humanDeck, IReadOnlyList<CardData> opponentDeck, Random random) {
        Setup(Human, humanDeck, random);
        Setup(Opponent, opponentDeck, random);
    }

    static void Setup(PlayerState player, IReadOnlyList<CardData> list, Random random) {
        foreach (var data in list) player.Deck.Add(new Card(data, player));
        for (int i = player.Deck.Count - 1; i > 0; i--) {
            int j = random.Next(i + 1);
            (player.Deck[i], player.Deck[j]) = (player.Deck[j], player.Deck[i]);
        }
        for (int i = 0; i < StartingHand; i++) player.Draw();
    }

    // Starts the next player's turn (the human goes first) and returns the card drawn, or null if the deck is empty.
    public Card BeginNextTurn() {
        Active = Active == Human ? Opponent : Human;
        if (Active == Human) Round++;
        Actions = ActionsPerTurn;
        return Active.Draw();
    }

    bool CanAct(Card card) => Actions > 0 && card.Owner == Active && Active.Hand.Contains(card);

    public bool CanDeploy(Card card) => CanAct(card) && card.Data is ChampionData && Active.Field.Count < FieldSize;

    public bool CanEquip(Card card, ChampionInPlay target) =>
        CanAct(card) && card.Data is EquipmentData item && Active.Field.Contains(target) && target.CanEquip(item);

    public bool CanDiscard(Card card) => CanAct(card);

    public ChampionInPlay Deploy(Card card) {
        if (!CanDeploy(card)) return null;
        Spend(card);
        var champion = new ChampionInPlay(card);
        Active.Field.Add(champion);
        return champion;
    }

    public bool Equip(Card card, ChampionInPlay target) {
        if (!CanEquip(card, target)) return false;
        Spend(card);
        target.Equip((EquipmentData)card.Data);
        return true;
    }

    public bool Discard(Card card) {
        if (!CanDiscard(card)) return false;
        Spend(card);
        Active.Discard.Add(card);
        return true;
    }

    void Spend(Card card) { Active.Hand.Remove(card); Actions--; }
}
