using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.World;
using Spot = System.Numerics.Vector2;

namespace Saddlewild.Game.Ui;

/// <summary>What the map needs to know of the world being played. Spots are in metres, east and south.</summary>
/// <param name="Yaw">Which way the hero faces, in radians.</param>
/// <param name="Goal">Where the quest that is followed leads, and its name.</param>
/// <param name="Found">Whether the hero has been to a place.</param>
public sealed record MapFacts(ReachGenerator Reach, uint Seed, Spot Hero, float Yaw, IReadOnlyList<(string Name, Spot At)> Friends, (string Name, Spot At)? Goal, IReadOnlyList<LocationDef> Places, IReadOnlyList<Saddlewild.Sim.Mounts.BreedDef> Breeds, Func<LocationDef, bool> Found);

/// <summary>The Reach as a small model. First the regions, with their levels and the mount to bring; then the places in the one you choose.</summary>
public sealed partial class MapScreen : Screen
{
    static Region? _inside; static string _last = "";
    MapFacts _facts = null!; MiniatureView? _land; IReadOnlyList<RegionFace> _regions = []; Region _here; readonly List<(Control What, Spot At, float Lift, Vector2 Hold)> _pins = []; readonly List<(Card Card, RegionFace Face)> _cards = []; Control _over = null!, _wait = null!; VBoxContainer? _said;
    static float Big => MathF.Max(1, UiKit.Scale); static float Side => 400 * Big;

    public override void Build()
    {
        var sky = new Gradient { Offsets = [0, 1], Colors = [new("c9ebea"), new("a9d8e2")] }; var back = new TextureRect { Texture = new GradientTexture2D { Gradient = sky, FillFrom = new(0, 0), FillTo = new(0, 1), Width = 4, Height = 256 }, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize }; back.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(back);
        _facts = Book.Map; _regions = Miniature.Regions(_facts.Places); _here = Nearest(_facts.Hero);
        AddChild(_wait = UiKit.Title("Unrolling the map…", 34, true)); _wait.At(44, Size.Y / 2); _over = new() { MouseFilter = MouseFilterEnum.Ignore }; _over.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(_over);
        AddChild(UiKit.Title(Book.Text("map.title"), 56, true).At(44, 30)); if (MiniatureView.Prepare(_facts.Reach, _facts.Seed).IsCompletedSuccessfully) Begin();
    }
    Region Nearest(Spot at) => _facts.Places.Count == 0 ? Region.MarrowFord : _facts.Places.MinBy(p => Spot.DistanceSquared(p.Centre, at))!.Region;

    public override void _Process(double step)
    {
        if (_land is null) { var t = MiniatureView.Prepare(_facts.Reach, _facts.Seed); if (t.IsFaulted) throw t.Exception!; if (t.IsCompletedSuccessfully) { Card.Quiet = true; Begin(); Card.Quiet = false; } return; }
        if (_land.Step((float)step)) Settle();
    }
    void Begin()
    {
        _wait.Visible = false; bool Known(LocationDef p) => p.Kind is LocationKind.Town or LocationKind.Dungeon || _facts.Found(p);
        AddChild(_land = new(MiniatureView.Prepare(_facts.Reach, _facts.Seed).Result, _facts.Places.Where(Known))); MoveChild(_land, 1); _land.Position = new(0, 0); _land.Size = Size; Fill(true);
    }

    void Fill(bool now)
    {
        foreach (var c in _over.GetChildren()) { _over.RemoveChild(c); c.QueueFree(); } _pins.Clear(); _cards.Clear(); _said = null;
        if (_inside is { } r && _regions.FirstOrDefault(f => f.Region == r) is { } face) Places(face, now); else { _inside = null; Whole(now); }
        Settle();
    }

    // ---- All the regions ----

