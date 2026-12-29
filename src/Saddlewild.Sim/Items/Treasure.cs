using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.World;
namespace Saddlewild.Sim.Items;

/// <summary>A chest standing in the world. Every player opens it once, for loot of their own, so nobody can empty it for a friend.</summary>
/// <param name="Place">The location it belongs to, which also sets how good its gear can be.</param>
/// <param name="Offset">Metres east and south of its centre.</param>
public sealed record TreasureDef(ContentId Id, ContentId Place, Vector2 Offset, float Yaw, ContentId Loot) : IContentDef
{
    /// <summary>The fact that says a hero has had this one.</summary>
    public string Fact => "opened." + Id.Value;
}
public sealed record TreasureOpened(uint Tick, EntityId Hero, ContentId Treasure, Vector3 At) : IPersonalEvent;

/// <summary>Chests are content, not actors: whether one is open is a fact about each hero, saved and sent with the rest.</summary>
public sealed class TreasureSystem(IContentDb content) : ISimSystem
{
    public const float Reach = 2.4f;
    public IReadOnlyList<TreasureDef> All { get; } = content.All<TreasureDef>();

    public static Vector3 PlaceOf(SimContext ctx, TreasureDef t)
    {
        var c = ctx.Content.Get<LocationDef>(t.Place).Centre + t.Offset;
        return new(c.X, (ctx.World as VoxelWorld)?.GroundAt(c.X, c.Y) ?? 0, c.Y);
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
            h.Interact = false; h.Facts.Add(t.Fact, 1); var at = PlaceOf(ctx, t); ctx.Events.Add(new TreasureOpened(ctx.Tick, h.Id, t.Id, at));
            var place = ctx.Content.Get<LocationDef>(t.Place); LootSystem.GiveTable(ctx, h, t.Loot, Math.Clamp(h.Level, place.MinLevel, place.MaxLevel), at + new Vector3(0, 0.6f, 0));
        }
    }
}
