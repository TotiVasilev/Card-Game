using System;
using System.Collections.Generic;
using System.Linq;

// The rules of the game. Nothing in this file knows about Unity objects on screen.

// Cards are played in the main phase. Entering the battle phase ends it, and champions can attack until the turn ends.
public enum Phase { Main, Battle }

// One physical copy of a card. Both players can own a copy of the same CardData.
public class Card {
    public readonly CardData Data;
    public readonly PlayerState Owner;
    // Its place in the champion or support row while it is in play. It never changes until the card leaves.
    public int Slot { get; internal set; }
    public Card(CardData data, PlayerState owner) { Data = data; Owner = owner; }
}

// An effect on a champion: the card it comes from, a sign for it and a few words.
public readonly struct Buff {
    public readonly string Source, Summary;
    public readonly Sign Sign;
    public Buff(string source, Sign sign, string summary) { Source = source; Sign = sign; Summary = summary; }
}

public class ChampionInPlay {
    public readonly Card Card;
    public readonly ChampionData Data;
    public readonly List<Card> Equipment = new List<Card>();
    public EquipmentData Signature { get; private set; }
    public readonly List<EquipmentData> Universals = new List<EquipmentData>();

    // Support cards used on this champion. They are discarded together with it.
    public readonly List<Card> Supports = new List<Card>();
    // Cards that were discarded after use but still affect this champion, until the end of its owner's turn.
    internal readonly List<SupportData> Temporary = new List<SupportData>();
    int bonusAttack, bonusDefense;

    // Everything that cards other than items are doing to this champion right now.
    public IEnumerable<Buff> Buffs {
        get {
            foreach (var support in Supports.Select(c => (SupportData)c.Data).Concat(Temporary))
                if (support.StillAffects(this)) yield return new Buff(support.displayName, support.Signs(this)[0], support.Summary);
            if (FieldAttack > 0 || FieldDefense > 0)
                foreach (var buff in Bonus(Card.Owner.FieldCard.Data.displayName, FieldAttack, FieldDefense, "")) yield return buff;
            foreach (var ally in Allies)
                foreach (var buff in Bonus(ally.Ability.displayName, ally.Ability.AttackBonus(ally, this), ally.Ability.DefenseBonus(ally, this), " from " + ally.Form.displayName))
                    yield return buff;
            if (Lifted > 0) yield return new Buff(LiftedBy, new Sign("+" + Lifted, Icon.Attack), "+" + Lifted + " attack this turn");
            if (Raised > 0)
                foreach (var buff in Bonus(RaisedBy, Raised, Raised, " for good")) yield return buff;
            if (FieldDamage > 0) yield return new Buff(Card.Owner.FieldCard.Data.displayName, new Sign("+" + FieldDamage, Icon.Charge), "+" + FieldDamage + " damage with the first attack of the turn");
            foreach (var field in EveryField)
                if (field.Data.EveryAttackDamage > 0) yield return new Buff(field.Data.displayName, new Sign("+" + field.Data.EveryAttackDamage, Icon.Charge), "+" + field.Data.EveryAttackDamage + " damage with every attack");
            if (CanStrike) yield return new Buff("Critical hit", new Sign("x" + StrikeFactor, Icon.Edge), "The next attack deals " + (StrikeFactor == 3 ? "triple" : "double") + " damage, and the enemy can't hit back");
            else if (Edge > 0) yield return new Buff("Critical hit", new Sign(Edge + "/" + FullEdge, Icon.Edge), "Ready after " + (FullEdge - Edge) + " more attack");
            foreach (var enemy in Enemies) {
                int loss = enemy.Ability.EnemyAttackLoss(enemy, this);
                if (loss > 0) yield return new Buff(enemy.Ability.displayName, new Sign("-" + loss, Icon.Dread), "-" + loss + " attack while " + enemy.Form.displayName + " has more health");
            }
            if (Stolen > 0) yield return new Buff(StolenBy, new Sign("-" + Stolen, Icon.Dread), "-" + Stolen + " attack that was taken away for good");
            var own = Ability && OnBoard ? Ability.Status(this) : default;
            if (own.Sign.Icon != Icon.None) yield return own;
            if (Frozen && FrozenBy != null) yield return new Buff(FrozenBy, new Sign("", Icon.Frozen), "Can't attack on its next turn");
            if (Chill > 0) yield return new Buff(ChilledBy, new Sign("-" + Chill, Icon.Chill), "-" + Chill + " attack until the end of its next turn");
            if (Poison > 0) yield return new Buff(PoisonSource, new Sign("-" + Poison, Icon.Poison), "Loses " + Poison + " health at the start of every turn");
        }
    }

    // One medallion is enough when attack and defense go up by the same amount.
    static IEnumerable<Buff> Bonus(string source, int attack, int defense, string from) {
        if (attack > 0 && attack == defense) {
            yield return new Buff(source, new Sign("+" + attack, Icon.Both), "+" + attack + " attack and +" + defense + " defense" + from);
            yield break;
        }
        if (attack > 0) yield return new Buff(source, new Sign("+" + attack, Icon.Attack), "+" + attack + " attack" + from);
        if (defense > 0) yield return new Buff(source, new Sign("+" + defense, Icon.Defense), "+" + defense + " defense" + from);
    }

    // Changed by support cards. TurnAttack ends with the turn, Warded with the next damage,
    // and Frozen after a turn of its owner in which the champion couldn't attack.
    public int TurnAttack { get; internal set; }
    public bool Warded { get; internal set; }
    public bool Frozen { get; internal set; }
    public bool ItemsDoubled { get; internal set; }

    // The name of the ability that froze it, or null for a support card. A champion that is frozen in its own turn stays
    // frozen for the next one.
    public string FrozenBy { get; internal set; }
    internal bool FrozenAgain;

    // Attack it is missing until the end of its owner's next turn, and the name of the ability that did it.
    public int Chill { get; internal set; }
    public string ChilledBy { get; internal set; }

    // A turn of its owner is over.
    internal void EndTurn() {
        TurnAttack = Chill = Lifted = 0;
        Frozen = FrozenAgain;
        if (!Frozen) FrozenBy = null;
        FrozenAgain = false;
        Rested = !attacked;
        attacked = false;
        Temporary.Clear();
    }

