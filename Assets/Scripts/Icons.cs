using UnityEngine;

public enum Icon { None, Attack, Defense, Health, Defeated, Ward, Frozen, ExtraAttack, DoubleItems, ReturnItem, Protected, Victory, Guard, Draw, Poison, Chill, Charge, Barrier, Reboot, Both, Dread, Edge, Illusion }

// A short text with a picture behind it, such as "+4" and crossed swords. Either can be left out.
public readonly struct Sign {
    public readonly string Text;
    public readonly Icon Icon;
    public Sign(string text, Icon icon = Icon.None) { Text = text; Icon = icon; }

    public static readonly Sign[] None = new Sign[0];

    // What a hit would do to a champion.
    public static Sign[] ForDamage(ChampionInPlay champion, int damage) =>
        damage <= 0 ? None
        : damage <= champion.Shield ? new[] { new Sign("0", Icon.Barrier) }
        : champion.Warded ? new[] { new Sign("", Icon.Ward) }
        : champion.FallsTo(damage) ? new[] { new Sign("-" + (damage - champion.Shield)), new Sign("", Icon.Defeated) }
        : damage - champion.Shield >= champion.Health ? new[] { new Sign("-" + (damage - champion.Shield)), new Sign("", Icon.Reboot) }
        : new[] { new Sign("-" + (damage - champion.Shield)) };
}

// The pictures for every Icon. There is one asset, "Icons" in the Resources folder, where they can be replaced.
[CreateAssetMenu(fileName = "Icons", menuName = "Cards/Icons")]
public class Icons : ScriptableObject {
    public Sprite attack, defense, health, defeated, ward, frozen, extraAttack, doubleItems, returnItem, locked, victory, guard, draw, poison, chill, charge, barrier, reboot, both, dread, edge, illusion;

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
            Icon.Charge => loaded.charge,
            Icon.Barrier => loaded.barrier,
            Icon.Reboot => loaded.reboot,
            Icon.Both => loaded.both,
            Icon.Dread => loaded.dread,
            Icon.Edge => loaded.edge,
            Icon.Illusion => loaded.illusion,
            _ => null
        };
    }
}