    void Whole(bool now)
    {
        _land!.Look(new(-40, 130), 4300, now); Card? first = null; People();
        foreach (var f in _regions)
        {
            bool here = f.Region == _here; var c = new Card(new(0, 0), here ? UiKit.Gold : UiKit.Indigo, 12, 14, here ? UiKit.Indigo : null); var ink = here ? UiKit.Indigo : UiKit.White;
            var row = UiKit.Row(12); row.AddChild(UiKit.Icon(f.Bring.ToString().ToLowerInvariant(), 50)); var words = UiKit.Column(0); words.Alignment = BoxContainer.AlignmentMode.Center; words.AddChild(UiKit.Say(Name_(f.Region), 25, ink)); words.AddChild(UiKit.Say(here ? "You are here" : Levels(f.From, f.To), 18, here ? ink : UiKit.Gold)); words.AddChild(UiKit.Say(here ? Levels(f.From, f.To) : Hint(f), 18, here ? ink : UiKit.Soft)); row.AddChild(words); c.Body.AddChild(row); c.Body.AddThemeConstantOverride("margin_right", 20);
            c.Name = "region" + f.Region; c.Chosen += () => _last = c.Name; c.Pressed += () => { _inside = f.Region; Sound("ui.accept"); Card.Quiet = true; Fill(false); Card.Quiet = false; }; _over.AddChild(c); c.CustomMinimumSize = c.Body.GetCombinedMinimumSize(); c.Size = c.CustomMinimumSize; _cards.Add((c, f)); if (first is null || here && first.Name != _last || c.Name == _last) first = c;
        }
        first?.GrabFocus();
    }
    string Name_(Region r) => Book.Text("region." + r.ToString().ToLowerInvariant());
    static string Levels(int from, int to) => from == to ? $"Level {from}" : $"Level {from} to {to}";
    string Hint(RegionFace f) => Book.Text("map.hint." + (f.Region switch { Region.MarrowFord => "start", Region.CopperholdKeep => "keep", _ => f.Bring.ToString().ToLowerInvariant() }));

    /// <summary>Puts everything back over its spot after the picture has moved, and keeps the region cards apart.</summary>
    void Settle()
    {
        foreach (var (what, at, lift, hold) in _pins) { what.Position = _land!.On(at, lift) - what.Size * hold; what.Visible = new Rect2(_inside is null ? 0 : 44 + Side, 0, Size.X - (_inside is null ? 0 : 44 + Side), Size.Y).Encloses(new(what.Position, what.Size)); }
        if (_cards.Count == 0) return; var view = new Rect2(24, 112, Size.X - 48, Size.Y - 112 - 116); var box = _cards.Select(c => new Rect2(_land!.On(c.Face.Middle, 9) - new Vector2(c.Card.Size.X / 2, c.Card.Size.Y), c.Card.Size).Grow(6)).ToArray();
        for (int turn = 0; turn < 60; turn++)
        {
            bool still = true;
            for (int i = 0; i < box.Length; i++) for (int k = i + 1; k < box.Length; k++)
            {
                var o = box[i].Intersection(box[k]); if (o.Size.X <= .5f || o.Size.Y <= .5f) continue; still = false; var by = o.Size.X < o.Size.Y ? new Vector2(o.Size.X / 2 + .5f, 0) : new Vector2(0, o.Size.Y / 2 + .5f); var way = box[k].GetCenter() - box[i].GetCenter(); if (way.X < 0) by.X = -by.X; if (way.Y < 0) by.Y = -by.Y; box[i].Position -= by; box[k].Position += by;
            }
            for (int i = 0; i < box.Length; i++) box[i].Position = box[i].Position.Clamp(view.Position, (view.End - box[i].Size).Max(view.Position)); if (still) break;
        }
        for (int i = 0; i < box.Length; i++) _cards[i].Card.Position = (box[i].Position + new Vector2(6, 6)).Round();
    }

    // ---- One region ----