    // Whether it made no attack in its owner's last turn, and whether its ability has charged its next one.
    public bool Rested { get; private set; }
    public bool Charged { get; internal set; }
    bool attacked;
    internal void NoteAttack() {
        attacked = true;
        Charged = false;
        if (Data.usesEdge) Edge = CanStrike ? 0 : Edge + 1;
    }

    // What a champion with a blade collects with its attacks. With all of it the next attack is a Perfect Strike.
    public const int FullEdge = 2;
    public int Edge { get; internal set; }
    public bool CanStrike => Edge >= FullEdge;
    public int StrikeFactor => Ability ? Ability.StrikeFactor(this) : 2;

    // Copies made of smoke that take hits for the champions of its faction on its side.
    public int Illusions { get; internal set; }

    // Damage that a shield around it still takes in its place.
    public int Shield { get; internal set; }

    // Whether it has already stood up again, and whether it would do that now.
    public bool Rebooted { get; internal set; }
    public bool WillReboot => Ability && !Rebooted && Ability.Reboot(this) > 0;

    // Whether this damage would defeat it, unless somebody else helps.
    public bool FallsTo(int damage) => !Warded && !WillReboot && damage > 0 && damage - Shield >= Health;

    // Health it loses at the start of every turn, and the name of the ability that did it. Only a stronger poison replaces it.
    public int Poison { get; internal set; }
    public string PoisonSource { get; internal set; }

    // Damage stays until the champion is defeated. Evolving adds defense but does not heal.
    public int Damage { get; internal set; }

    // New champions can attack from their owner's next turn on.
    public int AttacksLeft { get; internal set; }
    public bool Ready => AttacksLeft > 0;

    public ChampionInPlay(Card card) { Card = card; Data = (ChampionData)card.Data; }

    // Signature item evolves the champion; signature plus at least one universal item reaches the final form.
    public ChampionData.Form Form =>
        !Signature ? Data.baseForm : Universals.Count == 0 ? Data.signatureForm : Data.finalForm;
    public bool IsFinalForm => Signature && Universals.Count > 0;

    public ChampionAbility Ability => Data.ability;
    // 0, 1 or 2 for the base, signature and final form.
    public int Level => IsFinalForm ? 2 : Signature ? 1 : 0;
    // How often it has taken a hit for another champion this turn, and the attack its ability has collected.
    public int GuardsThisTurn { get; internal set; }
    // How often an ability that is limited per turn has worked this turn.
    public int UsesThisTurn { get; internal set; }
    public int Harvested { get; internal set; }
    // The part of TurnAttack that comes from an ability, and the name of that ability.
    public int Lifted { get; internal set; }
    public string LiftedBy { get; internal set; }
    // Attack and defense that another champion gave it for good, and the name of the ability.
    public int Raised { get; internal set; }
    public string RaisedBy { get; internal set; }
    // Attack that an enemy has taken from it for good, and the name of the ability.
    public int Stolen { get; internal set; }
    public string StolenBy { get; internal set; }
    // Defense its ability has collected, and how often that has happened in the current form.
    public int Rooted { get; internal set; }
    public int RootedTimes { get; internal set; }

    bool OnBoard => Card.Owner != null && Card.Owner.Field.Contains(this);

    // The other champions with an ability on the same side of the board.
    IEnumerable<ChampionInPlay> Allies =>
        OnBoard ? Card.Owner.Field.Where(c => c != this && c.Ability) : Enumerable.Empty<ChampionInPlay>();

    // The champions with an ability on the other side.
    IEnumerable<ChampionInPlay> Enemies =>
        OnBoard && Card.Owner.Enemy != null ? Card.Owner.Enemy.Field.Where(c => c.Ability) : Enumerable.Empty<ChampionInPlay>();

    IEnumerable<EquipmentData> Items => Equipment.Select(c => (EquipmentData)c.Data);
    int ItemFactor => ItemsDoubled ? 2 : 1;

    // What this champion gets from its owner's field card.
    FieldInPlay OwnField => OnBoard ? Card.Owner.FieldCard : null;
    // The field cards of both players.
    IEnumerable<FieldInPlay> EveryField =>
        OnBoard ? new[] { Card.Owner.FieldCard, Card.Owner.Enemy?.FieldCard }.Where(f => f != null) : Enumerable.Empty<FieldInPlay>();
    public int EveryAttackDamage => EveryField.Sum(f => f.Data.EveryAttackDamage);
    public int FieldArmor => OwnField != null ? OwnField.Data.Armor(OwnField, this) : 0;
    public int FieldAttack => OwnField != null ? OwnField.Data.AttackBonus(OwnField, this) : 0;
    public int FieldDamage => OwnField != null ? OwnField.Data.AttackDamage(OwnField, this) : 0;
    public int FieldDefense => OwnField != null ? OwnField.Data.DefenseBonus(OwnField, this) : 0;

    public int Attack => Math.Max(0, Form.attack + Items.Sum(i => i.attackBonus) * ItemFactor + bonusAttack + TurnAttack - Chill + FieldAttack
        + (Ability && OnBoard ? Ability.OwnAttack(this) : 0) + Allies.Sum(a => a.Ability.AttackBonus(a, this)) - Enemies.Sum(e => e.Ability.EnemyAttackLoss(e, this)));
    public int Defense => Form.defense + Items.Sum(i => i.defenseBonus) * ItemFactor + bonusDefense + FieldDefense
        + Allies.Sum(a => a.Ability.DefenseBonus(a, this));
    public int Health => Defense - Damage;

    // For card effects. More defense also means more health, even after taking damage.
    public void AddBonus(int attack, int defense) { bonusAttack += attack; bonusDefense += defense; }

    public bool CanEquip(EquipmentData item) =>
        Equipment.Count < Data.ItemSlots && (!item.signature || !Data.isTroop && !Signature && item.requiredChampionId == Data.championId);

    internal void Equip(Card card) {
        var item = (EquipmentData)card.Data;
        Equipment.Add(card);
        if (item.signature) Signature = item; else Universals.Add(item);
    }

    internal void Unequip(Card card) {
        var item = (EquipmentData)card.Data;
        Equipment.Remove(card);
        if (item.signature) Signature = null; else Universals.Remove(item);
        KeepStanding();
        // The others may have had more defense because of its form.
        foreach (var ally in Allies) ally.KeepStanding();
    }

