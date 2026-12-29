using System;
using System.Collections.Generic;
using Godot;
using Saddlewild.Game.Play;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.World;

namespace Saddlewild.Game.Ui;

/// <summary>Signs that float over places, with a line down to the spot: a name, and a level or what is there. They step back in a fight.</summary>
public sealed partial class PlaceSignView : Control
{
    static readonly Color Indigo = new("2a2350"), White = new("ffffff"), Mint = new("8fe8b8"), Coral = new("ff8a76"), Gold = new("ffce4a");
    sealed class Sign { public LocationDef Place = null!; public string Name = "", Line = ""; public Vector3 Top; public float Shown, Wide; public bool Wanted; public Color Ink; }
    public Hero Hero = null!; public Hud Hud = null!; public Camera3D Camera = null!; public SimWorld World = null!;
    /// <summary>Set while something else needs the player's eyes: a talk, a boss, an animal being tamed.</summary>
    public bool Hushed; public QuestCard? Card; public bool On = true;
    const int Most = 8, AtOnce = 3;
    readonly List<Sign> _signs = []; readonly List<LocationDef> _best = []; readonly List<Rect2> _taken = []; readonly Dictionary<ContentId, string> _facts = []; readonly HashSet<ContentId> _fires = []; IReadOnlyList<LocationDef> _places = []; Font _bold = null!; readonly StyleBoxFlat _box = new() { AntiAliasing = true }; float _look; bool _fight;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; _bold = Hud.Weight(650); _places = World.Context.Content.All<LocationDef>(); foreach (var f in World.Context.Content.All<SpotDef>()) if (f.Kind == SpotKind.Campfire) _fires.Add(f.Location); foreach (var p in _places) _facts[p.Id] = "visited." + p.Id.Value;
    }
    bool Found(LocationDef p) => Hero.Facts.Has(_facts[p.Id]);

    public void Refresh(float delta)
    {
        Visible = Hud.Visible && On; if (!Visible) return;
        if ((_look -= delta) <= 0) { _look = .25f; Choose(); }
        bool away = Hushed || Hud.Announcing || _fight || !Hero.Alive; for (int i = _signs.Count - 1; i >= 0; i--) { var s = _signs[i]; s.Shown = Mathf.MoveToward(s.Shown, s.Wanted && !away ? 1 : 0, delta * 3); if (!s.Wanted && s.Shown <= 0) _signs.RemoveAt(i); }
        QueueRedraw();
    }

    void Choose()
    {
        _fight = false; foreach (var a in World.Context.Actors) if (a is Enemy { Alive: true, Mood: EnemyMood.Fight } e && (e.Feet - Hero.Feet).Length() < 16) { _fight = true; break; }
        PlaceSigns.Choose(_places, Found, new(Hero.Feet.X, Hero.Feet.Z), Most, _best); foreach (var s in _signs) s.Wanted = false; bool flying = Hero.Riding is { Kind.Wingbeats: > 0 };
        foreach (var p in _best)
        {
            var s = _signs.Find(s => s.Place == p); if (s is null) _signs.Add(s = new() { Place = p, Top = new(p.Centre.X, MathF.Max(World.Terrain.GroundAt(p.Centre.X, p.Centre.Y), World.Terrain.WaterLevel) + Lift(p), p.Centre.Y) });
            var db = World.Context.Content; s.Wanted = true; s.Name = db.Text(PlaceSigns.Named(p, Found(p)) ? p.NameKey : "sign.unknown"); s.Line = PlaceSigns.Line(db, p, flying, _fires.Contains(p.Id));
            s.Ink = p.Kind switch { LocationKind.Town => Mint, LocationKind.Dungeon => Coral, _ => _fires.Contains(p.Id) ? Mint : Gold }; s.Wide = MathF.Max(Wide(s.Name), Wide(s.Line)) + 36;
        }
        // Best first, so that a lesser sign gives way.
        _signs.Sort((a, b) => Rank(a).CompareTo(Rank(b)));
    }
    int Rank(Sign s) { int i = _best.IndexOf(s.Place); return i < 0 ? 99 : i; }
    float Wide(string s) => _bold.GetStringSize(s, HorizontalAlignment.Left, -1, 25).X;
    /// <summary>How high the line ends above the ground, so that it meets the roof and not the floor.</summary>
    static float Lift(LocationDef p) => p.Region == Region.CopperholdKeep && p.Kind == LocationKind.Dungeon ? 46 : p.Kind switch { LocationKind.Town => 22, LocationKind.Dungeon => 14, _ => 8 };

    public override void _Draw()
    {
        float k = Hud.TextScale; const float tall = 84, pin = 46; _taken.Clear(); int drawn = 0;
        // The cards along the top keep their room; so do the tiles along the bottom.
        _taken.Add(new(0, 0, 40 + 402 * k + 14, 36 + (Hero.Riding is { Kind.Wingbeats: > 0 } ? 248 : 116) * k)); _taken.Add(new(Size.X - 40 - 414 * k, 0, 40 + 414 * k, MathF.Max(36 + 176 * k, Card is { Visible: true } c ? c.Bottom + 8 : 0))); _taken.Add(new(0, Size.Y - 240 * k, Size.X, 240 * k));
        foreach (var s in _signs)
        {
            if (s.Shown <= 0 || Camera.IsPositionBehind(s.Top)) continue; var at = Camera.UnprojectPosition(s.Top); if (at.X < 0 || at.X > Size.X || at.Y < 40 || at.Y > Size.Y) continue;
            // A place overhead or close by still gets its sign, at the top of the picture.
            var box = new Rect2(at.X - s.Wide * k / 2, at.Y - (pin + tall) * k, s.Wide * k, tall * k); box.Position = new(Mathf.Clamp(box.Position.X, 16, MathF.Max(16, Size.X - box.Size.X - 16)), MathF.Max(box.Position.Y, 16));
            if (_taken.Exists(t => t.Intersects(box))) continue; if (++drawn > AtOnce) break; _taken.Add(box.Grow(10));
            Color C(Color c) => new(c, c.A * s.Shown); float line = MathF.Max(at.Y, box.End.Y + 6); float x = Mathf.Clamp(at.X, box.Position.X + 14, box.End.X - 14);
            DrawLine(new(x, box.End.Y), new(at.X, line), C(Indigo), 9 * k); DrawLine(new(x, box.End.Y), new(at.X, line), C(s.Ink), 4 * k);
            _box.BgColor = C(Indigo); _box.CornerRadiusTopLeft = _box.CornerRadiusTopRight = (int)(12 * k); _box.CornerRadiusBottomLeft = _box.CornerRadiusBottomRight = 0; DrawStyleBox(_box, box); DrawRect(new(box.Position.X, box.End.Y - 5 * k, box.Size.X, 5 * k), C(s.Ink));
            int size = (int)(25 * k); DrawString(_bold, box.Position + new Vector2(18, 34) * k, s.Name, HorizontalAlignment.Left, -1, size, C(s.Ink)); DrawString(_bold, box.Position + new Vector2(18, 65) * k, s.Line, HorizontalAlignment.Left, -1, size, C(White));
        }
    }
}
