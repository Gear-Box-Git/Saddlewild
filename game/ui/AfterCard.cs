using System;
using Godot;
using Saddlewild.Sim.Actors;

namespace Saddlewild.Game.Ui;

/// <summary>Top right while it matters: a race against the clock, a dungeon rung awake again, or the way to the next bell of the Far Reach. The quest card moves down for it.</summary>
public sealed partial class AfterCard : Control
{
    public sealed record RaceSide(string Name, float Clock, int Gate, int Gates, float Gold, float Silver, float Bronze, Vector3 Next);
    public sealed record RunSide(string Name, int Toll, int Level, int Cleared, int Packs, float Seconds, float Par);
    /// <param name="Answered">The way leads to a bell that answered, not merely to the nearest.</param>
    public sealed record FarSide(int League, (int Now, int Of)? Wave, Vector3? Way, bool Answered);

    const float W = 400, Pad = 22;
    static readonly Color Indigo = new("2a2350"), Dark = new("1a1535"), Gold = new("ffce4a"), Teal = new("80e5da"), White = new("ffffff"), Soft = new("d3cee6");
    static readonly Color[] Metal = [new("ffce4a"), new("d6e2ee"), new("d98a4e")];
    public Hero Hero = null!; public Camera3D Camera = null!; public float TextScale = 1, Down; public RaceSide? Race; public RunSide? Run; public FarSide? Far;
    readonly StyleBoxFlat _panel = new() { AntiAliasing = true }; Font _font = null!, _bold = null!; float _go;
    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; (_font, _bold) = (Hud.Weight(500), Hud.Weight(650)); _panel.SetCornerRadiusAll(16); }

    float High => Race is not null ? 196 : Run is not null ? 148 : Far is { } f ? f.Wave is not null || f.Way is null ? 100 : 104 : 0;
    /// <summary>How much of the corner it takes up, for whatever stands below.</summary>
    public float Covers => Visible && High > 0 ? (High + 14) * TextScale : 0;
    /// <summary>In a race nothing else asks for attention.</summary>
    public bool Alone => Race is not null;
    public void Refresh(float delta) { _go = Race is { Clock: >= 0 } r ? MathF.Max(0, 1 - r.Clock) : 0; QueueRedraw(); }

    public static string Clock(float s, bool tenths = true) { s = MathF.Max(0, s); int m = (int)(s / 60); return tenths ? FormattableString.Invariant($"{m}:{s - m * 60:00.0}") : FormattableString.Invariant($"{m}:{MathF.Floor(s - m * 60):00}"); }

    void Say(Font f, float x, float y, string s, int size, Color c, HorizontalAlignment a = HorizontalAlignment.Left, float w = -1) => DrawString(f, new(x, y), s, a, w, size, c);
    void Way(Vector3 to, float y, string what)
    {
        var d = new Vector2(to.X - Hero.Feet.X, to.Z - Hero.Feet.Z); float turn = Angles.Wrap(MathF.Atan2(-d.X, -d.Y) - Camera.GlobalRotation.Y), far = d.Length(); var c = new Vector2(Pad + 9, y - 7);
        Vector2 P(float a, float r) => c + new Vector2(-MathF.Sin(turn + a), -MathF.Cos(turn + a)) * r; DrawColoredPolygon([P(0, 13), P(2.5f, 12), P(MathF.PI, 4), P(-2.5f, 12)], Gold); Say(_bold, Pad + 30, y, $"{(far > 95 ? MathF.Round(far / 10) * 10 : MathF.Round(far)):0} m  {what}", 21, White);
    }

    public override void _Draw()
    {
        float high = High; if (high <= 0) return; float k = TextScale; DrawSetTransform(new(Size.X - 40 - W * k, 36 + Down), 0, Vector2.One * k); _panel.BgColor = Indigo; DrawStyleBox(_panel, new(0, 0, W, high));
        if (Race is { } r)
        {
            Say(_bold, Pad, 38, r.Name, 25, Gold, HorizontalAlignment.Left, W - Pad * 2); Say(_bold, Pad, 88, Clock(r.Clock), 46, White); Say(_bold, 0, 84, $"Gate {Math.Min(r.Gate + 1, r.Gates)} of {r.Gates}", 22, Soft, HorizontalAlignment.Right, W - Pad);
            float x = Pad, each = (W - Pad * 2) / 3; bool best = true;
            foreach (var (s, name, c) in new[] { (r.Gold, "Gold", Metal[0]), (r.Silver, "Silver", Metal[1]), (r.Bronze, "Bronze", Metal[2]) })
            {   // the one still to be had stands out; those that are lost are crossed out as well as dimmed
                bool lost = r.Clock > s, now = !lost && best; if (!lost) best = false; if (now) { _panel.BgColor = new("443c66"); DrawStyleBox(_panel, new(x - 8, 100, each - 2, 50)); }
                var ink = new Color(c, lost ? .4f : 1); DrawRect(new(x, 110, 12, 12), ink); Say(_bold, x + 18, 122, name, 17, ink); Say(_bold, x, 143, Clock(s), 19, new Color(White, lost ? .4f : 1)); if (lost) DrawRect(new(x, 135, each - 24, 2), new Color(White, .5f)); x += each;
            }
            Way(r.Next, 180, r.Gate + 1 == r.Gates ? "to the line" : "to the gate"); DrawSetTransform(Vector2.Zero);
            if (r.Clock < 0 || _go > 0)
            {
                string s = r.Clock < 0 ? MathF.Ceiling(-r.Clock).ToString("0") : "Ride!"; float beat = r.Clock < 0 ? -r.Clock % 1 : _go, size = UiKit.Calm ? 1 : r.Clock < 0 ? .85f + beat * .35f : 1.25f - beat * .25f; DrawSetTransform(new(Size.X / 2, Size.Y * .42f), 0, Vector2.One * k * size);
                float a = r.Clock < 0 ? 1 : MathF.Min(1, beat * 2); DrawStringOutline(_bold, new(-300, 0), s, HorizontalAlignment.Center, 600, 150, 30, new(Indigo, a)); DrawString(_bold, new(-300, 0), s, HorizontalAlignment.Center, 600, 150, new(Gold, a)); DrawSetTransform(Vector2.Zero);
            }
            return;
        }
        if (Run is { } d)
        {
            Say(_bold, Pad, 38, d.Name, 25, Gold, HorizontalAlignment.Left, W - Pad * 2); Say(_font, Pad, 68, $"Toll {d.Toll}. Everything here is level {d.Level}", 21, White);
            for (int i = 0; i < d.Packs; i++) DrawRect(new(Pad + i * 22, 84, 15, 15), Teal, i < d.Cleared, i < d.Cleared ? -1 : 2);
            bool late = d.Seconds > d.Par; Say(_bold, Pad, 130, Clock(d.Seconds, false), 24, White); Say(_font, Pad + 74, 130, late ? "The second prize is gone" : $"Within {Clock(d.Par, false)} for a second prize", 19, late ? Soft : Gold);
        }
        else if (Far is { } f)
        {
            Say(_bold, Pad, 38, "The Far Reach", 25, Gold); Say(_bold, 0, 38, $"League {f.League}", 22, White, HorizontalAlignment.Right, W - Pad);
            if (f.Wave is { } w) { for (int i = 0; i < w.Of; i++) DrawRect(new(Pad + i * 26, 60, 18, 18), Teal, i < w.Now, i < w.Now ? -1 : 2); Say(_font, Pad + w.Of * 26 + 8, 77, w.Now < w.Of ? "More have heard it" : "These are the last", 21, White); }
            else if (f.Way is { } way) Way(way, 80, f.Answered ? "to the answer" : "to a silent bell"); else Say(_font, Pad, 76, "Every bell near here has been answered", 20, White);
        }
        DrawSetTransform(Vector2.Zero);
    }
}