    // Losing defense never defeats a champion by itself.
    internal void KeepStanding() => Damage = Math.Max(0, Math.Min(Damage, Defense - 1));
}

// A field card on the table. Turns counts how often it has grown.
public class FieldInPlay {
    public readonly Card Card;
    public readonly FieldData Data;
    public PlayerState Owner => Card.Owner;
    public int Turns;
    // How often it has answered something this turn, for cards that are limited per turn.
    public int UsesThisTurn { get; internal set; }
    public FieldInPlay(Card card) { Card = card; Data = (FieldData)card.Data; }
}

public enum EffectKind { Damage, Heal, Attack, Save, ExtraAttack, Defense, Poison, Freeze, Chill, Both, Shield, Charge, Reboot, Dread, Edge, Illusion }

// One thing a card or an ability did to a champion, so it can be shown on screen.
public class EffectResult {
    public ChampionInPlay Champion;
    public EffectKind Kind;
    public int Amount;
    public bool Blocked, Defeated;
}

// One time a champion's ability did something, or a field card answered a defeat. Only one of the two sources is set.
public class AbilityUse {
    public ChampionInPlay Source;
    public FieldInPlay Field;
    public readonly List<EffectResult> Results = new List<EffectResult>();
    public readonly List<Card> Drawn = new List<Card>();
    // Defeated champions that went back to their owner's hand.
    public readonly List<Card> Returned = new List<Card>();
    public PlayerState LifeLostBy;
    public int LifeLost;
    public bool IsEmpty => Results.Count == 0 && Drawn.Count == 0 && Returned.Count == 0 && LifeLost == 0;
}

public class PlayerState {
    public readonly List<Card> Deck = new List<Card>();
    public readonly List<Card> Hand = new List<Card>();
    public readonly List<Card> Discard = new List<Card>();
    public readonly List<ChampionInPlay> Field = new List<ChampionInPlay>();
    public readonly List<Card> Support = new List<Card>();
    public PlayerState Enemy { get; internal set; }
    public FieldInPlay FieldCard { get; internal set; }
    public int Life { get; internal set; } = MatchState.StartingLife;

    // How many times this player has had to draw from an empty deck.
    internal int EmptyDraws;

    // Support cards used this turn, and whether the one rescue per match has happened.
    internal int SupportsPlayed;
    // Cards traded for new ones this turn.
    public int Trades { get; internal set; }
    public bool SaveUsed { get; internal set; }

    public bool IsFreeForChampion(int slot) => slot >= 0 && slot < MatchState.FieldSize && !Field.Exists(c => c.Card.Slot == slot);
    public bool IsFreeForSupport(int slot) => slot >= 0 && slot < MatchState.SupportSize && !Support.Exists(c => c.Slot == slot);

    // The wanted place, or the first free one if that is taken or none was chosen.
    static int Place(int wanted, Predicate<int> isFree) {
        if (isFree(wanted)) return wanted;
        int slot = 0;
        while (!isFree(slot)) slot++;
        return slot;
    }
    internal int PlaceForChampion(int wanted) => Place(wanted, IsFreeForChampion);
    internal int PlaceForSupport(int wanted) => Place(wanted, IsFreeForSupport);

    // True when neither the hand nor the table has a champion. Troops don't count.
    public bool HasNoChampion => !Field.Exists(c => !c.Data.isTroop) && !Hand.Exists(IsChampion);

    static bool IsChampion(Card card) => card.Data is ChampionData { isTroop: false };

    // Takes the top card of the deck. A player without any champion gets the next champion instead, so nobody is ever
    // stuck with signature items and troops.
    internal Card Draw() {
        int champion = HasNoChampion ? Deck.FindLastIndex(IsChampion) : -1;
        return champion >= 0 ? Take(champion) : DrawTop();
    }

    internal Card DrawTop() => Deck.Count > 0 ? Take(Deck.Count - 1) : null;

    Card Take(int place) {
        var card = Deck[place];
        Deck.RemoveAt(place);
        Hand.Add(card);
        return card;
    }
}

// What happened in one attack. Target is the champion that was hit, which can be one that stepped in front of the
// chosen one. It is null when the attack hit the player directly.
public class AttackResult {
    public ChampionInPlay Attacker, Target;
    public int DamageDealt, DamageTaken;
    // Damage that thick skin or a shield kept away.
    public int TargetSpared, AttackerSpared;
    // Damage that was not needed to defeat the target.
    public int Leftover;
    public bool TargetDefeated, AttackerDefeated, TargetBlocked, AttackerBlocked;
    // Whether it was a Perfect Strike, and whether it only hit an illusion.
    public bool Perfect, HitIllusion;
}

public class MatchState {
    public const int StartingHand = 4, HandLimit = 8, ActionsPerTurn = 3, FieldSize = 4, SupportSize = 4, StartingLife = 30;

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

    public readonly Random Random;

    // What the last support or field card did, and the abilities that answered the last thing that happened, in order.
    public readonly List<EffectResult> Effects = new List<EffectResult>();
    public readonly List<AbilityUse> AbilityUses = new List<AbilityUse>();
    // Where results are written at the moment: Effects or the results of an ability.
    List<EffectResult> reports;

    // The two players in an order that is the same on both computers of an online match, where each player is Human on
    // their own. Whatever depends on an order or on chance goes by this one.
    readonly PlayerState[] sides;
    public IEnumerable<ChampionInPlay> Everyone => sides[0].Field.Concat(sides[1].Field);

    public PlayerState Winner => Human.Life <= 0 ? Opponent : Opponent.Life <= 0 ? Human : null;

    // A match for learning the game: the human player goes first, and both draw their cards in the order of the lists.
    public static MatchState Arranged(IReadOnlyList<CardData> humanDeck, IReadOnlyList<CardData> opponentDeck) =>
        new MatchState(humanDeck, opponentDeck, new Random(), false, true);

    public MatchState(IReadOnlyList<CardData> humanDeck, IReadOnlyList<CardData> opponentDeck, Random random, bool opponentLeads = false) : this(humanDeck, opponentDeck, random, opponentLeads, false) { }

