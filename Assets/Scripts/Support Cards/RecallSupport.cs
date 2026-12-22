using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Takes a champion from your discard pile back into your hand.
[CreateAssetMenu(fileName = "New Recall", menuName = "Cards/Support/Recall Champion")]
public class RecallSupport : SupportData {
    public override SupportTarget Target => SupportTarget.None;
    public override bool CanUse(MatchState match, PlayerState user) => user.Discard.Exists(c => c.Data is ChampionData);
    public override List<Card> Choices(MatchState match, PlayerState user, ChampionInPlay target) =>
        user.Discard.Where(c => c.Data is ChampionData).ToList();
    public override string Question => "Which champion returns to your hand?";

    public override void Apply(MatchState match, PlayerState user, ChampionInPlay target, Card choice) {
        user.Discard.Remove(choice);
        user.Hand.Add(choice);
    }

    public override string Requirement => "There is no champion in your discard pile.";

    public override float Value(MatchState match, PlayerState user, ChampionInPlay target, Card choice) {
        var form = ((ChampionData)choice.Data).baseForm;
        return form.attack + form.defense;
    }
}
