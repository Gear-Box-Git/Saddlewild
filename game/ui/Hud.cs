using System;
using System.Collections.Generic;
using Godot;
using Saddlewild.Game.Play;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Mounts;
using Saddlewild.Sim.Progression;

namespace Saddlewild.Game.Ui;

/// <summary>The in-game display. Layout follows the concept: level top left, skills bottom left, mounts bottom right, prompts bottom centre.</summary>
public sealed partial class Hud : Control
{
    static readonly Color Indigo = new("2a2350"), Dark = new("1a1535"), Gold = new("ffce4a"), Red = new("ff6b6b"), Teal = new("80e5da"), White = new("ffffff");
    static readonly MountKind[] Kinds = Enum.GetValues<MountKind>();
    public Hero Hero = null!; public PlayerInput Input = null!; public Camera3D Camera = null!; public SimWorld World = null!; public IReadOnlyList<ActionDef> Skills = [];
    /// <summary>1 is normal, up to 1.5 for larger text and panels.</summary>
    public float TextScale = 1;
    public string? Prompt; public Buttons PromptButton; public string? Prompt2; public Buttons PromptButton2;
    Font _font = null!, _bold = null!; readonly StyleBoxFlat _panel = new(), _bar = new();
    sealed class Number { public Vector3 At; public string Text = "", Under = ""; public float Age, Size; public Color Colour; public Vector2 Drift; public bool Used; public int Lane; }
    /// <summary>Where numbers go when several land on one creature at nearly the same time, so that each can be read. In widths and heights of the text.</summary>
    static readonly Vector2[] Lanes = [new(0, 0), new(1, -.35f), new(-1, -.35f), new(.5f, -1.4f), new(-.5f, -1.4f), new(1.5f, -1.75f), new(-1.5f, -1.75f)];
    readonly Number[] _numbers = new Number[40]; int _nextNumber;
    float _shownHealth = 1, _hurt, _dark, _refused; string _refusal = ""; string _banner = "", _bannerUnder = ""; float _bannerLeft; readonly float[] _ready = new float[4];
    sealed class Heard { public string Text = ""; public Vector3? At; public float Left; }
    readonly List<Heard> _captions = []; public bool Captions;
    /// <summary>How far down the left side the boss's bar reaches. Cards there move below it, and captions keep to three lines.</summary>
    public float LeftTaken;
    /// <summary>How far down the right a quest card reaches.</summary>
    public float RightTaken;
    /// <summary>Signs that need no sense of colour: a mark over whoever is about to strike, and on bars that run low.</summary>
    public bool Marks;
    /// <summary>1 for the full red edge when hurt, less for softer flashes.</summary>
    public float Flash = 1;