    MatchState(IReadOnlyList<CardData> humanDeck, IReadOnlyList<CardData> opponentDeck, Random random, bool opponentLeads, bool arranged) {
        Random = random;
        reports = Effects;
        Human.Enemy = Opponent;
        Opponent.Enemy = Human;
        sides = opponentLeads ? new[] { Opponent, Human } : new[] { Human, Opponent };
        foreach (var side in sides) Setup(side, side == Human ? humanDeck : opponentDeck, arranged ? null : random);
        First = arranged ? Human : sides[random.Next(2)];
        var second = First == Human ? Opponent : Human;
        for (int i = 0; i < SecondPlayerExtraCards; i++) second.Draw();
    }

    static void Setup(PlayerState player, IReadOnlyList<CardData> list, Random random) {
        foreach (var data in list) player.Deck.Add(new Card(data, player));
        // The last card of the list is on top of the deck.
        if (random == null) player.Deck.Reverse();
        else for (int i = player.Deck.Count - 1; i > 0; i--) {
            int j = random.Next(i + 1);
            (player.Deck[i], player.Deck[j]) = (player.Deck[j], player.Deck[i]);
        }
        // The last card is a champion if none of the others is.
        for (int i = 1; i < StartingHand; i++) player.DrawTop();
        player.Draw();
    }

    // Starts the next player's turn and returns the card drawn, or null if the deck is empty.
    // Each draw from an empty deck costs one more life than the last, so a match always ends.
    public Card BeginNextTurn() {
        ClearResults();
        if (Active != null)
            foreach (var champion in Active.Field) champion.EndTurn();
        Active = Active == null ? First : Inactive;
        if (Active == First) Round++;
        Phase = Phase.Main;
        Actions = ActionsPerTurn;
        Active.SupportsPlayed = Active.Trades = 0;
        foreach (var champion in Everyone) champion.GuardsThisTurn = champion.UsesThisTurn = 0;
        foreach (var field in FieldsInPlay) field.UsesThisTurn = 0;
        foreach (var champion in Active.Field) champion.AttacksLeft = champion.Frozen ? 0 : 1;

        var card = Active.Draw();
        EmptyDeckDamage = card == null ? ++Active.EmptyDraws : 0;
        LoseLife(Active, EmptyDeckDamage);
        return card;
    }

    // Field cards in play, the active player's first. Call TriggerField once for each at the start of every turn.
    public List<FieldInPlay> FieldsInPlay => new[] { Active.FieldCard, Inactive.FieldCard }.Where(f => f != null).ToList();

    public void TriggerField(FieldInPlay field) {
        ClearResults();
        field.Data.OnTurnStart(this, field);
    }

    // Call this once at the start of every turn, after the field cards. Poison hurts the champions of both players.
    public void TriggerPoison() {
        ClearResults();
        foreach (var champion in Everyone.Where(c => c.Poison > 0).ToList())
            if (IsInPlay(champion)) Hurt(champion, champion.Poison);
    }

    // Call this once at the start of every turn, after the poison.
    public void TriggerTurnAbilities() {
        ClearResults();
        foreach (var champion in Active.Field.ToList())
            if (IsInPlay(champion)) Use(champion, (ability, use) => ability.OnTurnStart(this, champion, use));
    }

    void ClearResults() {
        Effects.Clear();
        AbilityUses.Clear();
    }

    // Lets an ability act and remembers what it did. Other abilities can answer in the middle of it.
    void Use(ChampionInPlay champion, Action<ChampionAbility, AbilityUse> act) {
        if (champion.Ability) Use(new AbilityUse { Source = champion }, use => act(champion.Ability, use));
    }

    void Use(AbilityUse use, Action<AbilityUse> act) {
        AbilityUses.Add(use);
        var outer = reports;
        reports = use.Results;
        act(use);
        reports = outer;
        if (use.IsEmpty) AbilityUses.Remove(use);
    }

    // False once it has been defeated, which an answer to something else can do at any time.
    public static bool IsInPlay(ChampionInPlay champion) => champion.Card.Owner.Field.Contains(champion);

    public PlayerState EnemyOf(PlayerState player) => player == Human ? Opponent : Human;

    // ---------- What card effects and abilities can do ----------

    public void Report(ChampionInPlay champion, EffectKind kind, int amount) =>
        reports.Add(new EffectResult { Champion = champion, Kind = kind, Amount = amount });

    // One hit on a champion.
    public void DealDamage(ChampionInPlay champion, int amount) => Hurt(champion, Withstood(champion, amount - ArmorOf(champion)));

    // Damage that no armor helps against.
    void Hurt(ChampionInPlay champion, int amount) {
        bool blocked = !TakeDamage(champion, ref amount);
        Report(champion, EffectKind.Damage, blocked ? 0 : amount);
        var result = reports[reports.Count - 1];
        result.Blocked = blocked;
        if (!IsDefeated(champion)) {
            if (!blocked) AnnounceHurt(champion, amount);
            return;
        }
        result.Defeated = true;
        Remove(champion);
        AnnounceDefeat(champion, null);
    }

    // One hit on several champions.
    public void DealDamage(IEnumerable<ChampionInPlay> champions, int amount) {
        foreach (var champion in champions.ToList()) if (IsInPlay(champion)) DealDamage(champion, amount);
    }

    // Takes a champion that has just been defeated from the discard pile back to its owner's hand.
    public void ReturnToHand(ChampionInPlay fallen, AbilityUse use) {
        if (!fallen.Card.Owner.Discard.Remove(fallen.Card)) return;
        fallen.Card.Owner.Hand.Add(fallen.Card);
        use.Returned.Add(fallen.Card);
    }

    // Brings a random card that fits from the discard pile of a field card's owner back to the hand. False without one.
    public bool ReturnFallen(FieldInPlay field, Predicate<Card> wanted) {
        var fitting = field.Owner.Discard.FindAll(wanted);
        if (fitting.Count == 0) return false;
        var card = fitting[Random.Next(fitting.Count)];
        field.Owner.Discard.Remove(card);
        field.Owner.Hand.Add(card);
        Use(new AbilityUse { Field = field }, use => use.Returned.Add(card));
        return true;
    }

    // Takes all the health a champion has left. Nothing it wears helps against that.
    public void Finish(ChampionInPlay champion) => Hurt(champion, champion.Health + champion.Shield);

