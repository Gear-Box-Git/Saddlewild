using System;
using System.Linq;
using Godot;

namespace Saddlewild.Game.Ui;

/// <summary>What you have promised to do, what is done, and which one the display follows.</summary>
public sealed partial class JournalScreen : Screen
{
    VBoxContainer _page = null!; JournalPage? _at; static string _last = "";
    public override void Build()
    {
        AddChild(UiKit.Backdrop()); AddChild(UiKit.Title("Journal").At(44, 36)); float high = Size.Y - 130 - 130;
        if (Book.Pages.Count == 0)
        {
            var words = UiKit.Column(6); words.AddChild(UiKit.Say("Nothing written yet", 32, UiKit.Gold)); words.AddChild(UiKit.Say(Book.NoPages, 24, null, true, true)); AddChild(UiKit.Panel(28).With(words).At(44, 130, 720)); return;
        }
        var list = UiKit.Column(10); var scroll = new ScrollContainer { FollowFocus = true, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }; scroll.AddChild(list.Wide()); AddChild(UiKit.Panel(18).With(scroll).At(44, 130, 480, high));
        Card? first = null;
        foreach (var (title, some) in new[] { ("The story", Book.Pages.Where(p => p.Main && p.State != PageState.Done)), ("Asked of you", Book.Pages.Where(p => !p.Main && p.State is PageState.Offered or PageState.Active)), ("For its own sake", Book.Pages.Where(p => p.State == PageState.Record)), ("Done", Book.Pages.Where(p => p.State == PageState.Done)) })
        {
            bool any = false;
            foreach (var p in some)
            {
                if (!any) { list.AddChild(UiKit.Say(title, 24, UiKit.Gold)); any = true; }
                var c = new Card(new(428, 72 * MathF.Max(1, UiKit.Scale)), null, 10); var row = UiKit.Row(14); row.AddChild(UiKit.Icon(p.State == PageState.Done ? "tick" : p.State == PageState.Record ? "medal" : p.Main ? "bell" : "scroll", 42)); var words = UiKit.Column(0); words.Alignment = BoxContainer.AlignmentMode.Center; words.AddChild(UiKit.Say(p.Title, 23, null, true, true));
                words.AddChild(UiKit.Say(p.State == PageState.Done ? "Done" : p.State == PageState.Record ? "Your records" : p.Tracked ? "Following now" : p.State == PageState.Offered ? "Not begun" : $"Level {p.Level}", 18, p.Tracked && p.State != PageState.Done ? UiKit.Gold : UiKit.Soft)); row.AddChild(words.Wide()); c.Body.AddChild(row);
                if (p.State == PageState.Done) row.Modulate = new(1, 1, 1, .6f); c.Chosen += () => { _at = p; _last = p.Id; Turn(); }; c.Pressed += Follow; list.AddChild(c); if (first is null || p.Id == _last || _last == "" && p.Tracked) first = c;
            }
        }
        var page = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }; page.AddChild((_page = UiKit.Column(12)).Wide()); AddChild(UiKit.Panel(28).With(page).At(550, 130, MathF.Min(900, Size.X - 550 - 44), high)); first!.GrabFocus();
    }
    void Follow() { if (_at is { State: PageState.Active, Tracked: false } p && Tell(Book.Track(p.Id), "ui.quest")) Host.Rebuild(); }
    void Turn()
    {
        foreach (var c in _page.GetChildren()) { _page.RemoveChild(c); c.QueueFree(); } if (_at is not { } p) return;
        _page.AddChild(UiKit.Say(p.Title, 36, UiKit.Gold, true, true)); if (p.State != PageState.Record) _page.AddChild(UiKit.Say($"{(p.Main ? "Main story" : "Side quest")}. Level {p.Level}{(p.Xp > 0 ? $". {p.Xp} XP" : "")}", 20, UiKit.Soft)); if (p.About != "") _page.AddChild(UiKit.Say(p.About, 24, null, false, true)); _page.AddChild(UiKit.Gap(0, 6));
        foreach (var s in p.Steps)
        {
            var row = UiKit.Row(14); row.AddChild(UiKit.Icon(s.Done ? "tick" : "empty", 30)); var words = UiKit.Say(s.Text, 24, s.Now ? UiKit.White : UiKit.Soft, true, true); row.AddChild(words); if (s.Need > 1) row.AddChild(UiKit.Say($"{Math.Min(s.Have, s.Need)} / {s.Need}", 24, s.Done ? UiKit.Soft : UiKit.Teal)); if (!s.Done && !s.Now) row.Modulate = new(1, 1, 1, .6f); _page.AddChild(row);
        }
    }
    public override (Act, string)[] Prompts() => _at is { State: PageState.Active, Tracked: false } ? [(Act.Accept, "Follow this"), (Act.Back, "Close")] : [(Act.Back, "Close")];
}
