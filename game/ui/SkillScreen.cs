using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Saddlewild.Game.Models;
using Saddlewild.Sim.Progression;

namespace Saddlewild.Game.Ui;

/// <summary>Three columns of skills, what the chosen one does, and your rider on a piece of meadow.</summary>
public sealed partial class SkillScreen : Screen
{
    sealed record Row(SkillNodeDef Node, Card Card, Label Under, Control Whole);
    readonly List<Row> _rows = []; Label _points = null!, _name = null!, _about = null!, _state = null!; SkillNodeDef? _at; static string _last = ""; bool _sure;

    static readonly SkillColumn[] Shown = [SkillColumn.Class, SkillColumn.Adventure, SkillColumn.Riding];
    /// <summary>The two specialisations stand under the skills of their class. Which one is yours is settled by the weapon in your hand, not here.</summary>
    static SkillColumn Place(SkillNodeDef n) => n.Column == SkillColumn.Path ? SkillColumn.Class : n.Column;

    public override void Build()
    {
        AddChild(UiKit.Backdrop()); Rider();
        var head = UiKit.Row(18).At(44, 36); head.AddChild(UiKit.Title($"Level {Book.Level}")); head.AddChild(_points = UiKit.Title("", UiKit.Scale > 1.1f ? 24 : 28)); AddChild(head);
        int most = Shown.Max(c => Book.Skills.Nodes.Count(n => Place(n) == c)); float high = Size.Y - 130 - 220 - 66 * UiKit.Scale, cell = MathF.Min(100, (high - (most - 1) * 12) / most);
        float tall = 126 * MathF.Max(1, UiKit.Scale), room = Size.Y - 130 - 40 - tall - 16; var scroll = new ScrollContainer { FollowFocus = true, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, VerticalScrollMode = ScrollContainer.ScrollMode.ShowNever }.At(44, 130, 862, room); AddChild(scroll); var columns = UiKit.Row(26); scroll.AddChild(columns);
        foreach (var column in Shown)
        {
            var list = UiKit.Column(12); var panel = UiKit.Panel(18).With(list); panel.CustomMinimumSize = new(270, 0); panel.SizeFlagsVertical = SizeFlags.ShrinkBegin; columns.AddChild(panel);
            list.AddChild(UiKit.Say(column == SkillColumn.Class ? Book.Class.ToString() : column.ToString(), 28, UiKit.Gold));
            foreach (var n in Book.Skills.Nodes) if (Place(n) == column) list.AddChild(Node(n, cell));
        }
        // Left and right go straight across, whatever the lengths of the columns.
        foreach (var r in _rows) { int col = (int)Place(r.Node); r.Card.FocusNeighborLeft = Beside(r, (col + 2) % 3); r.Card.FocusNeighborRight = Beside(r, (col + 1) % 3); }
        var words = UiKit.Column(2); var top = UiKit.Row(16); top.AddChild((_name = UiKit.Say("", 28, UiKit.Gold)).Wide()); top.AddChild(_state = UiKit.Say("", 22, UiKit.Soft)); words.AddChild(top); words.AddChild(_about = UiKit.Say("", 23, null, true, true));
        AddChild(UiKit.Panel(20).With(words).At(44, Size.Y - 40 - tall, 862, tall));
        Fill(); (_rows.Find(r => r.Node.Id.Value == _last) ?? _rows[0]).Card.GrabFocus();
    }
    NodePath Beside(Row r, int column) { var there = _rows.Where(o => (int)Place(o.Node) == column).ToArray(); int i = _rows.Where(o => Place(o.Node) == Place(r.Node)).ToList().IndexOf(r); return r.Card.GetPathTo(there[Math.Min(i, there.Length - 1)].Card); }