    // Moves attack from one champion to another for as long as both are in play.
    public void StealAttack(ChampionInPlay thief, ChampionInPlay victim, int amount, string source) {
        amount = Math.Min(amount, victim.Attack);
        if (amount <= 0) return;
        victim.AddBonus(-amount, 0);
        victim.Stolen += amount;
        victim.StolenBy = source;
        thief.AddBonus(amount, 0);
        thief.Harvested += amount;
        Report(victim, EffectKind.Dread, amount);
        Report(thief, EffectKind.Attack, amount);
    }

    public void DamagePlayer(PlayerState player, int amount, AbilityUse use) {
        use.LifeLostBy = player;
        use.LifeLost = Math.Min(amount, player.Life);
        LoseLife(player, amount);
    }

    public void Heal(ChampionInPlay champion, int amount) {
        amount = Math.Min(amount, champion.Damage);
        if (amount <= 0) return;
        champion.Damage -= amount;
        Report(champion, EffectKind.Heal, amount);
    }

    // More attack and defense for as long as it is in play.
    public void Raise(ChampionInPlay champion, int amount, string source) {
        champion.AddBonus(amount, amount);
        champion.Raised += amount;
        champion.RaisedBy = source;
        Report(champion, EffectKind.Both, amount);
    }

    // Edge for a champion with a blade that still has room for it.
    public void Sharpen(ChampionInPlay champion, int amount) {
        if (!champion.Data.usesEdge) return;
        amount = Math.Min(amount, ChampionInPlay.FullEdge - champion.Edge);
        if (amount <= 0) return;
        champion.Edge += amount;
        Report(champion, EffectKind.Edge, amount);
    }

    // It has at least this many illusions from now on.
    public void Conjure(ChampionInPlay champion, int amount) {
        if (amount <= champion.Illusions) return;
        champion.Illusions = amount;
        Report(champion, EffectKind.Illusion, amount);
    }

    // It can't attack in its owner's next turn. Null as the source stands for a support card, which says so itself.
    public void Freeze(ChampionInPlay champion, string source) {
        champion.Frozen = true;
        champion.FrozenBy = source;
        if (champion.Card.Owner != Active) return;
        champion.FrozenAgain = true;
        champion.AttacksLeft = 0;
    }

    // Less attack until the end of its owner's next turn. Only a stronger chill replaces it.
    public void Chill(ChampionInPlay champion, int amount, string source) {
        if (amount <= champion.Chill) return;
        champion.Chill = amount;
        champion.ChilledBy = source;
    }

    // Lets a field card draw cards for its owner, so that they can be shown.
    public void DrawFor(FieldInPlay field, int cards, AbilityUse use) {
        for (int i = 0; i < cards; i++) {
            var card = field.Owner.Draw();
            if (card != null) use.Drawn.Add(card);
        }
    }

    // The same for a random card of some kind.
    public void DrawFor(FieldInPlay field, Predicate<Card> wanted) => Use(new AbilityUse { Field = field }, use => {
        var card = DrawRandom(field.Owner, wanted);
        if (card != null) use.Drawn.Add(card);
    });

    public void DrawFor(FieldInPlay field, int cards) => Use(new AbilityUse { Field = field }, use => DrawFor(field, cards, use));

    public void ReturnItem(ChampionInPlay champion, Card item) {
        champion.Unequip(item);
        item.Owner.Hand.Add(item);
    }

    // Moves a random card that fits from the deck to the hand.
    public Card DrawRandom(PlayerState player, Predicate<Card> wanted) {
        var fitting = player.Deck.FindAll(wanted);
        if (fitting.Count == 0) return null;
        var card = fitting[Random.Next(fitting.Count)];
        player.Deck.Remove(card);
        player.Hand.Add(card);
        return card;
    }

    // A shield takes what it can, and the amount goes down by that. After it a ward takes the whole hit and is used up:
    // then this returns false.
    static bool TakeDamage(ChampionInPlay champion, ref int amount) {
        int absorbed = Math.Min(champion.Shield, Math.Max(0, amount));
        champion.Shield -= absorbed;
        amount -= absorbed;
        if (amount <= 0) return true;
        if (!champion.Warded) { champion.Damage += amount; return true; }
        champion.Warded = false;
        var ward = champion.Supports.Find(c => c.Data is WardSupport);
        if (ward != null) {
            champion.Supports.Remove(ward);
            ward.Owner.Support.Remove(ward);
            ward.Owner.Discard.Add(ward);
        }
        return false;
    }

    // ---------- Hand limit ----------

    // How many cards the active player has to drop before anything else can be done. The other player's hand can be too
    // large for a while: they drop when their turn begins.
    public int TooMany => Winner != null || Active == null ? 0 : Math.Max(0, Active.Hand.Count - HandLimit);

    // Puts a card that is too many on the discard pile. It costs no action, and there is no new card for it.
    public bool Drop(Card card) {
        if (TooMany == 0 || !Active.Hand.Remove(card)) return false;
        ClearResults();
        Active.Discard.Add(card);
        return true;
    }

    // ---------- Main phase ----------

    bool CanAct(Card card, int cost = 1) =>
        Winner == null && TooMany == 0 && Phase == Phase.Main && Actions >= cost && card.Owner == Active && Active.Hand.Contains(card);

    public bool CanDeploy(Card card) => CanAct(card) && card.Data is ChampionData && Active.Field.Count < FieldSize;

    public bool CanEquip(Card card, ChampionInPlay target) =>
        CanAct(card) && card.Data is EquipmentData item && Active.Field.Contains(target) && target.CanEquip(item);

    // Everyone a support card could be used on. Empty for cards without a target.
    IEnumerable<ChampionInPlay> TargetsOf(SupportData support) {
        var side = support.Target == SupportTarget.OwnChampion ? Active.Field
            : support.Target == SupportTarget.EnemyChampion ? Inactive.Field
            : support.Target == SupportTarget.AnyChampion ? Active.Field.Concat(Inactive.Field)
            : Enumerable.Empty<ChampionInPlay>();
        return side.Where(support.CanTarget);
    }

    // Actions it takes to use a support or field card.
    public int CostOf(SupportData support) =>
        !support.IsField && Active.SupportsPlayed == 0 && Active.Field.Exists(c => c.Ability && c.Ability.FreeFirstSupport(c)) ? 0 : 1;

    public bool HasFreePlace(SupportData support) => support.IsField || Active.Support.Count < SupportSize;