    void Places(RegionFace f, bool now)
    {
        var some = _facts.Places.Where(p => p.Region == f.Region).ToList(); float wide = some.Max(p => p.Centre.X) - some.Min(p => p.Centre.X), deep = some.Max(p => p.Centre.Y) - some.Min(p => p.Centre.Y); float open = Size.X - Side - 44; float across = MathF.Max(700, MathF.Max(wide * 1.3f, deep * 1.7f)) * Size.X / open;
        // The panel covers the left of the picture, so the middle of the region belongs right of the middle.
        _land!.Look(f.Middle - new Spot(across * (Side + 44) / Size.X / 2, deep * .07f), across, now);
        Card? first = null; foreach (var p in some)
        {
            bool found = _facts.Found(p), known = found || p.Kind is LocationKind.Town or LocationKind.Dungeon; var c = new Card(new(46, 46), found ? UiKit.Indigo : UiKit.Dim, 6, 23); c.Body.AddChild(UiKit.Icon(known ? Sign(p.Kind) : "unknown", 34, found ? 1 : .8f)); c.Name = "place" + p.Id.Value.Replace('.', '_'); c.Size = new(46, 46);
            c.Chosen += () => { _last = c.Name; Tell(f, p, known, found); }; _over.AddChild(c); _pins.Add((c, p.Centre, known ? 4 : 1.5f, new(.5f, 1))); if (first is null || c.Name == _last) first = c;
        }
        People(); var words = _said = UiKit.Column(UiKit.Scale > 1.2f ? 5 : 10); AddPanel(words); first?.GrabFocus();
    }
    void AddPanel(VBoxContainer words) { var scroll = new ScrollContainer { FollowFocus = true, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, VerticalScrollMode = ScrollContainer.ScrollMode.ShowNever }; scroll.AddChild(words.Wide()); _over.AddChild(UiKit.Panel(22).With(scroll).At(44, 130, Side, Size.Y - 130 - 116)); }
    static string Sign(LocationKind k) => k switch { LocationKind.Town => "map.town", LocationKind.Camp => "map.camp", LocationKind.Dungeon => "map.dungeon", LocationKind.Den => "tooth", LocationKind.Shrine => "bell", LocationKind.Wreck => "map.wreck", LocationKind.Ruin => "map.ruin", LocationKind.RaceStart => "map.race", _ => "map.sight" };

    void Tell(RegionFace f, LocationDef p, bool known, bool found)
    {
        if (_said is not { } w) return; foreach (var c in w.GetChildren()) { w.RemoveChild(c); c.QueueFree(); }
        w.AddChild(UiKit.Say(Name_(f.Region), 32, UiKit.Gold, true, true)); bool tight = UiKit.Scale > 1.2f; if (!tight) w.AddChild(UiKit.Say(Book.Text($"region.{f.Region.ToString().ToLowerInvariant()}.about"), 19, UiKit.Soft, true, true));
        var hint = UiKit.Row(12); hint.AddChild(UiKit.Icon(f.Bring.ToString().ToLowerInvariant(), 40)); hint.AddChild(UiKit.Say($"{Levels(f.From, f.To)}. {Hint(f)}", 20, null, true, true)); w.AddChild(hint);
        var some = _facts.Places.Where(l => l.Region == f.Region).ToList(); w.AddChild(UiKit.Say($"{some.Count(_facts.Found)} of {some.Count} places found", 20));
        var here = UiKit.Column(4); here.AddChild(UiKit.Say(known ? Book.Text(p.NameKey) : "Somewhere new", 24, UiKit.Teal, true, true)); here.AddChild(UiKit.Say($"{(known ? Book.Text("map.place." + p.Kind.ToString().ToLowerInvariant()) + ", l" : "L")}{Levels(p.MinLevel, p.MaxLevel)[1..]}", 19, null, true, true)); if (!found) here.AddChild(UiKit.Say("Not found yet", 18, UiKit.Soft));
        if (p.MountHint is { } m && Enum.TryParse(m.ToString(), out Saddlewild.Sim.Mounts.MountKind kind)) here.AddChild(UiKit.Say(Book.Text("map.hint." + kind.ToString().ToLowerInvariant()), 18, UiKit.Gold)); var frame = UiKit.Panel(14, UiKit.Raised, 14); frame.AddChild(here); w.AddChild(frame);
        var wild = _facts.Breeds.Where(b => b.Region == f.Region).ToList(); if (wild.Count == 0) return; w.AddChild(UiKit.Say("Wild mounts", 22, UiKit.Gold));
        // One line for each kind when the lettering is large, so that nothing runs off the panel.
        if (tight) foreach (var g in wild.GroupBy(b => b.Kind)) { var row = UiKit.Row(10); row.AddChild(UiKit.Icon(PixelIcons.Of(g.Key, g.First().Number), 34)); row.AddChild(UiKit.Say(string.Join(", ", g.Select(b => Book.Text(b.NameKey))), 17, null, true, true)); w.AddChild(row); }
        else foreach (var b in wild) { var row = UiKit.Row(12); row.AddChild(UiKit.Icon(PixelIcons.Of(b.Kind, b.Number), 36)); row.AddChild(UiKit.Say($"{Book.Text(b.NameKey)} {b.Kind}", 20, null, true, true)); w.AddChild(row); }
    }

