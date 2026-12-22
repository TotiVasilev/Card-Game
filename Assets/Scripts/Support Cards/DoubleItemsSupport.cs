using System.Linq;
using UnityEngine;

// Doubles what a champion gets from its items, including items it is given later.
[CreateAssetMenu(fileName = "New Double Items", menuName = "Cards/Support/Double Items")]
public class DoubleItemsSupport : SupportData {
    public override bool Stays => true;
    public override bool CanTarget(ChampionInPlay champion) => champion.Equipment.Count > 0 && !champion.ItemsDoubled;
    public override void Apply(MatchState match, PlayerState user, ChampionInPlay target, Card choice) => target.ItemsDoubled = true;
    public override Sign[] Signs(ChampionInPlay champion) => new[] { new Sign("x2", Icon.DoubleItems) };
    public override string Summary => "Items count twice";
    public override string Requirement => "You need a champion with an item to use " + displayName + ".";

    public override float Value(MatchState match, PlayerState user, ChampionInPlay target, Card choice) =>
        target.Equipment.Sum(c => ((EquipmentData)c.Data).attackBonus + ((EquipmentData)c.Data).defenseBonus);
}