    // True when the card can be used in at least one way.
    public bool CanPlaceSupport(Card card) =>
        card.Data is SupportData support && CanAct(card, CostOf(support)) && HasFreePlace(support) && support.CanUse(this, Active)
        && (support.Target == SupportTarget.None || TargetsOf(support).Any());

    // The target is null for cards without one.
    public bool CanPlaySupport(Card card, ChampionInPlay target) =>
        CanPlaceSupport(card) && (((SupportData)card.Data).Target == SupportTarget.None ? target == null : TargetsOf((SupportData)card.Data).Contains(target));

    public List<Card> ChoicesFor(Card card, ChampionInPlay target) => ((SupportData)card.Data).Choices(this, Active, target);

    // Actions it takes to trade a card for a new one.
    public int TradeCost => Active.Field.Exists(c => c.Ability && c.Ability.FreeTrades(c) > Active.Trades) ? 0 : 1;

    public bool CanDiscard(Card card) => CanAct(card, TradeCost);

    // Without a free slot of its own choice the champion takes the first free one.
    public ChampionInPlay Deploy(Card card, int slot = -1) {
        if (!CanDeploy(card)) return null;
        card.Slot = Active.PlaceForChampion(slot);
        Spend(card);
        var champion = new ChampionInPlay(card);
        Active.Field.Add(champion);
        ClearResults();
        Use(champion, (ability, use) => ability.OnGrown(this, champion, -1, use));
        foreach (var ally in Active.Field.ToList())
            if (ally != champion) Use(ally, (ability, use) => ability.OnAllyPlayed(this, ally, champion, use));
        var field = Active.FieldCard;
        if (field != null) Use(new AbilityUse { Field = field }, use => field.Data.OnDeployed(this, field, champion, use));
        return champion;
    }

    public bool Equip(Card card, ChampionInPlay target) {
        if (!CanEquip(card, target)) return false;
        Spend(card);
        int before = target.Level;
        target.Equip(card);
        ClearResults();
        if (target.Level == before) return true;
        Use(target, (ability, use) => ability.OnGrown(this, target, before, use));
        var field = Active.FieldCard;
        if (field != null) Use(new AbilityUse { Field = field }, use => field.Data.OnEvolved(this, field, target, use));
        return true;
    }

    // Choice is one of ChoicesFor. It can be left out when there is only one. Slot is for cards that stay on the table.
    public bool PlaySupport(Card card, ChampionInPlay target, Card choice = null, int slot = -1) {
        if (!CanPlaySupport(card, target)) return false;
        var support = (SupportData)card.Data;
        var choices = ChoicesFor(card, target);
        if (choice == null && choices.Count == 1) choice = choices[0];
        if (choices.Count > 0 && !choices.Contains(choice)) return false;

        Spend(card, CostOf(support));
        ClearResults();
        if (support.IsField) {
            // A player has one field card at a time.
            if (Active.FieldCard != null) Active.Discard.Add(Active.FieldCard.Card);
            Active.FieldCard = new FieldInPlay(card);
            foreach (var champion in Active.Field) champion.KeepStanding();
            Active.FieldCard.Data.OnPlayed(this, Active.FieldCard);
            return true;
        }
        if (support.Stays) {
            card.Slot = Active.PlaceForSupport(slot);
            Active.Support.Add(card);
            target.Supports.Add(card);
        }
        support.Apply(this, Active, target, choice);
        if (support.Lingers) target.Temporary.Add(support);
        if (!support.Stays) Active.Discard.Add(card);
        bool first = Active.SupportsPlayed++ == 0;
        foreach (var champion in Active.Field.ToList())
            if (IsInPlay(champion)) Use(champion, (ability, use) => ability.OnSupportPlayed(this, champion, first, use));
        return true;
    }

    // Trades the card for a new one. Drawn is null when the deck is empty, which costs no life here.
    public bool Discard(Card card, out Card drawn) {
        drawn = null;
        if (!CanDiscard(card)) return false;
        Spend(card, TradeCost);
        ClearResults();
        Active.Discard.Add(card);
        drawn = Active.Draw();
        int number = ++Active.Trades;
        foreach (var champion in Active.Field.ToList()) Use(champion, (ability, use) => ability.OnTraded(this, champion, number, use));
        return true;
    }

    void Spend(Card card, int cost = 1) {
        Active.Hand.Remove(card);
        Actions -= cost;
    }

    // ---------- Battle phase ----------

    public bool CanBeginBattle => Winner == null && TooMany == 0 && Phase == Phase.Main && Active.Field.Exists(c => c.Ready);

    public bool BeginBattle() {
        if (!CanBeginBattle) return false;
        Phase = Phase.Battle;
        return true;
    }

    public bool CanAttackWith(ChampionInPlay attacker) =>
        Winner == null && TooMany == 0 && Phase == Phase.Battle && attacker.Ready && Active.Field.Contains(attacker);

    public bool CanAttack(ChampionInPlay attacker, ChampionInPlay target) =>
        CanAttackWith(attacker) && Inactive.Field.Contains(target);

    // Champions protect their player: a direct attack needs an empty enemy board, or an ability that gets past them.
    public bool CanAttackPlayer(ChampionInPlay attacker) =>
        CanAttackWith(attacker) && (Inactive.Field.Count == 0 || attacker.Ability && attacker.Ability.AttacksPastChampions(attacker));

    // What an attack of this champion deals, and what it costs the champion itself.
    public static int DamageOf(ChampionInPlay attacker) =>
        (attacker.Attack + (attacker.Ability ? attacker.Ability.AttackDamage(attacker) : 0) + attacker.FieldDamage + attacker.EveryAttackDamage)
        * (attacker.CanStrike ? attacker.StrikeFactor : 1);
    public static int RecoilOf(ChampionInPlay attacker) => attacker.Ability ? attacker.Ability.Recoil(attacker) : 0;

    static int ArmorOf(ChampionInPlay champion) => (champion.Ability ? champion.Ability.Armor(champion) : 0) + champion.FieldArmor;
    // What is left of a hit on a champion that can only be hurt so much at once.
    static int Withstood(ChampionInPlay champion, int damage) =>
        Math.Max(0, champion.Ability ? Math.Min(damage, champion.Ability.MostDamage(champion)) : damage);

