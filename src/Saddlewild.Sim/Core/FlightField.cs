using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
namespace Saddlewild.Sim.Core;

/// <summary>Fernreach set up to fly over: a rider on a Hushwing at Hushwing Roost, with a pack to dive on.</summary>
public static class FlightField
{
    public const float RoostX = -930, RoostZ = 420;

    /// <summary>The wild owls of Hushwing Roost and the moonmoths round it.</summary>
    public static void Place(SimWorld w)
    {
        w.AddWild("mount.hushwing", RoostX + 8, RoostZ - 6, 10); w.AddWild("mount.hushwing", RoostX - 9, RoostZ + 7, 9);
        foreach (var (x, z) in new[] { (12f, 9f), (-12f, -7f), (2f, -13f), (-5f, 14f), (22f, -4f) }) w.AddForage("forage.moonmoth", RoostX + x, RoostZ + z);
    }

    public static (SimWorld World, Hero Hero, Mount Mount) Create(uint seed = FirstField.Seed, HeroClass kind = HeroClass.Warden)
    {
        var w = new SimWorld(seed); var h = w.AddHero(kind, 10, w.OnGround(RoostX, RoostZ)); FirstField.Gift(h); Place(w);
        var m = w.AddMount("mount.hushwing", h, w.OnGround(RoostX + 2, RoostZ), "tuning.ride.hushwing"); w.AddPack(RoostX + 10, RoostZ + 88, 10, "enemy.snapper", "enemy.snapper", "enemy.snapper", "enemy.snapper_bruiser"); return (w, h, m);
    }
}

/// <summary>Flies a Hushwing by the buttons alone: up on its wingbeats, along to a place, then a Talon Drop on whoever is there.</summary>
public sealed class FlightBot(SimWorld world, Hero hero)
{
    public Vector3 Goal = new(FlightField.RoostX + 10, 0, FlightField.RoostZ + 88); public float CameraYaw { get; private set; } = MathF.PI;
    int _tick;

    public InputFrame Next()
    {
        _tick++; Buttons b = 0; var to = Angles.Flat(Goal - hero.Feet); foreach (var a in world.Context.Actors) if (a is Enemy { Alive: true } e && Vector3.Distance(e.Feet, hero.Feet) < 40) { to = Angles.Flat(e.Feet - hero.Feet); break; }
        float far = to.Length(); var way = far > 2 ? Vector3.Normalize(to) : Vector3.Zero; CameraYaw = Angles.Of(way);
        if (hero.Riding is not { } m) { if (_tick % 40 == 0) b = Buttons.Whistle; return new(world.Context.Tick, b, default, CameraYaw, 0); }
        if (_tick % 4 < 2)
        {
            if (far < 12 && !m.Grounded || far < 5) b = Buttons.Dodge; else if (m.Wingbeats > 0 && m.Velocity.Y < 0.5f && (m.Grounded || far > 45) && !m.Charging) b = Buttons.Jump;
        }
        return new(world.Context.Tick, b, new(way.X, way.Z), CameraYaw, 0);
    }
}
