using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Takes an item off any champion and gives it back to its owner.
[CreateAssetMenu(fileName = "New Return Item", menuName = "Cards/Support/Return Item")]
public class ReturnItemSupport : SupportData {
    public override SupportTarget Target => SupportTarget.AnyChampion;
    public override bool CanTarget(ChampionInPlay champion) => champion.Equipment.Count > 0;
    public override List<Card> Choices(MatchState match, PlayerState user, ChampionInPlay target) => target.Equipment.ToList();
    public override string Question => "Which item goes back to its owner's hand?";
    public override void Apply(MatchState match, PlayerState user, ChampionInPlay target, Card choice) => match.ReturnItem(target, choice);
    public override string Preview => "Disarmed";
    public override string PreviewOn(ChampionInPlay champion) => "Remove item";
    public override string Requirement => "No champion on the field has an item.";

    public override float Value(MatchState match, PlayerState user, ChampionInPlay target, Card choice) {
        if (target.Card.Owner == user) return 0;
        return target.Attack + target.Health + (((EquipmentData)choice.Data).signature ? 50 : 0);
    }
}
