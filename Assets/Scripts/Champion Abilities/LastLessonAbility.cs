using System.Linq;
using UnityEngine;

// Gives Edge to others of its faction at the start of its owner's turn. Those who are closest to a Perfect Strike go first.
[CreateAssetMenu(menuName = "Cards/Abilities/The Last Lesson")]
public class LastLessonAbility : ChampionAbility {
    [Tooltip("How many others get it, for the base, signature and final form.")]
    public int[] students = { 1, 2, 3 };
    [Tooltip("Edge for each of them.")]
    public int edge = 1;

    public override void OnTurnStart(MatchState match, ChampionInPlay self, AbilityUse use) {
        var chosen = self.Card.Owner.Field.Where(c => c != self && c.Data.usesEdge && c.Data.faction == self.Data.faction && !c.CanStrike)
            .OrderByDescending(c => c.Ready).ThenByDescending(c => c.Edge).ThenByDescending(c => c.Attack).ThenBy(c => c.Card.Slot)
            .Take(students[self.Level]).ToList();
        foreach (var student in chosen) match.Sharpen(student, edge);
    }
}