    // The damage that would go on to the player after an attack with this much damage.
    public static int BurnsThrough(ChampionInPlay attacker, ChampionInPlay defender, int damage) =>
        attacker.Ability && defender.FallsTo(damage) ? Math.Min(attacker.Ability.BurnsThrough(attacker), damage - defender.Shield - defender.Health) : 0;

    // Whether a champion would survive this much damage from an attack, but not what comes after it.
    public static bool Finishes(ChampionInPlay attacker, ChampionInPlay defender, int damage) {
        int left = defender.Health - (damage - defender.Shield);
        return attacker.Ability && !defender.Warded && damage > defender.Shield && left > 0 && left <= attacker.Ability.Finishes(attacker);
    }

    static int DamageAgainst(ChampionInPlay champion, ChampionInPlay enemy) => champion.Ability ? champion.Ability.DamageAgainst(champion, enemy) : 0;

    // More damage for both sides of every fight.
    int FightDamage => new[] { Human.FieldCard, Opponent.FieldCard }.Where(f => f != null).Sum(f => f.Data.FightDamage);

    // Hits before the one who is hit withstands them.
    int HitBackBy(ChampionInPlay defender, ChampionInPlay attacker) =>
        attacker.CanStrike ? 0 : defender.Attack + DamageAgainst(defender, attacker) + FightDamage - ArmorOf(attacker);
    int HitBy(ChampionInPlay attacker, ChampionInPlay defender) =>
        DamageOf(attacker) + DamageAgainst(attacker, defender) + FightDamage - ArmorOf(defender);

    // Everything the attacker takes when it hits this champion.
    public int DamageBack(ChampionInPlay attacker, ChampionInPlay defender) {
        // An illusion can't hit back.
        if (IllusionFor(defender) != null) return RecoilOf(attacker);
        int hit = Withstood(attacker, HitBackBy(defender, attacker));
        return (attacker.Ability ? attacker.Ability.HitBack(attacker, hit) : hit) + RecoilOf(attacker);
    }

    // What abilities of the defending side do to the attacker after the fight.
    public static int Reflected(ChampionInPlay attacked) =>
        attacked.Card.Owner.Field.Where(c => c.Ability).Sum(c => c.Ability.Reflects(c, attacked));

    // The champions an attack also reaches: the closest one in the row, or the closest on each side.
    public static List<ChampionInPlay> SplashTargets(ChampionInPlay attacker, ChampionInPlay target) {
        var reached = new List<ChampionInPlay>();
        if (!attacker.Ability || attacker.Ability.Splash(attacker) <= 0) return reached;
        int place = target.Card.Slot;
        var row = target.Card.Owner.Field.Where(c => c != target).OrderBy(c => c.Card.Slot).ToList();
        var before = row.LastOrDefault(c => c.Card.Slot < place);
        var after = row.FirstOrDefault(c => c.Card.Slot > place);
        if (before != null && after != null && !attacker.Ability.SplashesBothSides(attacker))
            reached.Add(after.Card.Slot - place < place - before.Card.Slot ? after : before);
        else reached.AddRange(new[] { before, after }.Where(c => c != null));
        return reached;
    }

    int DamageTo(ChampionInPlay attacker, ChampionInPlay defender) =>
        Withstood(defender, HitBy(attacker, defender));

    // The champion whose illusion would take a hit on this one, or null.
    public static ChampionInPlay IllusionFor(ChampionInPlay target) =>
        target.Warded ? null : target.Card.Owner.Field.Find(c => c.Illusions > 0 && c.Data.faction == target.Data.faction);

    // The champion that will take the hit, and how hard. That is the target, or a champion that steps in front of it.
    public ChampionInPlay DefenderOf(ChampionInPlay attacker, ChampionInPlay target, out int damage) {
        damage = DamageTo(attacker, target);
        // A ward stops the hit anyway.
        if (target.Warded) return target;
        if (IllusionFor(target) != null) {
            damage = 0;
            return target;
        }
        var guard = target.Card.Owner.Field.Find(c => c != target && c.Ability && c.Ability.CanGuard(c));
        if (guard == null) return target;
        damage = Math.Max(0, DamageTo(attacker, guard) - guard.Ability.GuardArmor(guard));
        return guard;
    }

    // Both champions hit each other. Only defense goes down; attack stays the same.
    public AttackResult Attack(ChampionInPlay attacker, ChampionInPlay target) {
        if (!CanAttack(attacker, target)) return null;
        ClearResults();
        attacker.AttacksLeft--;
        var illusionist = IllusionFor(target);
        bool perfect = attacker.CanStrike;
        var defender = DefenderOf(attacker, target, out int dealt);
        if (defender != target) defender.GuardsThisTurn++;
        target = defender;
        int taken = DamageBack(attacker, target);
        // Nothing was kept away from someone who wasn't hit back at all.
        bool safe = perfect || illusionist != null;
        int targetWithstood = Math.Max(0, HitBy(attacker, target)) - DamageTo(attacker, target);
        int attackerWithstood = safe ? 0 : Math.Max(0, HitBackBy(target, attacker)) - Withstood(attacker, HitBackBy(target, attacker));
        int targetArmor = ArmorOf(target), attackerArmor = safe ? 0 : ArmorOf(attacker);
        NoteAttack(attacker);
        var defenders = Inactive.Field.ToList();
        var result = new AttackResult { Attacker = attacker, Target = target, Perfect = perfect, HitIllusion = illusionist != null };
        int absorbedByTarget = target.Shield, absorbedByAttacker = attacker.Shield;
        if (illusionist != null) illusionist.Illusions--;
        result.TargetBlocked = !TakeDamage(target, ref dealt) || illusionist != null;
        result.AttackerBlocked = !TakeDamage(attacker, ref taken);
        absorbedByTarget -= target.Shield;
        absorbedByAttacker -= attacker.Shield;
        result.DamageDealt = result.TargetBlocked ? 0 : dealt;
        result.DamageTaken = result.AttackerBlocked ? 0 : taken;
        result.TargetSpared = result.TargetBlocked ? 0 : targetArmor + targetWithstood + absorbedByTarget;
        result.AttackerSpared = result.AttackerBlocked ? 0 : attackerArmor + attackerWithstood + absorbedByAttacker;
        result.TargetDefeated = IsDefeated(target);
        if (result.TargetDefeated) result.Leftover = -target.Health;
        result.AttackerDefeated = IsDefeated(attacker);
        // Both leave before anyone answers, so champions that fall together don't profit from each other.
        if (!result.TargetDefeated) AnnounceHurt(target, result.DamageDealt);
        if (!result.AttackerDefeated) AnnounceHurt(attacker, result.DamageTaken);
        if (!result.TargetDefeated && result.DamageDealt > 0) Poison(attacker, target);
        if (!result.AttackerDefeated && result.DamageTaken > 0) Poison(target, attacker);
        if (result.TargetDefeated) Remove(target);
        if (result.AttackerDefeated) Remove(attacker);
        if (result.TargetDefeated) AnnounceDefeat(target, attacker);
        if (result.AttackerDefeated) AnnounceDefeat(attacker, target);
        Use(attacker, (ability, use) => ability.OnAttacked(this, attacker, result, use));
        foreach (var champion in defenders)
            if (IsInPlay(champion) && IsInPlay(attacker)) Use(champion, (ability, use) => ability.OnAttackedBy(this, champion, result, use));
        return result;
    }

