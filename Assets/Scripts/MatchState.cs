using System;
using System.Collections.Generic;

// The rules of the game. Nothing in this file knows about Unity objects on screen.

// Cards are played in the main phase. Entering the battle phase ends it, and champions can attack until the turn ends.
public enum Phase { Main, Battle }

// One physical copy of a card. Both players can own a copy of the same CardData.
public class Card {
    public readonly CardData Data;
    public readonly PlayerState Owner;
    public Card(CardData data, PlayerState owner) { Data = data; Owner = owner; }
}

public class ChampionInPlay {
    public readonly Card Card;
    public readonly ChampionData Data;
    public readonly List<Card> Equipment = new List<Card>();
    public EquipmentData Signature { get; private set; }
    public EquipmentData Universal { get; private set; }

    // Damage stays until the champion is defeated. Evolving adds defense but does not heal.
    public int Damage { get; internal set; }

    // True when the champion can still attack this turn. New champions become ready on their owner's next turn.
    public bool Ready { get; internal set; }

    public ChampionInPlay(Card card) { Card = card; Data = (ChampionData)card.Data; }

    // Signature item evolves the champion; signature plus universal reaches the final form.
    public ChampionData.Form Form =>
        !Signature ? Data.baseForm : !Universal ? Data.signatureForm : Data.finalForm;
    public bool IsFinalForm => Signature && Universal;

    public int Attack => Form.attack + (Signature ? Signature.attackBonus : 0) + (Universal ? Universal.attackBonus : 0);
    public int Defense => Form.defense + (Signature ? Signature.defenseBonus : 0) + (Universal ? Universal.defenseBonus : 0);
    public int Health => Defense - Damage;

    public bool CanEquip(EquipmentData item) =>
        item.signature ? !Signature && item.requiredChampionId == Data.championId : !Universal;

    internal void Equip(Card card) {
        var item = (EquipmentData)card.Data;
        Equipment.Add(card);
        if (item.signature) Signature = item; else Universal = item;
    }
}

public class PlayerState {
    public readonly List<Card> Deck = new List<Card>();
    public readonly List<Card> Hand = new List<Card>();
    public readonly List<Card> Discard = new List<Card>();
    public readonly List<ChampionInPlay> Field = new List<ChampionInPlay>();
    public int Life { get; internal set; } = MatchState.StartingLife;

    // How many times this player has had to draw from an empty deck.
    internal int EmptyDraws;

    internal Card Draw() {
        if (Deck.Count == 0) return null;
        var card = Deck[Deck.Count - 1];
        Deck.RemoveAt(Deck.Count - 1);
        Hand.Add(card);
        return card;
    }
}

// What happened in one attack. Target is null when the attack hit the player directly.
public class AttackResult {
    public ChampionInPlay Attacker, Target;
    public int DamageDealt, DamageTaken;
    public bool TargetDefeated, AttackerDefeated;
}

public class MatchState {
    public const int StartingHand = 4, ActionsPerTurn = 3, FieldSize = 4, StartingLife = 30;

    // Going first is an advantage, so the other player starts with a bigger hand.
    public const int SecondPlayerExtraCards = 1;

    public readonly PlayerState Human = new PlayerState(), Opponent = new PlayerState();
    // Decided by a coin flip when the match is created.
    public PlayerState First { get; }
    public PlayerState Active { get; private set; }
    public PlayerState Inactive => Active == Human ? Opponent : Human;
    public Phase Phase { get; private set; }
    public int Round { get; private set; }
    public int Actions { get; private set; }

    // Life lost at the start of this turn because the deck was empty.
    public int EmptyDeckDamage { get; private set; }

    public PlayerState Winner => Human.Life <= 0 ? Opponent : Opponent.Life <= 0 ? Human : null;

    public MatchState(IReadOnlyList<CardData> humanDeck, IReadOnlyList<CardData> opponentDeck, Random random) {
        Setup(Human, humanDeck, random);
        Setup(Opponent, opponentDeck, random);
        First = random.Next(2) == 0 ? Human : Opponent;
        var second = First == Human ? Opponent : Human;
        for (int i = 0; i < SecondPlayerExtraCards; i++) second.Draw();
    }

