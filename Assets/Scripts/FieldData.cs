using UnityEngine;

// Common base for field cards. A player has one at a time, and it changes the look of that player's half of the table.
public abstract class FieldData : SupportData {
    [Header("Arena")]
    [Tooltip("Animates the artwork on this player's half of the table.")]
    public Material arenaMaterial;

    public override bool IsField => true;
    public override SupportTarget Target => SupportTarget.None;
    public override void Apply(MatchState match, PlayerState user, ChampionInPlay target, Card choice) { }

    // Attack that a champion on the field has only because of this card.
    public virtual int AttackBonus(FieldInPlay field, ChampionInPlay champion) => 0;

    // The same for defense. A champion that loses it again is never defeated by that.
    public virtual int DefenseBonus(FieldInPlay field, ChampionInPlay champion) => 0;

    // Damage that an attack of this champion does on top. FieldInPlay.UsesThisTurn counts the attacks that had it.
    public virtual int AttackDamage(FieldInPlay field, ChampionInPlay attacker) => 0;

    // Damage on top for every attack of both players, but not for hitting back.
    public virtual int EveryAttackDamage => 0;

    // How much less damage every hit does to a champion of its owner.
    public virtual int Armor(FieldInPlay field, ChampionInPlay champion) => 0;

    // Called when its owner has played a champion or troop.
    public virtual void OnDeployed(MatchState match, FieldInPlay field, ChampionInPlay champion, AbilityUse use) { }

    // Called when a champion of its owner has evolved.
    public virtual void OnEvolved(MatchState match, FieldInPlay field, ChampionInPlay champion, AbilityUse use) { }

    // Damage that both champions take on top in every fight, no matter whose they are.
    public virtual int FightDamage => 0;

    // Called when the card is played.
    public virtual void OnPlayed(MatchState match, FieldInPlay field) { }

    // Called at the start of every turn, for both players' field cards. Active is the player whose turn it is.
    public virtual void OnTurnStart(MatchState match, FieldInPlay field) { }

    // Called when a champion of either player has been defeated. The killer is null unless it was a fight.
    public virtual void OnDefeated(MatchState match, FieldInPlay field, ChampionInPlay fallen, ChampionInPlay killer, AbilityUse use) { }

    // True for champions this card works for: those of its own faction, or all of them when it has none.
    protected bool Includes(ChampionInPlay champion) => string.IsNullOrEmpty(faction) || champion.Data.faction == faction;

    // Color of the light when it does something. Cards with changing effects can change it as well.
    public virtual Color LightOf(FieldInPlay field) => light;

    // What it is doing right now, for the details panel.
    public virtual string Status(FieldInPlay field) => "";

    // A number to show on the card, such as the turns until something happens. Null for none.
    public virtual string Counter(FieldInPlay field) => null;

    // How far the arena has heated up, from 0 to 1. Only some arenas change with it.
    public virtual float Heat(FieldInPlay field) => 0;

    public virtual EffectLook Look => EffectLook.Beam;

    public override float Value(MatchState match, PlayerState user, ChampionInPlay target, Card choice) => user.FieldCard == null ? 1 : 0;
}
