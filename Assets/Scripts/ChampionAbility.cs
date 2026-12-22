using UnityEngine;

// Common base for what a champion does while it is on the board. Each kind is a small class in the
// "Champion Abilities" folder. Numbers come in threes: base form, signature form and final form. What the card
// says about it is the effect text of each form.
public abstract class ChampionAbility : ScriptableObject {
    public string displayName = "New Ability";

    // Attack that another champion of the same player has only because of this one.
    public virtual int AttackBonus(ChampionInPlay self, ChampionInPlay other) => 0;

    // Called when the champion is played, with -1 as the level before, and when it evolves.
    public virtual void OnGrown(MatchState match, ChampionInPlay self, int levelBefore, AbilityUse use) { }

    // Called at the start of its owner's turn.
    public virtual void OnTurnStart(MatchState match, ChampionInPlay self, AbilityUse use) { }

    // Called after its owner has used a support card. Field cards don't count.
    public virtual void OnSupportPlayed(MatchState match, ChampionInPlay self, bool firstThisTurn, AbilityUse use) { }

    // Called when another champion of either player has been defeated. The killer is null unless it was a fight.
    public virtual void OnDefeated(MatchState match, ChampionInPlay self, ChampionInPlay fallen, ChampionInPlay killer, AbilityUse use) { }

    // True when its owner's first support card of the turn costs no action.
    public virtual bool FreeFirstSupport(ChampionInPlay self) => false;

    // Whether it steps in front of another champion that is attacked, and how much less damage it then takes.
    public virtual bool CanGuard(ChampionInPlay self) => false;
    public virtual int GuardArmor(ChampionInPlay self) => 0;

    // True when it can keep another champion from being defeated. That works once per match for each player.
    public virtual bool CanSave(ChampionInPlay self) => false;

    // Something to show on the champion itself. A sign without an icon means nothing.
    public virtual Buff Status(ChampionInPlay self) => default;
}