    // ---- People and the quest ----

    void People()
    {
        if (_facts.Goal is { } g) Flag(new Pointer { Ink = UiKit.Gold, Shape = Pointer.Kind.Star }, g.Name, g.At); foreach (var (name, at) in _facts.Friends) Flag(new Pointer { Ink = UiKit.Teal, Shape = Pointer.Kind.Dot }, name, at);
        var me = new Pointer { Ink = new("ff6b6b"), Shape = Pointer.Kind.Arrow, Yaw = _facts.Yaw }; me.Size = me.CustomMinimumSize; _over.AddChild(me); _pins.Add((me, _facts.Hero, 1, new(.5f, .5f)));
    }
    void Flag(Pointer p, string name, Spot at)
    {
        p.Size = p.CustomMinimumSize; _over.AddChild(p); _pins.Add((p, at, 1, new(.5f, .5f))); if (_inside is null) return; var l = UiKit.Title(name, 18, true); l.AddThemeConstantOverride("outline_size", 10); _over.AddChild(l); l.ResetSize(); _pins.Add((l, at, 1, new(.5f, -.55f)));
    }

    public override (Act, string)[] Prompts() => _inside is null ? [(Act.Accept, "Look closer"), (Act.Back, "Close")] : [(Act.Back, "The whole Reach")];
    public override bool Do(Act act)
    {
        if (act != Act.Back || _inside is not { } r || _land is null) return false; _inside = null; _last = "region" + r; Sound("ui.back"); Card.Quiet = true; Fill(false); Card.Quiet = false; return true;
    }
    /// <summary>For the check: places that cannot be reached, because they lie off the picture or under something.</summary>
    public IEnumerable<string> Lost() => _land is null ? ["the land"] : _pins.Where(p => p.What is Card && (!p.What.Visible || p.What.Position.Y < 84 || p.What.Position.Y + 30 > Size.Y - 100)).Select(p => p.What.Name.ToString());
    /// <summary>For pictures: the region to open in, or the whole Reach.</summary>
    public static void StartAt(Region? region) => (_inside, _last) = (region, "");
}

/// <summary>A small sign over the map: an arrow for you, a dot for a friend, a star for where the quest leads.</summary>
public sealed partial class Pointer : Control
{
    public enum Kind { Arrow, Dot, Star }
    public Color Ink; public Kind Shape; public float Yaw;
    public Pointer() { CustomMinimumSize = new(44, 44); MouseFilter = MouseFilterEnum.Ignore; ZIndex = 1; }
    public override void _Draw()
    {
        var mid = Size / 2; if (Shape == Kind.Dot) { DrawCircle(mid, 13, UiKit.Indigo, true, -1, true); DrawCircle(mid, 9, Ink, true, -1, true); return; }
        // North is up on the map; a hero with no turn faces north.
        Vector2[] p = Shape == Kind.Arrow ? [.. ((Vector2[])[new(0, -15), new(11, 12), new(0, 6), new(-11, 12)]).Select(v => v.Rotated(-Yaw) + mid)] : [.. Enumerable.Range(0, 10).Select(i => new Vector2(0, i % 2 == 0 ? -17 : -7.5f).Rotated(i * MathF.PI / 5) + mid)];
        Vector2[] round = [.. p, p[0], p[1]]; DrawPolyline(round, UiKit.Indigo, 9, true); foreach (var c in p) DrawCircle(c, 4.5f, UiKit.Indigo, true, -1, true); DrawColoredPolygon(p, Ink);
    }
}
