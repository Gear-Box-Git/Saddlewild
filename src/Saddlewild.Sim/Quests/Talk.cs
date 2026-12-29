using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Items;
namespace Saddlewild.Sim.Quests;

/// <summary>True while the fact is at least AtLeast and, if Below is given, less than Below.</summary>
public sealed record When(string Fact, int AtLeast = 1, int? Below = null)
{
    public bool Holds(IFactStore f) { int n = f.Get(Fact); return n >= AtLeast && !(n >= Below); }
    public static bool All(IReadOnlyList<When>? list, IFactStore f)
    {
        if (list is not null) foreach (var w in list) if (!w.Holds(f)) return false;
        return true;
    }
}

/// <summary>Someone to talk to. People are content, not actors: each player sees them where their own story puts them, and nothing about them needs sending.</summary>
/// <param name="Place">The location they belong to.</param>
/// <param name="Offset">Metres east and south of its centre.</param>
/// <param name="Look">Model and outfit, for drawing: "smith" is the look called look.smith.</param>
/// <param name="When">They stand here only while this holds.</param>
/// <param name="Spot">A marked spot to stand at instead of Place and Offset.</param>
public sealed record NpcDef(ContentId Id, string NameKey, string Look, ContentId? Place = null, Vector2 Offset = default, float Yaw = 0, ContentId? Spot = null, IReadOnlyList<When>? When = null) : IContentDef
{
    /// <summary>Where they stand, in metres east and south.</summary>
    public Vector2 At(IContentDb content) => Spot is { } s ? content.Get<World.SpotDef>(s).Centre : content.Get<World.LocationDef>(Place!.Value).Centre + Offset;
    public float Facing(IContentDb content) => Spot is { } s ? content.Get<World.SpotDef>(s).Yaw * MathF.PI / 180 : Yaw;
}

/// <summary>How somebody is drawn: a model, its size, and palette colours to change, by name. The rules never read it.</summary>
/// <param name="Still">A thing to read or look at, which does not turn to face anyone.</param>
public sealed record LookDef(ContentId Id, string Model, float Size = 1, IReadOnlyDictionary<string, string>? Colours = null, bool Still = false) : IContentDef;

/// <summary>Everything one person can say. Nodes marked Open are tried in order when the player walks up, and the first whose conditions hold begins.</summary>
public sealed record TalkDef(ContentId Id, ContentId Npc, IReadOnlyList<TalkNode> Nodes) : IContentDef;
/// <param name="Lines">Text keys, shown one at a time. The hero answers only through choices.</param>
/// <param name="Facts">Become true as soon as this is said, so leaving half-way loses nothing.</param>
/// <param name="Starts">A quest that begins when this is said.</param>
/// <param name="Gives">Handed over the first time this is said, which is when the first of its Facts becomes true.</param>
/// <param name="SetsCube">They set one cube on the hero's weapon.</param>
/// <param name="Sound">Heard as this is said, with the music held back so that it can be.</param>
public sealed record TalkNode(string Name, IReadOnlyList<string> Lines, bool Open = false, IReadOnlyList<When>? When = null, IReadOnlyList<string>? Facts = null,
    ContentId? Starts = null, IReadOnlyList<TalkChoice>? Choices = null, string? Then = null, IReadOnlyList<Gift>? Gives = null, bool SetsCube = false, string? Sound = null);
public sealed record Gift(ContentId Item, int Count);
/// <param name="Go">The node that answers, or null to end the talk.</param>
public sealed record TalkChoice(string TextKey, string? Go = null, IReadOnlyList<When>? When = null);

/// <summary>A person says something. Node is the name in their TalkDef; an empty Node means the talk is over.</summary>
public sealed record TalkTurned(uint Tick, EntityId Hero, ContentId Npc, string Node) : IPersonalEvent;

/// <param name="Node">The node the player was looking at. If the talk has moved on since, the answer is dropped.</param>
/// <param name="Choice">Place in the node's full list of choices, or -1 to go on where there is nothing to choose.</param>
public sealed record AnswerTalk(ContentId Npc, string Node, int Choice) : IHeroCommand;

/// <summary>Where a hero is in a talk.</summary>
public readonly record struct TalkPlace(NpcDef? Npc, TalkNode? Node) { public bool Going => Npc is not null; }

/// <summary>Runs conversations for the host. A choice counts only if it is on offer to that player at that moment.</summary>
public sealed class TalkSystem(IContentDb content)
{
    public const float Reach = 3.5f, Leave = 7;
    readonly IReadOnlyList<NpcDef> _people = content.All<NpcDef>();
    readonly Dictionary<ContentId, TalkDef> _talks = content.All<TalkDef>().ToDictionary(t => t.Npc);

