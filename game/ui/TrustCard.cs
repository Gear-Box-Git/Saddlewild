using System;
using Godot;
using Saddlewild.Game.Play;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Mounts;

namespace Saddlewild.Game.Ui;

/// <summary>Shown near a wild mount: its trust in four parts and what it is doing at the top, what it is and eats at the top right.</summary>
public sealed partial class TrustCard : Control
{
    static readonly Color Indigo = new("2a2350"), Empty = new("5a5178"), Green = new("8fe39a"), Gold = new("ffce4a"), Teal = new("80e5da"), Red = new("ff6b6b"), White = new("ffffff");
    public Hero Hero = null!; public Hud Hud = null!; public SimContext World = null!;
    /// <summary>The wild mount the card is about, if any is near.</summary>
    public Mount? About { get; private set; }
    readonly StyleBoxFlat _box = new() { AntiAliasing = true }; Font _bold = null!; float _shown, _alpha, _lost, _gained; Mount? _last;

    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; _bold = Hud.Weight(650); }

    /// <summary>Text for a key, or the key itself, so that a missing one is noticed.</summary>
    public static string Words(SimContext c, string key) { foreach (var t in c.Content.All<TextDef>()) if (t.Id.Value == key) return t.Text; return key; }
    string Words(string key) => Words(World, key);
    public static string FoodName(SimContext c, Mount m) { foreach (var f in c.Content.All<ForageDef>()) if (f.Food == m.Kind.Food) return Words(c, f.Id.Value); return m.Kind.Food.Value; }

    /// <summary>More than one of it: "ember peppers", but "frost moss", which has a text of its own ending in ".many".</summary>
    public static string Many(SimContext c, string key) { string own = Words(c, key + ".many"); return own == key + ".many" ? Words(c, key) + "s" : own; }
    static string ManyFood(SimContext c, Mount m) { foreach (var f in c.Content.All<ForageDef>()) if (f.Food == m.Kind.Food) return Many(c, f.Id.Value); return FoodName(c, m); }

    public static bool FeedsFrom(Mount m, Hero h) => m.Wild is { } w && w.Suitor == h && w.Mood is WildMood.Testing or WildMood.Coming or WildMood.Eating;
    public static bool Guarded(SimContext c, Mount m) { foreach (var a in c.Actors) if (a is Enemy { Alive: true } && (a.Feet - m.Feet).Length() < 16) return true; return false; }

    public void Refresh(float delta)
    {
        About = null; float best = 18; foreach (var a in World.Actors) if (a is Mount { Wild: not null } m && (m.Feet - Hero.Feet).Length() is var d && d < best) { best = d; About = m; }
        if (!Hero.Alive) About = null;
        if (About is { Wild: { } w } now)
        {
            if (now != _last) { _last = now; _shown = w.Trust; }
            if (w.Trust < _shown - .02f && w.Trust == MathF.Floor(w.Trust)) _lost = .6f; if (MathF.Floor(w.Trust) > MathF.Floor(_shown + .01f)) _gained = .7f; _shown = w.Trust;
        }
        _alpha = Mathf.MoveToward(_alpha, About is null || Hushed ? 0 : 1, delta * 5); _lost -= delta; _gained -= delta; QueueRedraw();
    }

    string Status(Mount m, WildState w)
    {
        if (m.State == MountState.Trapped) return Guarded(World, m) ? "Caught in a snare, and guarded." : "Caught in a snare. Set it free.";
        if (w.Suitor is { } s && s != Hero && w.Mood is WildMood.Testing or WildMood.Coming or WildMood.Eating && w.Suitor != Hero) return "Someone else is feeding it.";
        string food = FoodName(World, m); bool has = MountFood.Any(Hero, m);
        return w.Mood switch
        {
            WildMood.Startled => "Startled. Let it settle.", WildMood.Eating => "Eating. Keep still.", WildMood.Coming => "Here it comes. Keep still.",
            WildMood.Testing => w.Parts switch { 0 => "It is curious. Keep still.", 1 => "It wants a look at you. Keep still.", 2 => "It is testing you. Do not flinch.", _ => "Nearly there. Keep still." },
            _ => has ? $"Walk up slowly. Offer {(ManyFood(World, m) == food ? food : Article(food))}." : $"It is hungry. Find {ManyFood(World, m)}.",
        };
    }
    bool _beside;
    /// <summary>Set during a race, when a wild animal by the road is not what matters.</summary>
    public bool Hushed;
    /// <summary>How much of the top right corner the facts take up, for whatever else is drawn there.</summary>
    public float Covers => Visible && _beside ? 194 * Hud.TextScale * _alpha : 0;
    static string Article(string s) => ("aeiou".Contains(s[0]) ? "an " : "a ") + s;

    public override void _Draw()
    {
        if (_alpha <= 0 || _last is not { Wild: { } w } m) return;
        float k = Hud.TextScale; Color C(Color c) => new(c, c.A * _alpha);
        void Panel(Rect2 r, Color c, int radius, Color? edge = null) { _box.BgColor = C(c); _box.SetCornerRadiusAll(radius); _box.SetBorderWidthAll(edge is null ? 0 : 4); if (edge is { } e) _box.BorderColor = C(e); DrawStyleBox(_box, r); }
        void Say(float x, float y, string s, int size, Color c, float width = -1) => DrawString(_bold, new(x, y), s, width < 0 ? HorizontalAlignment.Left : HorizontalAlignment.Center, width, size, C(c));
        string name = Words(m.Kind.NameKey), breed = Words(MountRules.BreedOf(World.Content, m.Kind.Kind, m.Breed).NameKey), status = Status(m, w); float wide = MathF.Max(314, _bold.GetStringSize(status, HorizontalAlignment.Left, -1, 24).X + 56), mid = MathF.Max(Size.X / 2, 54 + (402 + MathF.Max(200, wide / 2)) * k);   // clear of the hero's own panel, however large the text

        DrawSetTransform(new(mid, 36), 0, Vector2.One * k); Panel(new(-wide / 2, 0, wide, 148), Indigo, 16, _lost > 0 ? Red : _gained > 0 ? Green : null);
        Say(-wide / 2, 48, (m.State == MountState.Trapped ? "Trapped " : "Wild ") + name, 32, White, wide);
        for (int i = 0; i < MountRules.TrustParts; i++)
        {
            float x = -135 + i * 70, part = Mathf.Clamp(w.Trust - i, 0, 1); Panel(new(x, 67, 60, 26), Empty, 13);
            if (part >= 1) Panel(new(x, 67, 60, 26), Green, 13); else if (part > .02f) DrawPart(x, 67, 60 * part, C(Green));
        }
        Say(-wide / 2, 125, status, 24, White, wide);

        // On a narrow or enlarged screen the facts go under the card instead of beside it.
        string food = FoodName(World, m); bool beside = Size.X - mid - wide * k / 2 - 40 > 420 * k; _beside = beside; DrawSetTransform(beside ? new(Size.X - 40 - 400 * k, 36) : new(mid - 200 * k, 36 + 158 * k), 0, Vector2.One * k);
        Panel(new(0, 0, 400, 180), Indigo, 16); Say(24, 44, $"{breed} {name}", 28, Gold);
        void Fact(float y, string label, string value) { Say(24, y, label, 24, Teal); Say(24 + _bold.GetStringSize(label, HorizontalAlignment.Left, -1, 24).X + 14, y, value, 24, White); }
        Fact(82, "Kind", Words(World.Content.Get<TamingDef>(m.Def).KindKey)); Fact(119, "Eats", char.ToUpperInvariant(food[0]) + food[1..]); Fact(156, "Saddle skill", Words(m.Kind.SaddleSkill.Value));
        DrawSetTransform(Vector2.Zero);
    }
    /// <summary>The left end of a pill, cut off straight at the level reached.</summary>
    void DrawPart(float x, float y, float w, Color c)
    {
        _box.BgColor = c; _box.SetBorderWidthAll(0); int r = (int)MathF.Min(13, w / 2); _box.SetCornerRadiusAll(0); _box.CornerRadiusTopLeft = _box.CornerRadiusBottomLeft = r; float inset = 13 - r; DrawStyleBox(_box, new(x, y + inset * .5f, w, 26 - inset));
    }
}
