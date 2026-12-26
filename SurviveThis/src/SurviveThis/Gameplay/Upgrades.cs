using Microsoft.Xna.Framework;

namespace SurviveThis;

public sealed class Passive(string name, string desc, Color color, Action<Player> apply)
{
    public const int MaxLevel = 5;
    public string Name { get; } = name;
    public string Desc { get; } = desc;
    public Color Color { get; } = color;
    public Action<Player> Apply { get; } = apply;

    public static readonly Passive[] All =
    [
        new("Ember Heart", "+12% damage", new Color(255, 120, 60), p => p.Might += 0.12f),
        new("Quickened Flame", "Weapons recharge 7% faster", new Color(255, 220, 90), p => p.Cooldown *= 0.93f),
        new("Swift Boots", "+8% movement speed", new Color(120, 220, 255), p => p.SpeedMul += 0.08f),
        new("Hardy Heart", "+20 max health and heal 20", new Color(255, 90, 110), p => { p.MaxHp += 20; p.Hp = Math.Min(p.MaxHp, p.Hp + 20); }),
        new("Lodestone", "+30% pickup range", new Color(170, 150, 255), p => p.Pickup += 0.30f),
        new("Scholar's Lens", "+10% experience gained", new Color(120, 255, 170), p => p.XpGain += 0.10f),
        new("Mending Moss", "Regenerate 0.6 health per second", new Color(110, 220, 120), p => p.Regen += 0.6f),
        new("Wide Lantern", "+10% weapon area and reach", new Color(255, 190, 120), p => p.Area += 0.10f),
    ];
}

public sealed record Choice(string Title, string Tag, string Desc, Color Color, Action<World> Apply);

public static class Upgrades
{
    public static readonly Func<Weapon>[] WeaponFactories =
    [
        () => new EmberBolt(), () => new WispOrbit(), () => new ThornSweep(),
        () => new FrostPulse(), () => new ChainLightning(), () => new Hearthfire(),
    ];

    public static List<Choice> StartingChoices()
    {
        var list = new List<Choice>();
        foreach (var make in new Func<Weapon>[] { () => new EmberBolt(), () => new WispOrbit(), () => new ThornSweep() })
            list.Add(NewWeaponChoice(make));
        return list;
    }

    private static Choice NewWeaponChoice(Func<Weapon> make)
    {
        var sample = make();
        return new Choice(sample.Name, "NEW WEAPON", sample.Blurb, sample.Accent, w => w.P.Weapons.Add(make()));
    }

    public static List<Choice> Roll(World world, int count)
    {
        var p = world.P;
        var pool = new List<Choice>();

        foreach (var weapon in p.Weapons)
        {
            if (weapon.Level >= Weapon.MaxLevel) continue;
            var wpn = weapon;
            int next = wpn.Level + 1;
            pool.Add(new Choice(wpn.Name, $"LEVEL {next}", wpn.LevelNote(next), wpn.Accent, _ => wpn.Level++));
        }

        if (p.Weapons.Count < Player.MaxWeapons)
        {
            foreach (var make in WeaponFactories)
            {
                var type = make().GetType();
                if (p.Weapons.All(x => x.GetType() != type)) pool.Add(NewWeaponChoice(make));
            }
        }

        foreach (var passive in Passive.All)
        {
            p.Passives.TryGetValue(passive, out int lvl);
            if (lvl >= Passive.MaxLevel) continue;
            if (lvl == 0 && p.Passives.Count >= Player.MaxPassives) continue;
            var ps = passive;
            pool.Add(new Choice(ps.Name, lvl == 0 ? "NEW CHARM" : $"CHARM LEVEL {lvl + 1}", ps.Desc, ps.Color, w =>
            {
                w.P.Passives[ps] = lvl + 1;
                ps.Apply(w.P);
            }));
        }

        Rand.Shuffle(pool);
        var picks = pool.Take(count).ToList();
        while (picks.Count < count)
        {
            picks.Add(new Choice("Hearty Feast", "BOON", "Restore 40% of your health", new Color(255, 140, 120),
                w => w.P.Hp = Math.Min(w.P.MaxHp, w.P.Hp + w.P.MaxHp * 0.4f)));
        }
        return picks;
    }
}
