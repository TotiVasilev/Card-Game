using System.Linq;
using UnityEngine;

// Another element does its work at the start of each of its owner's turns: fire, water, earth and wind.
[CreateAssetMenu(fileName = "New Elements", menuName = "Cards/Field/Elements")]
public class ElementsField : FieldData {
    [Header("Effect")]
    [Tooltip("Fire: damage to every enemy champion.")]
    public int fire = 2;
    [Tooltip("Water: healing.")]
    public int water = 3;
    [Tooltip("Earth: defense that stays.")]
    public int earth = 2;
    [Tooltip("Wind: cards drawn.")]
    public int wind = 1;
    [Tooltip("Light of fire, water, earth and wind.")]
    public Color[] lights = { new Color(1, .5f, .16f), new Color(.35f, .75f, 1), new Color(.5f, 1, .4f), new Color(.7f, 1, .92f) };

    // The element that acts next. Turns counts how many have acted.
    static int Next(FieldInPlay field) => field.Turns % 4;

    public override void OnTurnStart(MatchState match, FieldInPlay field) {
        if (match.Active != field.Owner) return;
        int element = Next(field);
        field.Turns++;
        var mine = field.Owner.Field.Where(Includes).ToList();
        if (element == 0) match.DealDamage(match.EnemyOf(field.Owner).Field, fire);
        else if (element == 1) foreach (var champion in mine) match.Heal(champion, water);
        else if (element == 2) foreach (var champion in mine) {
            champion.AddBonus(0, earth);
            match.Report(champion, EffectKind.Defense, earth);
        }
        else match.DrawFor(field, wind);
    }

    // The one that has just acted, for its light. Before the first one it is the fire.
    public override Color LightOf(FieldInPlay field) => lights[Mathf.Max(0, field.Turns - 1) % 4];

    // Tells the arena which part of the wheel glows: the one that acts next.
    public override float Heat(FieldInPlay field) => Next(field) / 3f;

    public override string Status(FieldInPlay field) => "Next: " + (Next(field) switch {
        0 => "fire, " + fire + " damage to every enemy",
        1 => "water, heals " + water,
        2 => "earth, +" + earth + " defense",
        _ => "wind, draw " + (wind == 1 ? "a card" : wind + " cards")
    });
}
