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

    // Called when the card is played.
    public virtual void OnPlayed(MatchState match, FieldInPlay field) { }

    // Called at the start of every turn, for both players' field cards. Active is the player whose turn it is.
    public virtual void OnTurnStart(MatchState match, FieldInPlay field) { }

    // What it is doing right now, for the details panel.
    public virtual string Status(FieldInPlay field) => "";

    public override float Value(MatchState match, PlayerState user, ChampionInPlay target, Card choice) => user.FieldCard == null ? 1 : 0;
}
