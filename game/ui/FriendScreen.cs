using System;
using Godot;
using Saddlewild.Game.Play;

namespace Saddlewild.Game.Ui;

/// <summary>What the menu needs from online play. The game answers the events.</summary>
public sealed class Friends
{
    /// <summary>Whether this is someone else's world, and whether friends may join this one.</summary>
    public bool Joined { get; set; } public bool IsOpen { get; set; }
    public event Action? Open, Leave; public event Action<string>? Join, Named;
    public void AskOpen() => Open?.Invoke(); public void AskLeave() => Leave?.Invoke(); public void AskJoin(string address) => Join?.Invoke(address); public void Name(string name) => Named?.Invoke(name);
}

/// <summary>Your name, letting friends in, and joining one.</summary>
public sealed partial class FriendScreen : Screen
{
    Card _first = null!; const float Wide = 640;
    public override void Build()
    {
        AddChild(UiKit.Backdrop()); AddChild(UiKit.Title("Play with friends").At(44, 36)); var list = UiKit.Column(14); AddChild(UiKit.Panel(24, hug: true).With(list).At(44, 130, Wide + 48)); var f = Host.Friends;
        if (f.Joined) { list.AddChild(UiKit.Say("You are in a friend's world. What you earn stays yours.", 24, null, true, true)); list.AddChild(_first = Card.Line("Go back to my own world", Wide, () => { Host.Close(); f.AskLeave(); })); }
        else if (f.IsOpen) { list.AddChild(UiKit.Say("Friends can join you now", 28, UiKit.Gold)); list.AddChild(UiKit.Say($"Give them this computer's address. The port is {Online.HostPort}. The world does not pause while friends can join.", 24, null, true, true)); list.AddChild(_first = Card.Line("Keep riding", Wide, Host.Close)); }
        else { list.AddChild(_first = Card.Line("Let friends join", Wide, f.AskOpen)); list.AddChild(UiKit.Say("Up to three can join. The world will not pause while they can.", 21, UiKit.Soft, true, true)); }
        list.AddChild(UiKit.Say("Your name", 24, UiKit.Gold)); var name = Box(Host.Options.Words("name") is { Length: > 0 } n ? n : Online.Name, "Rider", Sim.Net.Protocol.MaxNameLength); list.AddChild(name);
        name.TextChanged += t => { Host.Options.SetWords("name", t); f.Name(t.Trim() is { Length: > 0 } s ? s : "Rider"); };
        if (!f.Joined)
        {
            list.AddChild(UiKit.Say("Join a friend", 24, UiKit.Gold)); var address = Box(Host.Options.Words("address"), "Their address", 120); list.AddChild(address);
            void Go() { string a = address.Text.Trim(); if (a == "") { Tell("Write your friend's address first"); address.GrabFocus(); return; } Host.Options.SetWords("address", a); Host.Close(); f.AskJoin(a); } address.TextSubmitted += _ => Go(); list.AddChild(Card.Line("Join", Wide, Go));
        }
        _first.GrabFocus();
    }
    static LineEdit Box(string text, string hint, int most)
    {
        var e = new LineEdit { Text = text, PlaceholderText = hint, MaxLength = most, CustomMinimumSize = new(Wide, 56 * MathF.Max(1, UiKit.Scale)), SelectAllOnFocus = true }; e.AddThemeFontOverride("font", UiKit.Bold); e.AddThemeFontSizeOverride("font_size", UiKit.Size(24)); var calm = UiKit.Box(UiKit.Dark, 14, 12); calm.ContentMarginLeft = 20; e.AddThemeStyleboxOverride("normal", calm); e.AddThemeStyleboxOverride("focus", UiKit.Box(new(0, 0, 0, 0), 14, 0, UiKit.Gold)); return e;
    }
    public override bool Do(Act act) { if (act == Act.Back && GetViewport().GuiGetFocusOwner() is LineEdit) { _first.GrabFocus(); return true; } return false; }
}
