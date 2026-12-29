using System;
using Godot;

namespace Saddlewild.Game.Ui;

/// <summary>What the menu needs to know to ring a dungeon awake. The game fills it in when the bell is touched.</summary>
/// <param name="Deepest">The deepest toll on offer.</param>
/// <param name="Done">The deepest one managed so far.</param>
/// <param name="Best">Best time in hundredths of a second, or null.</param>
public sealed record TollOffer(string Place, int Deepest, int Done, int? Best, float ParMinutes, Func<int, int> LevelAt, Action<int> Ring);

/// <summary>How many times to ring: each toll makes everything inside a level stronger, and what it leaves behind better.</summary>
public sealed partial class TollScreen : Screen
{
    public override bool Covers => false;
    public override void Build()
    {
        var dim = new ColorRect { Color = new(UiKit.Dark, .55f), MouseFilter = MouseFilterEnum.Ignore }; dim.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(dim); if (Host.Toll is not { } t) return;
        AddChild(UiKit.Title(t.Place).At(44, 36)); const float wide = 520; var list = UiKit.Column(10); list.AddChild(UiKit.Say("The bell remembers everyone who was here. Ring it, and they will be again.", 23, null, false, true)); list.AddChild(UiKit.Gap(0, 4)); Card? last = null;
        var rows = UiKit.Column(10); var scroll = new ScrollContainer { FollowFocus = true, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, CustomMinimumSize = new(wide, MathF.Min(Size.Y - 460 * MathF.Max(1, UiKit.Scale), t.Deepest * 74 * MathF.Max(1, UiKit.Scale) - 10)) }; scroll.AddChild(rows.Wide());
        for (int n = 1; n <= t.Deepest; n++)
        {
            int toll = n; var c = new Card(new(wide - 14, 64 * MathF.Max(1, UiKit.Scale)), null, 10); var row = UiKit.Row(14); row.AddChild(UiKit.Icon("bell", 40)); row.AddChild(UiKit.Say($"Toll {n}", 25).Wide()); row.AddChild(UiKit.Say($"Level {t.LevelAt(n)}", 22, UiKit.Teal)); if (n <= t.Done) row.AddChild(UiKit.Icon("tick", 30)); else row.AddChild(UiKit.Gap(30, 0));
            c.Body.AddChild(row); c.Pressed += () => { Host.Close(); t.Ring(toll); }; rows.AddChild(c); last = c;
        }
        list.AddChild(scroll); list.AddChild(UiKit.Gap(0, 4)); list.AddChild(UiKit.Say($"Be through in {t.ParMinutes:0} minutes for a second prize.{(t.Best is { } b ? $" Your best is {AfterCard.Clock(b / 100f, false)}." : "")}", 21, UiKit.Gold, true, true));
        if (t.Deepest < 10) list.AddChild(UiKit.Say("Beat the deepest toll, and the bell will ring once more.", 20, UiKit.Soft, false, true)); AddChild(UiKit.Panel(24, hug: true).With(list).At(44, 140, wide + 48)); last?.GrabFocus();
    }
    public override (Act, string)[] Prompts() => [(Act.Accept, "Ring"), (Act.Back, "Leave it be")];
    public override bool Do(Act act) => act is Act.Prev or Act.Next;
}