    // Some fields only help the first attack of a turn.
    void NoteAttack(ChampionInPlay attacker) {
        if (attacker.FieldDamage > 0) Active.FieldCard.UsesThisTurn++;
        attacker.NoteAttack();
    }

    public AttackResult AttackPlayer(ChampionInPlay attacker) {
        if (!CanAttackPlayer(attacker)) return null;
        ClearResults();
        attacker.AttacksLeft--;
        var result = new AttackResult { Attacker = attacker, DamageDealt = DamageOf(attacker), Perfect = attacker.CanStrike };
        LoseLife(Inactive, result.DamageDealt);
        int recoil = RecoilOf(attacker);
        NoteAttack(attacker);
        result.AttackerBlocked = !TakeDamage(attacker, ref recoil);
        result.DamageTaken = result.AttackerBlocked ? 0 : recoil;
        result.AttackerDefeated = IsDefeated(attacker);
        if (result.AttackerDefeated) {
            Remove(attacker);
            AnnounceDefeat(attacker, null);
        } else AnnounceHurt(attacker, result.DamageTaken);
        return result;
    }

    // A defeated champion goes to its owner's discard pile together with its equipment and support cards.
    static void Remove(ChampionInPlay champion) {
        var owner = champion.Card.Owner;
        owner.Field.Remove(champion);
        owner.Discard.AddRange(champion.Equipment);
        owner.Support.RemoveAll(champion.Supports.Contains);
        owner.Discard.AddRange(champion.Supports);
        owner.Discard.Add(champion.Card);
        // The others may have had more defense because of it.
        foreach (var other in owner.Field) other.KeepStanding();
    }

    void Poison(ChampionInPlay source, ChampionInPlay victim) {
        int poison = source.Ability ? source.Ability.Poison(source) : 0;
        if (poison <= victim.Poison) return;
        Use(source, (ability, use) => {
            victim.Poison = poison;
            victim.PoisonSource = ability.displayName;
            Report(victim, EffectKind.Poison, poison);
        });
    }

    // It can stand up again by itself, or another champion can prevent it at the last moment.
    bool IsDefeated(ChampionInPlay champion) {
        if (champion.Health > 0) return false;
        if (champion.WillReboot) {
            int health = champion.Ability.Reboot(champion);
            champion.Rebooted = true;
            champion.Damage = Math.Max(0, champion.Defense - health);
            Use(champion, (ability, use) => Report(champion, EffectKind.Reboot, champion.Health));
            return false;
        }
        var owner = champion.Card.Owner;
        var savior = owner.Field.Find(c => c != champion && c.Health > 0 && c.Ability && c.Ability.CanSave(c));
        if (savior == null) return true;
        owner.SaveUsed = true;
        champion.Damage = champion.Defense - 1;
        Use(savior, (ability, use) => Report(champion, EffectKind.Save, 1));
        return false;
    }

    void AnnounceHurt(ChampionInPlay champion, int amount) {
        if (amount > 0) Use(champion, (ability, use) => ability.OnHurt(this, champion, use));
    }

    // The fallen champion has the last word before the others answer.
    void AnnounceDefeat(ChampionInPlay fallen, ChampionInPlay killer) {
        Use(fallen, (ability, use) => ability.OnFallen(this, fallen, use));
        foreach (var champion in Active.Field.Concat(Inactive.Field).ToList())
            if (IsInPlay(champion)) Use(champion, (ability, use) => ability.OnDefeated(this, champion, fallen, killer, use));
        foreach (var field in FieldsInPlay)
            Use(new AbilityUse { Field = field }, use => field.Data.OnDefeated(this, field, fallen, killer, use));
    }

    static void LoseLife(PlayerState player, int amount) => player.Life = Math.Max(0, player.Life - amount);

    // A number that stands for everything on the table. It is equal on both computers of an online match.
    public int Checksum() {
        uint sum = 2166136261;
        void Add(int number) { unchecked { sum = (sum ^ (uint)number) * 16777619; } }
        void AddCards(IEnumerable<Card> cards) {
            foreach (var card in cards) foreach (char letter in card.Data.CardName) Add(letter);
            Add(-1);
        }
        Add(Round);
        Add((int)Phase);
        Add(Actions);
        foreach (var side in sides) {
            Add(side == Active ? 1 : 0);
            Add(side.Life);
            Add(side.Trades);
            AddCards(side.Deck);
            AddCards(side.Hand);
            AddCards(side.Discard);
            AddCards(side.Support);
            foreach (var champion in side.Field) {
                AddCards(new[] { champion.Card });
                AddCards(champion.Equipment);
                foreach (int number in new[] { champion.Card.Slot, champion.Attack, champion.Health, champion.AttacksLeft, champion.Warded ? 1 : 0, champion.Frozen ? 1 : 0, champion.Poison, champion.Chill, champion.RootedTimes, champion.Shield, champion.Charged ? 1 : 0, champion.Rested ? 1 : 0, champion.Rebooted ? 1 : 0, champion.Raised, champion.Stolen, champion.Edge, champion.Illusions }) Add(number);
            }
            if (side.FieldCard == null) continue;
            AddCards(new[] { side.FieldCard.Card });
            Add(side.FieldCard.Turns);
            Add(side.FieldCard.UsesThisTurn);
        }
        return unchecked((int)sum);
    }
}