    static void Setup(PlayerState player, IReadOnlyList<CardData> list, Random random) {
        foreach (var data in list) player.Deck.Add(new Card(data, player));
        for (int i = player.Deck.Count - 1; i > 0; i--) {
            int j = random.Next(i + 1);
            (player.Deck[i], player.Deck[j]) = (player.Deck[j], player.Deck[i]);
        }
        for (int i = 0; i < StartingHand; i++) player.Draw();
    }

    // Starts the next player's turn and returns the card drawn, or null if the deck is empty.
    // Each draw from an empty deck costs one more life than the last, so a match always ends.
    public Card BeginNextTurn() {
        Active = Active == null ? First : Inactive;
        if (Active == First) Round++;
        Phase = Phase.Main;
        Actions = ActionsPerTurn;
        foreach (var champion in Active.Field) champion.Ready = true;

        var card = Active.Draw();
        EmptyDeckDamage = card == null ? ++Active.EmptyDraws : 0;
        LoseLife(Active, EmptyDeckDamage);
        return card;
    }

    // ---------- Main phase ----------

    bool CanAct(Card card) =>
        Winner == null && Phase == Phase.Main && Actions > 0 && card.Owner == Active && Active.Hand.Contains(card);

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
        target.Equip(card);
        return true;
    }

    public bool Discard(Card card) {
        if (!CanDiscard(card)) return false;
        Spend(card);
        Active.Discard.Add(card);
        return true;
    }

    void Spend(Card card) { Active.Hand.Remove(card); Actions--; }

    // ---------- Battle phase ----------

    public bool CanBeginBattle => Winner == null && Phase == Phase.Main && Active.Field.Exists(c => c.Ready);

    public bool BeginBattle() {
        if (!CanBeginBattle) return false;
        Phase = Phase.Battle;
        return true;
    }

    public bool CanAttackWith(ChampionInPlay attacker) =>
        Winner == null && Phase == Phase.Battle && attacker.Ready && Active.Field.Contains(attacker);

    public bool CanAttack(ChampionInPlay attacker, ChampionInPlay target) =>
        CanAttackWith(attacker) && Inactive.Field.Contains(target);

    // Champions protect their player: a direct attack needs an empty enemy board.
    public bool CanAttackPlayer(ChampionInPlay attacker) => CanAttackWith(attacker) && Inactive.Field.Count == 0;

    // Both champions hit each other. Only defense goes down; attack never changes.
    public AttackResult Attack(ChampionInPlay attacker, ChampionInPlay target) {
        if (!CanAttack(attacker, target)) return null;
        attacker.Ready = false;
        var result = new AttackResult { Attacker = attacker, Target = target, DamageDealt = attacker.Attack, DamageTaken = target.Attack };
        target.Damage += result.DamageDealt;
        attacker.Damage += result.DamageTaken;
        result.TargetDefeated = RemoveIfDefeated(target);
        result.AttackerDefeated = RemoveIfDefeated(attacker);
        return result;
    }

    public AttackResult AttackPlayer(ChampionInPlay attacker) {
        if (!CanAttackPlayer(attacker)) return null;
        attacker.Ready = false;
        LoseLife(Inactive, attacker.Attack);
        return new AttackResult { Attacker = attacker, DamageDealt = attacker.Attack };
    }

    // A defeated champion goes to its owner's discard pile together with its equipment.
    static bool RemoveIfDefeated(ChampionInPlay champion) {
        if (champion.Health > 0) return false;
        var owner = champion.Card.Owner;
        owner.Field.Remove(champion);
        owner.Discard.AddRange(champion.Equipment);
        owner.Discard.Add(champion.Card);
        return true;
    }

    static void LoseLife(PlayerState player, int amount) => player.Life = Math.Max(0, player.Life - amount);
}