    public static TalkNode? Find(IContentDb content, ContentId npc, string node)
    {
        foreach (var t in content.All<TalkDef>()) if (t.Npc == npc) foreach (var n in t.Nodes) if (n.Name == node) return n;
        return null;
    }
    /// <summary>Where someone stands, on the ground.</summary>
    public static Vector3 PlaceOf(SimContext ctx, NpcDef n)
    {
        var c = n.At(ctx.Content);
        return ctx.World is World.VoxelWorld land ? land.StandingAt(c.X, c.Y) : new(c.X, 0, c.Y);
    }
    /// <summary>The nearest person this hero could talk to now, for the prompt and for the button.</summary>
    public NpcDef? Near(SimContext ctx, Hero h)
    {
        if (!h.Alive || h.Riding is not null && Angles.Flat(h.Velocity).Length() > 5) return null;       // from the saddle too, but not at a gallop
        NpcDef? best = null; float gap = Reach;
        foreach (var n in _people)
        {
            var c = n.At(ctx.Content); float d = Vector2.Distance(c, new(h.Feet.X, h.Feet.Z));
            if (d < gap && _talks.ContainsKey(n.Id) && When.All(n.When, h.Facts)) { best = n; gap = d; }
        }
        return best;
    }

    public void Step(SimContext ctx, Hero h)
    {
        if (h.Talk.Npc is { } with)
        {
            var c = with.At(ctx.Content);
            if (!h.Alive || Vector2.Distance(c, new(h.Feet.X, h.Feet.Z)) > Leave) End(ctx, h);
        }
        if (!h.Interact || h.Talk.Going || Near(ctx, h) is not { } n) return;
        h.Interact = false; h.Facts.Add("talked." + n.Id.Value, 1);
        foreach (var node in _talks[n.Id].Nodes) if (node.Open && When.All(node.When, h.Facts)) { Say(ctx, h, n, node); return; }
    }

    /// <summary>The choices on offer to this hero, in order.</summary>
    public static IEnumerable<TalkChoice> Choices(TalkNode node, IFactStore f) => (node.Choices ?? []).Where(c => When.All(c.When, f));

    public void Answer(SimContext ctx, Hero h, AnswerTalk said)
    {
        var (npc, node, choice) = said;
        if (h.Talk is not { Npc: { } n, Node: { } at } || n.Id != npc || at.Name != node) return;
        string? to = at.Then;
        if (Choices(at, h.Facts).Any())
        {
            if (choice < 0 || choice >= at.Choices!.Count || !When.All(at.Choices[choice].When, h.Facts)) return;
            to = at.Choices[choice].Go;
        }
        if (to is not null && _talks[n.Id].Nodes.FirstOrDefault(x => x.Name == to) is { } next) Say(ctx, h, n, next); else End(ctx, h);
    }

    static void Say(SimContext ctx, Hero h, NpcDef n, TalkNode node)
    {
        bool first = node.Facts is { Count: > 0 } f0 && !h.Facts.Has(f0[0]);
        h.Talk = new(n, node); if (node.Facts is not null) foreach (string f in node.Facts) if (!h.Facts.Has(f)) h.Facts.Add(f, 1);
        if (node.Starts is { } q && !h.Facts.Has(Facts.Started(q))) h.Facts.Add(Facts.Started(q), 1);
        if (first && node.Gives is { } gifts) foreach (var g in gifts) LootSystem.Give(ctx, h, g.Item, g.Count, PlaceOf(ctx, n) + Vector3.UnitY);
        if (node.SetsCube) SetCube(h);
        ctx.Events.Add(new TalkTurned(ctx.Tick, h.Id, n.Id, node.Name));
    }
    /// <summary>One cube on the far end of the weapon in hand: the hero's own if they have any, or one of the smith's.</summary>
    static void SetCube(Hero h)
    {
        if (h.Items is not { } mine || mine.Worn(Slots.Weapon) is not { } weapon || mine.ShapeOf(weapon) is not { } shape) return;
        var stuff = CubeMaterial.Copper; if (mine.Count(ItemIds.Cubes[stuff]) == 0) { foreach (var (m, id) in ItemIds.Cubes) if (mine.Count(id) > 0) stuff = m; }
        if (mine.Count(ItemIds.Cubes[stuff]) == 0) mine.Add(ItemIds.Cubes[stuff], 1);
        foreach (var c in shape.Cells.SelectMany(c => Cell.Sides, (c, side) => c + side).Distinct().OrderByDescending(c => c.X * c.X + c.Y * c.Y + c.Z * c.Z).ThenBy(c => c.X).ThenBy(c => c.Y).ThenBy(c => c.Z))
            if (mine.Do(new PlaceCube(weapon.Uid, new((sbyte)c.X, (sbyte)c.Y, (sbyte)c.Z, stuff))) is null) { HeroStats.Refresh(h); return; }
    }
    public static void End(SimContext ctx, Hero h)
    {
        if (h.Talk.Npc is not { } n) return;
        h.Talk = default; ctx.Events.Add(new TalkTurned(ctx.Tick, h.Id, n.Id, ""));
    }
}