    /// <summary>The interface font at a given weight, 300 to 700.</summary>
    public static FontVariation Weight(int w) => new() { BaseFont = GD.Load<FontFile>("res://ui/font/Fredoka.ttf"), VariationOpentype = new Godot.Collections.Dictionary { [TextServerManager.GetPrimaryInterface().NameToTag("wght")] = w } };

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore;
        (_font, _bold) = (Weight(500), Weight(650));
        for (int i = 0; i < _numbers.Length; i++) _numbers[i] = new();
        _panel.SetCornerRadiusAll(14); _bar.SetCornerRadiusAll(0); _panel.AntiAliasing = true;
    }

    public void Pop(Vector3 at, string text, string under, Color colour, float size)
    {
        if (Joined(at, text, under, colour)) return;
        var n = _numbers[_nextNumber]; _nextNumber = (_nextNumber + 1) % _numbers.Length; float a = _nextNumber * 2.4f;
        n.At = at; n.Text = text; n.Under = under; n.Age = 0; n.Size = size; n.Colour = colour; n.Drift = new(MathF.Cos(a) * 26, -46 - MathF.Sin(a) * 10); n.Lane = LaneFor(n); n.Used = true;
    }
    /// <summary>A volley that lands on one creature at once counts up in one number, and several creatures with the same news tell it once.</summary>
    bool Joined(Vector3 at, string text, string under, Color colour)
    {
        bool number = int.TryParse(text, out int more);
        foreach (var o in _numbers)
        {
            if (!o.Used || o.Colour != colour || o.Under != under) continue;
            if (!number) { if (o.Text != text || under != "strike now" || o.Age > .8f || o.At.DistanceTo(at) > 4) continue; return true; }
            if (o.Age > .16f || o.At.DistanceTo(at) > .5f || !int.TryParse(o.Text, out int so)) continue;
            o.Text = (so + more).ToString(); return true;
        }
        return false;
    }
    int LaneFor(Number n)
    {
        if (!char.IsDigit(n.Text[0])) return 0;
        for (int lane = 0; lane < Lanes.Length; lane++) if (!Array.Exists(_numbers, o => o != n && o.Used && o.Lane == lane && o.Age < .7f && char.IsDigit(o.Text[0]) && o.At.DistanceTo(n.At) < 1.6f)) return lane;
        return 0;
    }
    /// <summary>Big words are across the picture, so signs step back.</summary>
    public bool Announcing => _bannerLeft > 0;
    public void Banner(string text, string under) { _banner = text; _bannerUnder = under; _bannerLeft = 2.8f; }
    public void Refuse(string why) { _refusal = char.ToUpperInvariant(why[0]) + why[1..]; _refused = 1.2f; }
    public void Hurt() => _hurt = 1;
    /// <summary>Goes dark and clears again, for stepping from one place to another.</summary>
    public void Blink() => _dark = 1;
    /// <summary>The same sound again only refreshes its line, so a pack does not fill the screen.</summary>
    public void Caption(string text, Vector3? at)
    {
        if (!Captions) return; var same = _captions.Find(c => c.Text == text); if (same is not null) { same.At = at; same.Left = 2.6f; return; }
        while (_captions.Count >= (LeftTaken > 0 ? 3 : 4)) _captions.RemoveAt(0); _captions.Add(new() { Text = text, At = at, Left = 2.6f });
    }

    public void Refresh(float delta)
    {
        _hurt = MathF.Max(0, _hurt - delta * 2.2f); _dark = MathF.Max(0, _dark - delta * 1.3f); _refused -= delta; _bannerLeft -= delta; for (int i = _captions.Count - 1; i >= 0; i--) if ((_captions[i].Left -= delta) <= 0) _captions.RemoveAt(i);
        float share = (float)Hero.Health / Hero.MaxHealth; _shownHealth = share > _shownHealth ? share : Mathf.MoveToward(_shownHealth, share, delta * .5f);
        for (int i = 0; i < 4; i++) _ready[i] = Hero.Cooldowns[i] > 0 ? 1 : MathF.Max(0, _ready[i] - delta * 3);
        foreach (var n in _numbers) if (n.Used && (n.Age += delta) > 1.15f) n.Used = false;
        QueueRedraw();
    }

    void Panel(Rect2 r, Color c, Color? edge = null, float radius = 14, int width = 5)
    {
        _panel.BgColor = c; _panel.SetCornerRadiusAll((int)radius); _panel.SetBorderWidthAll(edge is null ? 0 : width); if (edge is { } e) _panel.BorderColor = e; DrawStyleBox(_panel, r);
    }
    void Bar(Rect2 r, float share, Color c) { DrawRect(r, Dark); DrawRect(new(r.Position, new(r.Size.X * Mathf.Clamp(share, 0, 1), r.Size.Y)), c); }
    void Say(Font f, Vector2 at, string s, int size, Color c, HorizontalAlignment a = HorizontalAlignment.Left, float width = -1) => DrawString(f, at, s, a, width, size, c);
    void Icon(string name, Rect2 r, float alpha = 1) => DrawTextureRect(PixelIcons.Get(name), r, false, new(1, 1, 1, alpha));

    public override void _Draw()
    {
        TextureFilter = TextureFilterEnum.Nearest; float k = TextScale; var size = Size;
        Target(); Foes(); Friends(); Numbers();
        if (_dark > 0) DrawRect(new(Vector2.Zero, size), new(Dark, MathF.Min(1, _dark * 2)));
        if (_hurt > 0) { var c = new Color(Red, _hurt * .28f * Flash); float e = 90 * _hurt; DrawRect(new(0, 0, size.X, e * .5f), c); DrawRect(new(0, size.Y - e * .5f, size.X, e * .5f), c); DrawRect(new(0, 0, e * .5f, size.Y), c); DrawRect(new(size.X - e * .5f, 0, e * .5f, size.Y), c); }

        DrawSetTransform(new(40, 36), 0, Vector2.One * k);
        Panel(new(0, 0, 402, 106), Indigo); Panel(new(14, 14, 78, 78), Gold, null, 10);
        Say(_bold, new(14, 65), Hero.Level.ToString(), 38, Indigo, HorizontalAlignment.Center, 78); Say(_bold, new(108, 42), Hero.Class.ToString(), 25, White);
        float health = (float)Hero.Health / Hero.MaxHealth; DrawRect(new(108, 56, 270, 16), Dark); DrawRect(new(108, 56, 270 * _shownHealth, 16), new("ffd9c9")); DrawRect(new(108, 56, 270 * health, 16), Red);
        if (health < .3f && Hero.Alive) Warn(new(378, 64));
        Bar(new(108, 78, 270, 10), Hero.Level >= Formulas.LevelCap ? 1 : (float)Hero.Xp / Formulas.XpToNext(Hero.Level), Gold);

        DrawSetTransform(new(40, size.Y - 36 - 112 * k), 0, Vector2.One * k); float x = 0; bool ride = Hero.Riding is not null;
        void Tile(string icon, Buttons b, float wait, float whole, bool on, bool lit, float flash)
        {
            Panel(new(x, 0, 94, 112), Indigo, lit ? Gold : flash > 0 ? new Color(Gold, flash) : null, 14, 5); Icon(icon, new(x + 19, 14, 56, 56), on ? wait > 0 ? .35f : 1 : .25f);
            if (wait > 0) { float s = wait / whole; DrawRect(new(x + 14, 74, 66, 4), Dark); DrawRect(new(x + 14, 74, 66 * (1 - s), 4), Teal); Say(_bold, new(x, 54), MathF.Ceiling(wait).ToString(), 30, White, HorizontalAlignment.Center, 94); }
            Say(_bold, new(x, 100), Input.Label(b), 19, on ? White : new Color(White, .45f), HorizontalAlignment.Center, 94); x += 106;
        }
        int mounted = MountRules.MountedClassSkills(Hero.SaddleStrike); string now = Hero.Action.Def?.Id.Value ?? "";
        Tile(Hero.Class switch { HeroClass.Fletcher => "bow", HeroClass.Stormhand => "staff", HeroClass.Slipknife => "blades", _ => "mace" }, Buttons.Attack, 0, 1, true, now.StartsWith("attack", StringComparison.Ordinal), 0);
        for (int i = 0; i < 4; i++) if (!ride || i < mounted) Tile(Skills[i].Id.Value["skill.".Length..], i switch { 0 => Buttons.Skill1, 1 => ride ? Buttons.AltSkill : Buttons.Skill2, 2 => Buttons.Skill3, _ => Buttons.Skill4 }, Hero.Cooldowns[i], Skills[i].Cooldown, Hero.Level >= Skills[i].UnlockLevel, now == Skills[i].Id.Value, _ready[i] < 1 ? _ready[i] : 0);
        if (ride) { var m = Hero.Riding!; if (Hero.Seat == 0) Tile(m.Kind.SaddleSkill.Value["skill.".Length..], Buttons.Dodge, 0, 1, World.Kits.Of(m).Ready(m), m.Charging || m.Doing == MountDoing.Shelled, 0); Tile("leap", Buttons.Skill2, 0, 1, true, false, 0); }
        else Tile("dodge", Buttons.Dodge, 0, 1, Hero.DodgeWait <= 0, Hero.DodgeLeft > 0, 0);

        // With large text both groups do not fit side by side, so the mounts stand above the skills.
        float skills = x - 12, raised = 40 + (x - 12) * k + 24 > size.X - 40 - 546 * k ? 126 * k : 0; DrawSetTransform(new(size.X - 40 - 546 * k, size.Y - 36 - 94 * k - raised), 0, Vector2.One * k);
        if (Hero.Stable.Count > 1) { string swap = $"{Input.Label(Buttons.SwapPrev)}  {Input.Label(Buttons.SwapNext)}   Change mount"; DrawStringOutline(_bold, new(6, -12), swap, HorizontalAlignment.Left, -1, 19, 9, Indigo); Say(_bold, new(6, -12), swap, 19, White); }
        // Each kind keeps its place in the row, so that a tile is always where you last saw it. Kinds you have none of are shown faintly while there is room.
        x = Hero.Companion is { } with && Hero.Stable.Exists(r => r.Id == with.Record) ? 0 : 164; int spare = MountRules.StableSize - Hero.Stable.Count;
        foreach (var kind in Kinds)
        {
            bool any = false; foreach (var r in Hero.Stable) if (r.Kind == kind) { any = true; bool on = r.Id == Hero.Companion?.Record; if (on) Active(Hero.Companion!, x); else Slot(kind, x, true, r.Breed); x += on ? 262 : 98; }
            if (!any && spare > 0) { Slot(kind, x, false); x += 98; spare--; }
        }
        void Slot(MountKind what, float at, bool have, int breed = 0) { Panel(new(at, 3, 88, 88), new Color(Indigo, have ? 1 : .72f)); Icon(PixelIcons.Of(what, breed), new(at + 16, 18, 56, 56), have ? 1 : .25f); }
        void Active(Mount pal, float at)
        {
            Panel(new(at, 0, 252, 94), Indigo, ride ? Gold : null, 16, 5); Icon(PixelIcons.Of(pal.Kind.Kind, pal.Breed), new(at + 16, 18, 58, 58)); Say(_bold, new(at + 90, 44), pal.State switch { MountState.Retreated => $"Resting {MathF.Ceiling(pal.RetreatLeft)}", MountState.Waiting => "Waiting", _ => pal.Kind.Kind.ToString() }, 25, pal.State is MountState.Retreated or MountState.Waiting ? Gold : White);
            if (pal.Health < pal.MaxHealth) Bar(new(at + 90, 78, 150, 6), (float)pal.Health / pal.MaxHealth, Red);
            bool low = pal.Meter < pal.Tuning.ChargeCost; Bar(new(at + 90, 58, 150, 16), pal.Meter, low ? Gold : Teal); for (int i = 1; i * pal.Tuning.ChargeCost < 1; i++) DrawRect(new(at + 90 + 150 * i * pal.Tuning.ChargeCost, 58, 2, 16), Indigo); if (low) Warn(new(at + 240, 66));
        }
        // Potions sit just above the mounts.
        Panel(new(458, -62, 88, 52), Indigo, null, 12); Icon("potion", new(468, -56, 38, 38), Hero.Potions > 0 ? 1 : .35f); Say(_bold, new(512, -28), Hero.Potions.ToString(), 24, White);
        if (Hero.Meal is { } meal) { Panel(new(330, -62, 120, 52), Indigo, null, 12); Icon(PixelIcons.For(meal.Id.Value), new(340, -56, 38, 38)); Say(_bold, new(386, -28), Hero.MealLeft > 60 ? $"{MathF.Ceiling(Hero.MealLeft / 60)} min" : $"{MathF.Ceiling(Hero.MealLeft)} s", 20, Hero.MealLeft > 60 ? White : Gold); }

        Beside(size, k); Breath(size, k);
        float y = size.Y - (raised > 0 ? 380 : 226) * k;             // clear of the tiles on either side
        DrawSetTransform(new(size.X / 2, y), 0, Vector2.One * k);
        if (_refused > 0) Pill(_refusal, null, 0, MathF.Min(1, _refused * 3), Prompt is null ? 0 : -76);
        if (Prompt is { } p)
        {   // beside the skills when the mounts have made room there
            if (raised > 0) { float from = 40 + skills * k + 16, room = size.X - 40 - from, fit = MathF.Min(k, room / PillWide(p, Prompt2, PromptButton)); DrawSetTransform(new(from + room / 2, size.Y - 36 - 56 * k - 32 * fit), 0, Vector2.One * fit); }
            Pill(p, Prompt2, PromptButton, 1, 0); DrawSetTransform(new(size.X / 2, y), 0, Vector2.One * k);
        }
        if (!ride && Hero.Alive && (Hero.Climbing || Hero.Arms < 1)) { Icon("climbing", new(-142, 58, 32, 32)); Bar(new(-100, 68, 200, 12), Hero.Arms, Hero.Arms < .25f ? Gold : Teal); }
        if (Captions && _captions.Count > 0) { DrawSetTransform(new(40, size.Y - 36 - 112 * k - 18), 0, Vector2.One * k); DrawCaptions(); DrawSetTransform(new(size.X / 2, y), 0, Vector2.One * k); }
        if (_bannerLeft > 0)
        {
            float a = MathF.Min(1, MathF.Min(_bannerLeft * 2, (2.8f - _bannerLeft) * 6)); float half = MathF.Max(_bold.GetStringSize(_banner, HorizontalAlignment.Left, -1, 62).X, _bold.GetStringSize(_bannerUnder, HorizontalAlignment.Left, -1, 28).X) / 2 * k, high = size.Y * .24f;
            if (size.X / 2 + half > size.X - 60 - 400 * k) high = MathF.Max(high, RightTaken + 66 * k); if (size.X / 2 - half < 60 + 402 * k) high = MathF.Max(high, 36 + 172 * k);          // wide words go below the cards, not behind them
            DrawSetTransform(new(size.X / 2, high), 0, Vector2.One * k);
            Outline(_bold, new(-500, 0), _banner, 62, new(Gold, a), 14, 1000, a); Outline(_bold, new(-500, 40), _bannerUnder, 28, new(White, a), 9, 1000, a);
        }
        DrawSetTransform(Vector2.Zero);
    }

    /// <summary>Whoever shares your saddle, top right.</summary>
    void Beside(Vector2 size, float k)
    {
        if (Hero.Riding is not { } on || (Hero.Seat == 1 ? on.Rider ?? on.Owner : on.Passenger) is not { } friend) return;
        DrawSetTransform(new(size.X - 40 - 330 * k, 36), 0, Vector2.One * k); Panel(new(0, 0, 330, 106), Indigo); Panel(new(14, 14, 78, 78), Teal, null, 10);
        Icon(friend.Class switch { HeroClass.Fletcher => "bow", HeroClass.Stormhand => "staff", HeroClass.Slipknife => "blades", _ => "mace" }, new(25, 25, 56, 56));
        Say(_bold, new(108, 40), friend.Name, 25, White, HorizontalAlignment.Left, 210); Say(_font, new(108, 65), $"{friend.Class}, level {friend.Level}", 19, White);
        Bar(new(108, 74, 200, 7), (float)friend.Health / Math.Max(1, friend.MaxHealth), Red); Say(_font, new(108, 99), Hero.Seat == 0 ? "Riding with you" : on.Rider is null ? "Their turtle carries you" : "You ride with them", 16, Gold);
    }

    /// <summary>What is left of the turtle's breath, in the middle where it cannot be missed, while it is being used.</summary>
    void Breath(Vector2 size, float k)
    {
        if (Hero is not { Seat: 0, Riding: { Kind.Swims: true } m } || m.Doing is not (MountDoing.Diving or MountDoing.Shelled)) return;
        bool low = m.WarnedLow; float beat = low ? .75f + .25f * MathF.Sin(Time.GetTicksMsec() * .012f) : 1; DrawSetTransform(new(size.X / 2, size.Y - 262 * k), 0, Vector2.One * k);
        Panel(new(-150, 0, 300, 30), Indigo, null, 15); for (int i = 0; i < 10; i++) DrawRect(new(-138 + i * 27.8f, 8, 25, 14), Dark);
        for (int i = 0; i < 10; i++) { float full = Mathf.Clamp(m.Meter * 10 - i, 0, 1); if (full > 0) DrawRect(new(-138 + i * 27.8f, 8, 25 * full, 14), low ? new Color(Gold, beat) : Teal); }
    }

    /// <summary>A white mark on the end of a bar that has run low, so that the colour is not the only sign.</summary>
    void Warn(Vector2 at) { DrawCircle(at, 15, Indigo); DrawCircle(at, 12, White); Say(_bold, at + new Vector2(-12, 8), "!", 22, Indigo, HorizontalAlignment.Center, 24); }

    /// <summary>Above the skills, clear of the fight, with the newest at the bottom. A pointer says which side a sound comes from, and one pointing down that it is behind you.</summary>
    void DrawCaptions()
    {
        float wide = 0; foreach (var c in _captions) wide = MathF.Max(wide, _bold.GetStringSize(c.Text, HorizontalAlignment.Left, -1, 23).X); wide += 92; float tall = _captions.Count * 34 + 14, y = -tall; Panel(new(0, y, wide, tall), new(Dark, .88f), null, 16);
        for (int i = 0; i < _captions.Count; i++)
        {
            var c = _captions[i]; var ink = new Color(White, MathF.Min(1, c.Left * 3)); var at = new Vector2(0, y + 7 + 34 * i + 17); Say(_bold, new(46, at.Y + 8), c.Text, 23, ink);
            if (c.At is not { } from) continue; var to = Camera.GlobalBasis.Inverse() * (from - Camera.GlobalPosition); float side = Mathf.RadToDeg(MathF.Atan2(to.X, -to.Z)); if (MathF.Abs(side) < 28) continue;
            Vector2 way = MathF.Abs(side) > 140 ? new(0, 1) : new(MathF.Sign(side), 0), across = new(-way.Y, way.X), tip = at + new Vector2(side > 0 && MathF.Abs(side) <= 140 ? wide - 24 : 24, 0); DrawColoredPolygon([tip + way * 10, tip - way * 7 + across * 10, tip - way * 7 - across * 10], new(Gold, ink.A));
        }
    }

    /// <summary>A white diamond with a mark over whoever is winding up a blow. A frame closes round it as the blow comes, and it turns gold when the blow is certain.</summary>
    void Strike(Enemy e)
    {
        if (e.Attack is not { } a || e.AttackTime >= a.Windup || a.Windup <= 0) return; var top = Conv.View(e.Feet) + new Vector3(0, e.Height + (e.Boss ? 1.2f : 1), 0); if (Camera.IsPositionBehind(top)) return;
        var p = Camera.UnprojectPosition(top) - new Vector2(0, 34 * TextScale); p = p.Clamp(new(60, TextScale > 1.1f ? 56 + 240 * TextScale : 190), Size - new Vector2(60, 260)); float t = e.AttackTime / a.Windup, r = (e.Boss ? 40 : 27) * TextScale;
        void Diamond(float size, Color c) => DrawColoredPolygon([p + new Vector2(0, -size), p + new Vector2(size, 0), p + new Vector2(0, size), p + new Vector2(-size, 0)], c);
        float close = r * (2.1f - 1.1f * t) + 4; DrawPolyline([p + new Vector2(0, -close), p + new Vector2(close, 0), p + new Vector2(0, close), p + new Vector2(-close, 0), p + new Vector2(0, -close)], White, 4);
        Diamond(r + 6, Dark); Diamond(r, t > .72f ? Gold : White); int letter = (int)(r * 1.35f); DrawString(_bold, p + new Vector2(-r, letter * .36f), "!", HorizontalAlignment.Center, r * 2, letter, Dark);
    }

    float Wide(string s) => _bold.GetStringSize(s, HorizontalAlignment.Left, -1, 24).X;
    float KeyWide(string s) => s == "" ? 0 : MathF.Max(44, Wide(s) + 24) + 14;
    float PillWide(string a, string? b, Buttons key) => 56 + KeyWide(key == 0 ? "" : Input.Label(key)) + Wide(a) + (b is null ? 0 : 30 + KeyWide(Input.Label(PromptButton2)) + Wide(b));
    void Pill(string a, string? b, Buttons key, float alpha, float dy)
    {
        string ka = key == 0 ? "" : Input.Label(key), kb = b is null ? "" : Input.Label(PromptButton2); float w = PillWide(a, b, key); float x = -w / 2 + 28;
        Panel(new(-w / 2, dy, w, 64), new(Indigo, alpha), null, 32);
        void Part(string k, string s)
        {
            if (k != "") { float kw = KeyWide(k) - 14; Panel(new(x, dy + 12, kw, 40), new(White, alpha), null, 20); Say(_bold, new(x, dy + 40), k, 22, new(Indigo, alpha), HorizontalAlignment.Center, kw); x += kw + 14; }
            Say(_bold, new(x, dy + 41), s, 24, new(White, alpha)); x += Wide(s) + 30;
        }
        Part(ka, a); if (b is not null) Part(kb, b);
    }

    void Outline(Font f, Vector2 at, string s, int size, Color c, int edge, float width, float alpha) { DrawStringOutline(f, at, s, HorizontalAlignment.Center, width, size, edge, new(Indigo, alpha)); DrawString(f, at, s, HorizontalAlignment.Center, width, size, c); }

    void Numbers()
    {
        foreach (var n in _numbers)
        {
            if (!n.Used || Camera.IsPositionBehind(n.At)) continue;
            float t = n.Age, pop = t < .1f ? .5f + t * 8 : MathF.Max(1, 1.3f - (t - .1f) * 3), fade = Mathf.Clamp((1.15f - t) * 3.5f, 0, 1); if (UiKit.Calm) pop = 1; var at = Camera.UnprojectPosition(n.At) + n.Drift * (UiKit.Calm ? .4f : 1) * (1 - MathF.Exp(-4 * t)); int size = (int)(n.Size * TextScale); at += Lanes[n.Lane] * new Vector2(Math.Max(size * 1.5f, 72 * TextScale), Math.Max(size, 40 * TextScale));
            DrawSetTransform(at, 0, Vector2.One * pop); Outline(_bold, new(-300, 0), n.Text, size, new(n.Colour, fade), Math.Max(8, size / 4), 600, fade);
            if (n.Under != "") Outline(_bold, new(-300, size * .5f), n.Under, Math.Max(18, size * 9 / 20), new(White, fade), 8, 600, fade);
        }
        DrawSetTransform(Vector2.Zero);
    }

    /// <summary>For those who shoot, and those on the wing: corners round whoever the next shot or Talon Drop is for.</summary>
    void Target()
    {
        bool wing = Hero.Riding is { Kind.Wingbeats: > 0, Grounded: false, InWater: false }; if (!Hero.Alive || !Skills[1].Far && !wing) return;
        var e = wing ? Below(Hero.Riding!) : Hero.Action.Def is { Far: true } && World.Context.Find(Hero.Focus) is Enemy { Alive: true } held ? held : HeroSystem.InSight(World.Context, Hero, 26); if (e is null) return;
        var middle = Conv.View(e.PrevFeet) + new Vector3(0, e.Height / 2, 0); if (Camera.IsPositionBehind(middle)) return;
        var at = Camera.UnprojectPosition(middle); float r = MathF.Max(16, Camera.UnprojectPosition(middle + Camera.GlobalBasis.X * MathF.Max(e.HalfWidth, e.Height / 2) * 1.35f).DistanceTo(at)), l = r * .45f;
        for (int i = 0; i < 4; i++) { var s = new Vector2(i % 2 * 2 - 1, i / 2 * 2 - 1); var c = at + s * r; foreach (var (w, col) in new[] { (7f, Indigo), (3.5f, Gold) }) { DrawLine(c, c - new Vector2(s.X * l, 0), col, w); DrawLine(c, c - new Vector2(0, s.Y * l), col, w); } }
    }

    Enemy? Below(Mount m) => World.Kits.Of(m) is not HushwingKit k ? null : World.Context.Find(m.DropMark) as Enemy ?? (k.Ready(m) ? k.Mark(World.Context, m, Hero) : null);

    /// <summary>A name and health over each friend, from any distance, so you can find each other.</summary>
    void Friends()
    {
        foreach (var a in World.Context.Actors)
        {
            if (a is not Hero h || h == Hero) continue;
            var at = Conv.View(h.Feet) + new Vector3(0, h.Riding is null ? 2.3f : 3.4f, 0); if (Camera.IsPositionBehind(at)) continue; var p = Camera.UnprojectPosition(at);
            Outline(_bold, new(p.X - 150, p.Y - 10), h.DownLeft > 0 ? h.Name + " is down" : h.Name, (int)(24 * TextScale), h.DownLeft > 0 ? Gold : White, 8, 300, 1); Panel(new(p.X - 39, p.Y - 4, 78, 15), Indigo, null, 5, 2); Bar(new(p.X - 35, p.Y, 70, 7), h.DownLeft > 0 ? h.Help : (float)h.Health / Math.Max(1, h.MaxHealth), h.DownLeft > 0 ? Gold : Teal);
        }
    }

    /// <summary>Behind rock or a wall, from the lens. Leaves do not count, because the picture opens them.</summary>
    bool Walled(Enemy e)
    {
        var from = Conv.Sim(Camera.GlobalPosition);
        foreach (float up in new[] { e.Height, e.Height * .4f }) { var way = e.Feet + new System.Numerics.Vector3(0, up, 0) - from; float far = way.Length() - e.HalfWidth - .3f; if (far <= 0 || !World.Terrain.Raycast(from, way, far, true, out _)) return false; }
        return true;
    }
    void Foes()
    {
        foreach (var a in World.Context.Actors)
        {
            if (Marks && a is Enemy { Alive: true } near && (near.Feet - Hero.Feet).Length() < 34) Strike(near);
            if (a is not Enemy { Alive: true, Boss: false } e || e.Health == e.MaxHealth && e.Kind.Rank == EnemyRank.Normal && e.Calm <= 0 || (e.Feet - Hero.Feet).Length() > 30) continue;
            var at = Conv.View(e.Feet) + new Vector3(0, e.Height + .55f, 0); if (Camera.IsPositionBehind(at) || Walled(e)) continue; var p = Camera.UnprojectPosition(at); bool elite = e.Kind.Rank != EnemyRank.Normal; float w = elite ? 130 : 70, h = elite ? 12 : 9;
            Panel(new(p.X - w / 2 - 4, p.Y - 4, w + 8, h + 8), Indigo, elite ? Gold : null, 5, 2); Bar(new(p.X - w / 2, p.Y, w, h), (float)e.Health / e.MaxHealth, Red);
            if (e.Kind.Calmable) DrawRect(new(p.X - w / 2 + w * CalmSystem.Tired - 1.5f, p.Y - 3, 3, h + 6), CalmSystem.Listens(e) ? Gold : White);          // below this mark it will listen
            if (e.Calm > 0) { Panel(new(p.X - w / 2 - 4, p.Y - 20, w + 8, 14), Indigo, null, 5, 2); Bar(new(p.X - w / 2, p.Y - 16, w, 6), e.Calm, Teal); }
            if (elite) Outline(_bold, new(p.X - 80, p.Y - (e.Calm > 0 ? 28 : 12)), $"Level {e.Level}", (int)(20 * TextScale), White, 8, 160, 1);
        }
    }
}
