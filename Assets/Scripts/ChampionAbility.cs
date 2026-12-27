using UnityEngine;

// How the light looks that goes from an ability or field card to the champions it changes.
public enum EffectLook { Beam, Blast, Lightning, FromAbove }

// Common base for what a champion does while it is on the board. Each kind is a small class in the
// "Champion Abilities" folder. Numbers come in threes: base form, signature form and final form. What the card
// says about it is the effect text of each form.
public abstract class ChampionAbility : ScriptableObject {
    public string displayName = "New Ability";

    // Attack that another champion of the same player has only because of this one.
    public virtual int AttackBonus(ChampionInPlay self, ChampionInPlay other) => 0;

    // The same for defense. A champion that loses it again is never defeated by that.
    public virtual int DefenseBonus(ChampionInPlay self, ChampionInPlay other) => 0;

    // Attack that the champion itself has only because of this.
    public virtual int OwnAttack(ChampionInPlay self) => 0;

    // Called when the champion is played, with -1 as the level before, and when it evolves.
    public virtual void OnGrown(MatchState match, ChampionInPlay self, int levelBefore, AbilityUse use) { }

    // Called when its owner has played another champion.
    public virtual void OnAllyPlayed(MatchState match, ChampionInPlay self, ChampionInPlay played, AbilityUse use) { }

    // Attack that an enemy is missing only because of this one. It may depend on health, but not on attack.
    public virtual int EnemyAttackLoss(ChampionInPlay self, ChampionInPlay enemy) => 0;

    // True when its numbers change with something that happens elsewhere, such as the cards in its owner's hand.
    public virtual bool CountsHand => false;

    // Called at the start of its owner's turn.
    public virtual void OnTurnStart(MatchState match, ChampionInPlay self, AbilityUse use) { }

    // Called after its owner has used a support card. Field cards don't count.
    public virtual void OnSupportPlayed(MatchState match, ChampionInPlay self, bool firstThisTurn, AbilityUse use) { }

    // Called when it has taken damage and is still standing.
    public virtual void OnHurt(MatchState match, ChampionInPlay self, AbilityUse use) { }

    // Called when it has been defeated itself. It has already left the board.
    public virtual void OnFallen(MatchState match, ChampionInPlay self, AbilityUse use) { }

    // Called after it has attacked a champion. Target is the one that was hit, which may have been defeated by it.
    public virtual void OnAttacked(MatchState match, ChampionInPlay self, AttackResult attack, AbilityUse use) { }

    // Called after an enemy has attacked it or another champion beside it, while that enemy is still standing.
    public virtual void OnAttackedBy(MatchState match, ChampionInPlay self, AttackResult attack, AbilityUse use) { }

    // Damage that enemies take for attacking this champion of the same player, on top of being hit back.
    public virtual int Reflects(ChampionInPlay self, ChampionInPlay attacked) => 0;

    // Damage that its attacks do to champions next to the one that is hit, and whether that is on both sides.
    public virtual int Splash(ChampionInPlay self) => 0;
    public virtual bool SplashesBothSides(ChampionInPlay self) => false;

    // Called when its owner has traded a card for a new one. Number counts the trades of this turn.
    public virtual void OnTraded(MatchState match, ChampionInPlay self, int number, AbilityUse use) { }

    // How many trades of its owner cost no action each turn.
    public virtual int FreeTrades(ChampionInPlay self) => 0;

    // Called when another champion of either player has been defeated. The killer is null unless it was a fight.
    public virtual void OnDefeated(MatchState match, ChampionInPlay self, ChampionInPlay fallen, ChampionInPlay killer, AbilityUse use) { }

    // True when its owner's first support card of the turn costs no action.
    public virtual bool FreeFirstSupport(ChampionInPlay self) => false;

    // Damage that its attacks deal on top of its attack, and the damage each of them does to itself.
    public virtual int AttackDamage(ChampionInPlay self) => 0;
    public virtual int Recoil(ChampionInPlay self) => 0;

    // Damage on top for one particular enemy, no matter which of the two attacked.
    public virtual int DamageAgainst(ChampionInPlay self, ChampionInPlay enemy) => 0;

    // How much less damage every hit does to it, and what is left of the damage when it is hit back after its attack.
    public virtual int Armor(ChampionInPlay self) => 0;
    public virtual int HitBack(ChampionInPlay self, int damage) => damage;

    // The most damage that one hit can do to it.
    public virtual int MostDamage(ChampionInPlay self) => int.MaxValue;

    // How much of the damage that is left over when its attack defeats a champion hits the enemy player.
    public virtual int BurnsThrough(ChampionInPlay self) => 0;

    // A champion that survives a hit of its attack with this much health or less is defeated anyway.
    public virtual int Finishes(ChampionInPlay self) => 0;

    // Health that a champion it has hit loses at the start of every turn from then on.
    public virtual int Poison(ChampionInPlay self) => 0;

    // True when it can attack the enemy player while champions are standing in front of them.
    public virtual bool AttacksPastChampions(ChampionInPlay self) => false;

    // Whether it steps in front of another champion that is attacked, and how much less damage it then takes.
    public virtual bool CanGuard(ChampionInPlay self) => false;
    public virtual int GuardArmor(ChampionInPlay self) => 0;

    // Health it stands up again with when it would be defeated. That works once for each time it is played. 0 for never.
    public virtual int Reboot(ChampionInPlay self) => 0;

    // True when it can keep another champion from being defeated. That works once per match for each player.
    public virtual bool CanSave(ChampionInPlay self) => false;

    // How many times its damage a Perfect Strike deals. Only champions with Edge can make one.
    public virtual int StrikeFactor(ChampionInPlay self) => 2;

    public virtual EffectLook Look => EffectLook.Beam;

    // Something to show on the champion itself. A sign without an icon means nothing.
    public virtual Buff Status(ChampionInPlay self) => default;
}
