using UnityEngine;

public enum Icon { None, Attack, Defense, Health, Defeated, Ward, Frozen, ExtraAttack, DoubleItems, ReturnItem, Protected, Victory, Guard, Draw, Poison, Chill }

// A short text with a picture behind it, such as "+4" and crossed swords. Either can be left out.
public readonly struct Sign {
    public readonly string Text;
    public readonly Icon Icon;
    public Sign(string text, Icon icon = Icon.None) { Text = text; Icon = icon; }

    public static readonly Sign[] None = new Sign[0];

    // What a hit would do to a champion.
    public static Sign[] ForDamage(ChampionInPlay champion, int damage) =>
        damage <= 0 ? None
        : champion.Warded ? new[] { new Sign("", Icon.Ward) }
        : damage >= champion.Health ? new[] { new Sign("-" + damage), new Sign("", Icon.Defeated) }
        : new[] { new Sign("-" + damage) };
}

// The pictures for every Icon. There is one asset, "Icons" in the Resources folder, where they can be replaced.
[CreateAssetMenu(fileName = "Icons", menuName = "Cards/Icons")]
public class Icons : ScriptableObject {
    public Sprite attack, defense, health, defeated, ward, frozen, extraAttack, doubleItems, returnItem, locked, victory, guard, draw, poison, chill;

    static Icons loaded;

    public static Sprite Of(Icon icon) {
        if (!loaded) loaded = Resources.Load<Icons>("Icons");
        return icon switch {
            Icon.Attack => loaded.attack,
            Icon.Defense => loaded.defense,
            Icon.Health => loaded.health,
            Icon.Defeated => loaded.defeated,
            Icon.Ward => loaded.ward,
            Icon.Frozen => loaded.frozen,
            Icon.ExtraAttack => loaded.extraAttack,
            Icon.DoubleItems => loaded.doubleItems,
            Icon.ReturnItem => loaded.returnItem,
            Icon.Protected => loaded.locked,
            Icon.Victory => loaded.victory,
            Icon.Guard => loaded.guard,
            Icon.Draw => loaded.draw,
            Icon.Poison => loaded.poison,
            Icon.Chill => loaded.chill,
            _ => null
        };
    }
}
