using System;
using System.Collections.Generic;
using Godot;
using Saddlewild.Game.Play;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Items;

namespace Saddlewild.Game.Ui;

/// <summary>Someone else in this world.</summary>
/// <param name="Near">Close enough to trade.</param>
/// <param name="Asking">They have asked to trade.</param>
public sealed record Rider(EntityId Id, string Name, int Level, bool Near, bool Asking);
/// <summary>How friends get in. Text is null while there is no network.</summary>
public sealed record Welcome(string? Text, string Key, string State);

/// <summary>What the menu needs from online play. The game answers the events.</summary>
public sealed class Friends
{
    /// <summary>Whether this is someone else's world, and whether friends may join this one.</summary>
    public bool Joined { get; set; } public bool IsOpen { get; set; }
    public Func<IReadOnlyList<Rider>> Riders { get; init; } = () => []; public Func<Welcome?> Invite { get; init; } = () => null;
    /// <summary>What lies on the table, while trading.</summary>
    public TradeTable? Table { get; set; } public string TradingWith { get; set; } = "";
    public event Action? Open, Leave; public event Action<string>? Join, Named; public event Action<Rider>? Removed; public event Action<IHeroCommand>? Said;
    public void AskOpen() => Open?.Invoke(); public void AskLeave() => Leave?.Invoke(); public void AskJoin(string told) => Join?.Invoke(told); public void Name(string name) => Named?.Invoke(name);
    public void Remove(Rider who) => Removed?.Invoke(who); public void Say(IHeroCommand what) => Said?.Invoke(what);
}

/// <summary>Your name, letting friends in, joining one, and who is here.</summary>
public sealed partial class FriendScreen : Screen
{
    Card _first = null!; const float Wide = 640; string _shown = ""; EntityId _sure;
    public override void Build()
    {
        AddChild(UiKit.Backdrop()); AddChild(UiKit.Title("Play with friends").At(44, 36)); var list = UiKit.Column(14); AddChild(UiKit.Panel(24, hug: true).With(list).At(44, 130, Wide + 48)); var f = Host.Friends; _shown = State(); bool open = false;
        if (f.Joined) { list.AddChild(UiKit.Say("You are in a friend's world. What you earn stays yours.", 24, null, true, true)); list.AddChild(_first = Card.Line("Go back to my own world", Wide, () => { Host.Close(); f.AskLeave(); })); }
        else if (f.IsOpen)
        {
            open = true; list.AddChild(UiKit.Say("Friends can join you now", 28, UiKit.Gold)); var w = f.Invite();
            if (w?.Text is { } text)
            {
                list.AddChild(UiKit.Say("Send them this invite, and only to people you trust:", 22, null, true, true)); list.AddChild(UiKit.Say(text, 24, UiKit.Teal, true, true)); list.AddChild(_first = Card.Line("Copy the invite", Wide, () => { DisplayServer.ClipboardSet(text); Sound("ui.accept"); Host.Say("Copied. Paste it into a message"); }));
                list.AddChild(UiKit.Say($"{w.State} A friend can also type your address, a space, and the key {w.Key}. The port is {Online.HostPort}.", 20, UiKit.Soft, true, true));
            }
            else { list.AddChild(UiKit.Say($"The port is {Online.HostPort}.", 22, UiKit.Soft, true, true)); list.AddChild(_first = Card.Line("Keep riding", Wide, Host.Close)); }
        }
        else { list.AddChild(_first = Card.Line("Let friends join", Wide, f.AskOpen)); list.AddChild(UiKit.Say("Up to three can join. The world will not pause while they can.", 21, UiKit.Soft, true, true)); }
        list.AddChild(UiKit.Say("Your name", 24, UiKit.Gold)); var name = Box(Host.Options.Words("name") is { Length: > 0 } n ? n : Online.Name, "Rider", Sim.Net.Protocol.MaxNameLength); list.AddChild(name);
        name.TextChanged += t => { Host.Options.SetWords("name", t); f.Name(t.Trim() is { Length: > 0 } s ? s : "Rider"); };
        if (!f.Joined && !open)
        {
            list.AddChild(UiKit.Say("Join a friend", 24, UiKit.Gold)); var told = Box(Host.Options.Words("address"), "Paste their invite, or type an address", 160); list.AddChild(told);
            // An invite is good for one evening and holds a friend's address, so it is not kept.
            void Go() { string a = told.Text.Trim(); if (a == "") { Tell("Paste your friend's invite first"); told.GrabFocus(); return; } if (!Sim.Net.Invite.TryRead(a, out _)) Host.Options.SetWords("address", a); Host.Close(); f.AskJoin(a); }
            told.TextSubmitted += _ => Go(); list.AddChild(Card.Line("Join", Wide, Go));
        }
        Here(f); _first.GrabFocus();
    }
    void Here(Friends f)
    {
        var all = f.Riders(); if (all.Count == 0) return; float wide = Size.X - 44 - (Wide + 48) - 24 - 44 - 48; var list = UiKit.Column(12); AddChild(UiKit.Panel(24, hug: true).With(list).At(44 + Wide + 48 + 24, 130, wide + 48)); list.AddChild(UiKit.Say("Riding with you", 28, UiKit.Gold));
        foreach (var r in all)
        {
            list.AddChild(UiKit.Say($"{r.Name}, level {r.Level}", 26, null, true, true)); if (r.Asking) list.AddChild(UiKit.Say("Wants to trade with you", 21, UiKit.Teal, true, true));
            var row = UiKit.Row(12); list.AddChild(row); float each = f.Joined ? wide : (wide - 12) / 2;
            row.AddChild(Card.Line(r.Asking ? $"Trade with {r.Name}" : "Ask to trade", each, () => { if (!r.Near) { Tell("Stand closer to trade"); return; } f.Say(new AskToTrade(r.Id)); Sound("ui.accept"); Host.Close(); }));
            if (f.Joined) continue;
            row.AddChild(Card.Line("Remove", each, () => { if (_sure != r.Id) { _sure = r.Id; Sound("ui.move"); Host.Say($"Press again to send {r.Name} home. They keep everything"); return; } f.Remove(r); Sound("ui.accept"); }));
        }
    }
    /// <summary>People come and go, and the router answers, while this is open. A name being written is left alone.</summary>
    string State() { var f = Host.Friends; return string.Join('|', f.Riders()) + f.Invite(); }
    public override void _Process(double step) { if (GetViewport().GuiGetFocusOwner() is not LineEdit && State() != _shown) Host.Rebuild(); }
    static LineEdit Box(string text, string hint, int most)
    {
        var e = new LineEdit { Text = text, PlaceholderText = hint, MaxLength = most, CustomMinimumSize = new(Wide, 56 * MathF.Max(1, UiKit.Scale)), SelectAllOnFocus = true }; e.AddThemeFontOverride("font", UiKit.Bold); e.AddThemeFontSizeOverride("font_size", UiKit.Size(24)); var calm = UiKit.Box(UiKit.Dark, 14, 12); calm.ContentMarginLeft = 20; e.AddThemeStyleboxOverride("normal", calm); e.AddThemeStyleboxOverride("focus", UiKit.Box(new(0, 0, 0, 0), 14, 0, UiKit.Gold)); return e;
    }
    public override bool Do(Act act) { if (act == Act.Back && GetViewport().GuiGetFocusOwner() is LineEdit) { _first.GrabFocus(); return true; } return false; }
}
