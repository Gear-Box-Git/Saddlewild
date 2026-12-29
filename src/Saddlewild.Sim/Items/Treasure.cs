using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.World;
namespace Saddlewild.Sim.Items;

/// <summary>A chest standing in the world. Every player opens it once, for loot of their own, so nobody can empty it for a friend.</summary>
/// <param name="Place">The location it belongs to, which also sets how good its gear can be.</param>
/// <param name="Offset">Metres east and south of its centre.</param>
/// <param name="Yaw">Where the front faces, in radians: 0 is north, and a quarter turn is west.</param>
/// <param name="Spot">A spot to stand on, which then gives the place, offset and yaw.</param>
/// <param name="Needs">A fact without which it stays shut, such as a guardian beaten.</param>
public sealed record TreasureDef(ContentId Id, ContentId Loot, ContentId Place = default, Vector2 Offset = default, float Yaw = 0, ContentId? Spot = null, string? Needs = null) : IContentDef
{
    /// <summary>The fact that says a hero has had this one.</summary>
    public string Fact => "opened." + Id.Value;
}
public sealed record TreasureOpened(uint Tick, EntityId Hero, ContentId Treasure, Vector3 At) : IPersonalEvent;

/// <summary>Chests are content, not actors: whether one is open is a fact about each hero, saved and sent with the rest.</summary>
public sealed class TreasureSystem(IContentDb content) : ISimSystem
{
    public const float Reach = 2.4f;
    /// <summary>Every chest, with those on a spot already placed there.</summary>
    public IReadOnlyList<TreasureDef> All { get; } = [.. content.All<TreasureDef>().Select(t => Placed(content, t))];

    static TreasureDef Placed(IContentDb content, TreasureDef t)
    {
        if (t.Spot is not { } id) return t;
        var s = content.Get<SpotDef>(id); return t with { Place = s.Location, Offset = s.Centre - content.Get<LocationDef>(s.Location).Centre, Yaw = s.Yaw * MathF.PI / 180 };
    }

    readonly Dictionary<ContentId, Vector3> _stands = [];
    /// <summary>Where a chest stands: on the ground, or on whatever has been built there, such as a ledge.</summary>
    public Vector3 PlaceOf(SimContext ctx, TreasureDef t)
    {
        if (_stands.TryGetValue(t.Id, out var at)) return at;
        var c = ctx.Content.Get<LocationDef>(t.Place).Centre + t.Offset; at = new(c.X, 0, c.Y); if (ctx.World is not VoxelWorld land) return at;
        at.Y = land.GroundAt(c.X, c.Y); for (int up = 0; up < 40 && land.Overlaps(at + new Vector3(0, 0.05f, 0), 0.3f, 0.9f); up++) at.Y += SimConst.CubeSize;
        return _stands[t.Id] = at;
    }
    /// <summary>The closed chest this hero could open now, for the prompt and for the button.</summary>
    public TreasureDef? Near(SimContext ctx, Hero h)
    {
        if (!h.Alive || h.Riding is not null) return null;
        TreasureDef? best = null; float gap = Reach;
        foreach (var t in All)
        {
            var c = ctx.Content.Get<LocationDef>(t.Place).Centre + t.Offset; if (Vector2.Distance(c, new(h.Feet.X, h.Feet.Z)) >= gap || h.Facts.Has(t.Fact)) continue;
            float d = Vector3.Distance(PlaceOf(ctx, t), h.Feet); if (d < gap) { best = t; gap = d; }
        }
        return best;
    }

    public void Step(SimContext ctx)
    {
        for (int i = 0; i < ctx.Actors.Count; i++)
        {
            if (ctx.Actors[i] is not Hero { Interact: true } h || Near(ctx, h) is not { } t) continue;
            h.Interact = false; if (t.Needs is { } fact && !h.Facts.Has(fact)) { ctx.Events.Add(new Refused(ctx.Tick, h.Id, "beat its guardian first")); continue; }
            h.Facts.Add(t.Fact, 1); var at = PlaceOf(ctx, t); ctx.Events.Add(new TreasureOpened(ctx.Tick, h.Id, t.Id, at));
            var place = ctx.Content.Get<LocationDef>(t.Place); LootSystem.GiveTable(ctx, h, t.Loot, Math.Clamp(h.Level, place.MinLevel, place.MaxLevel), at + new Vector3(0, 0.6f, 0));
        }
    }
}
