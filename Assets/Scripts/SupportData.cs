using System.Collections.Generic;
using UnityEngine;

public enum SupportTarget { None, OwnChampion, EnemyChampion, AnyChampion }

// Common base for support cards. Each kind of effect is a small class in the "Support Cards" folder.
// Cards with the same kind of effect are assets of the same class with different numbers.
public abstract class SupportData : CardData {
    [Header("Card Identity")]
    public string displayName = "New Support";
    public string faction;
    [Header("Card Artwork")]
    public Sprite artwork;
    public Sprite border;
    public Sprite nameplate;
    public Sprite factionEmblem;
    public Sprite effectPanel;
    [Tooltip("Color of the light when the card takes effect.")]
    public Color light = new Color(.5f, 1, .6f);
    [Header("Displayed Text")]
    [TextArea(3, 8)] public string effectDescription;
    [TextArea(2, 5)] public string flavorText;

    public override string CardName => displayName;
    public virtual bool IsField => false;

    // What the player has to point at.
    public virtual SupportTarget Target => SupportTarget.OwnChampion;
    public virtual bool CanTarget(ChampionInPlay champion) => true;

    // True for cards that stay in the support row with their champion. The others are discarded after use.
    public virtual bool Stays => false;

    // True for discarded cards whose effect is still felt until the end of the champion's next own turn.
    public virtual bool Lingers => false;
    public virtual bool StillAffects(ChampionInPlay champion) => true;

    // For cards with a condition that has nothing to do with a target.
    public virtual bool CanUse(MatchState match, PlayerState user) => true;

    // Cards the player picks one of, such as the items of a champion. Empty when there is nothing to pick.
    public virtual List<Card> Choices(MatchState match, PlayerState user, ChampionInPlay target) => new List<Card>();
    public virtual string Question => "Choose a card";

    public abstract void Apply(MatchState match, PlayerState user, ChampionInPlay target, Card choice);

    // What it does to a champion, shown while aiming and when it takes effect.
    public virtual Sign[] Signs(ChampionInPlay champion) => Sign.None;

    // The same in a few words, for cards that stay with a champion or linger on it.
    public virtual string Summary => "";

    // Why the card can't be used at all right now.
    public virtual string Requirement =>
        Target == SupportTarget.EnemyChampion ? "The opponent has no champion to use " + displayName + " on."
        : "You need a champion on the board to use " + displayName + ".";

    // How much the computer opponent likes this use. It never does anything worth 0.
    public virtual float Value(MatchState match, PlayerState user, ChampionInPlay target, Card choice) =>
        1 + (target != null ? target.Attack + target.Health : 0);
}
