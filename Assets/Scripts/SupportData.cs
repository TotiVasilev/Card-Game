using UnityEngine;

// Common base for support cards. Each kind of effect is a small class based on this one, such as StatBoostSupport.
// Cards with the same kind of effect are assets of the same class with different numbers.
public abstract class SupportData : CardData {
    [Header("Card Identity")]
    public string displayName = "New Support";
    public string faction;
    [Tooltip("Field cards go in the field slot beside the champions instead of the support row.")]
    public bool isField;
    [Header("Card Artwork")]
    public Sprite artwork;
    public Sprite border;
    public Sprite nameplate;
    public Sprite factionEmblem;
    public Sprite effectPanel;
    [Header("Displayed Text")]
    [TextArea(3, 8)] public string effectDescription;
    [TextArea(2, 5)] public string flavorText;

    public override string CardName => displayName;

    // Which of its owner's champions the card can be used on. Without a possible champion it can't be played.
    public virtual bool CanTarget(ChampionInPlay champion) => true;

    // What happens when the card is played on a champion.
    public abstract void Apply(MatchState match, ChampionInPlay target);

    // A few words shown on the champion while choosing.
    public abstract string Preview { get; }
}