    Card Node(SkillNodeDef n, float height)
    {
        var card = new Card(new(234, height), null, 10); var row = UiKit.Row(14); row.AddChild(UiKit.Icon(PixelIcons.For(n.Id.Value), height > 88 ? 65 : 52));
        var words = UiKit.Column(0); words.Alignment = BoxContainer.AlignmentMode.Center; words.SizeFlagsVertical = SizeFlags.ExpandFill; var name = UiKit.Say(Book.Text(n.NameKey), 22, null, true, true); words.AddChild(name); var under = UiKit.Say("", UiKit.Scale > 1.1f ? 16 : 19, UiKit.Soft, true, true); words.AddChild(under); row.AddChild(words.Wide()); card.Body.AddChild(row);
        var r = new Row(n, card, under, row); _rows.Add(r); card.Chosen += () => { _at = n; _last = n.Id.Value; _sure = false; Fill(); }; card.Pressed += Raise; return card;
    }
    /// <summary>The kind of weapon that brings a specialisation.</summary>
    string Arm(SkillNodeDef path) => Book.Text(Book.Skills.WeaponFor(path).NameKey);
    void Raise() { if (_at is { } n) { if (Tell(Book.Raise(n.Id), "ui.skill_ready")) Fill(); } }

    void Fill()
    {
        int left = Book.Skills.Left(Book.Level); _points.Text = left switch { 0 => "No skill points to spend", 1 => "1 skill point to spend", _ => $"{left} points to spend" };
        foreach (var r in _rows) { string? needs = Book.Skills.Needs(r.Node, Book.Level); int rank = Book.Skills.Rank(r.Node.Id); bool path = r.Node.Column == SkillColumn.Path, mine = path && WeaponWords.Now(Book) == r.Node; r.Under.Text = needs ?? (!path ? $"{rank} / {r.Node.MaxRank}" : mine ? "In your hand" : Arm(r.Node)); r.Whole.Modulate = new(1, 1, 1, needs is null && (!path || mine) ? 1 : .5f); }
        if (_at is not { } n) return; _name.Text = Book.Text(n.NameKey); _about.Text = $"{Book.Text(n.NameKey + ".about")} {Book.Skills.PerRank(n)}{(n.Column == SkillColumn.Path ? WeaponWords.Now(Book) == n ? " Comes with the weapon in your hand." : $" Take up a {Arm(n).ToLowerInvariant()} to fight this way. A smith can make one." : "")}".TrimEnd();
        _state.Text = n.Column == SkillColumn.Path ? Book.Skills.Needs(n, Book.Level) ?? (WeaponWords.Now(Book) == n ? "Yours now" : "") : Book.Skills.CannotRaise(n, Book.Level) ?? $"Rank {Book.Skills.Rank(n.Id)} of {n.MaxRank}";
    }

    public override bool Do(Act act)
    {
        if (act != Act.Other) return false; if (Book.Skills.Ranks.Count == 0) { Host.Say("No points have been spent"); return true; }
        if (!Book.ByCampfire) { Tell("Sit by a campfire to take your points back"); return true; }
        if (!_sure) { _sure = true; Host.Say("Press again to take back every point. It is free."); return true; }
        _sure = false; if (Tell(Book.Respec())) Fill(); return true;
    }
    public override (Act, string)[] Prompts() => _at is { } n && Book.Skills.CannotRaise(n, Book.Level) is null ? [(Act.Accept, "Spend"), (Act.Other, "Take back"), (Act.Back, "Close")] : [(Act.Other, "Take back"), (Act.Back, "Close")];
    public override Vector2 PromptAt => new(906 + (Size.X - 906) / 2, Size.Y - 40);

    void Rider()
    {
        var s = new Stage(); AddChild(s); s.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); s.Look(new(2.9f, 2.9f, -8.6f), new(0, 1.2f, 0), 34, 2.75f);
        s.View.AddChild(Stage.Turf(4.6f)); var mount = StableScreen.Beast(Book, Book.Mounts.FirstOrDefault(m => m.Id == Book.WithMe)); mount.RotationDegrees = new(0, -12, 0); s.View.AddChild(mount); mount.Animator!.SetLocomotion("idle");
        var worn = Book.Items.Worn(Saddlewild.Sim.Items.Slots.Weapon); var hero = UiKit.Hero(Book.Class, worn is null ? null : Book.Items.Def(worn), worn?.Cubes); mount.Socket("saddle").AddChild(hero); hero.Animator!.Mounted = true; hero.Animator.SetLocomotion("ride_idle");
    }
}
