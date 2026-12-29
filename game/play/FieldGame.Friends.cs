using System.Collections.Generic;
using Godot;
using Saddlewild.Game.Ui;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Items;
using Saddlewild.Sim.Net;

namespace Saddlewild.Game.Play;

/// <summary>Who is here, who may come in, and trading.</summary>
public sealed partial class FieldGame
{
    readonly Dictionary<EntityId, uint> _asking = []; bool _walkedOff;          // left, but the host has not heard yet

    Friends MeetFriends()
    {
        var f = new Friends { Joined = _session is NetClient, IsOpen = _session is NetHost { IsOpen: true }, Riders = Riders, Invite = () => Online.Door is { } d ? new(d.Invite, d.KeyText, d.State) : null };
        f.Open += OpenToFriends; f.Join += a => { Online.HostPort = null; Online.Join = a; Leave(null); }; f.Leave += () => Leave(null);
        f.Named += n => { Online.Name = n; if (_session is NetHost) _hero.Name = n; }; f.Removed += r => (_session as NetHost)?.Dismiss(r.Id); f.Said += c => _session.Do(c); return f;
    }
    IReadOnlyList<Rider> Riders()
    {
        var all = new List<Rider>(); foreach (var a in _world.Context.Actors) if (a is Hero h && h != _hero) all.Add(new(h.Id, h.Name, h.Level, (h.Feet - _hero.Feet).Length() < TradeSystem.Reach, _asking.TryGetValue(h.Id, out uint until) && _world.Context.Tick < until)); return all;
    }
    string NameOf(EntityId id) => _world.Context.Find(id) is Hero h ? h.Name : "Your friend";

    /// <summary>What the host says about trades. Each is told only to the player it is for.</summary>
    void HearTrade(ISimEvent e)
    {
        switch (e)
        {
            case TradeAsked a when a.Hero == _hero.Id: _asking[a.From] = _world.Context.Tick + (uint)(TradeSystem.AskSeconds * SimConst.TicksPerSecond); _sound.Play("ui.accept"); _hud.Banner($"{NameOf(a.From)} wants to trade", "Open the menu, then Friends, to answer"); break;
            case TradeTable t when t.Hero == _hero.Id && !_walkedOff: { bool fresh = _friends.Table is null; _asking.Remove(t.With); _friends.Table = t; _friends.TradingWith = NameOf(t.With); if (fresh) _menu.Open("Trade"); break; }
            case TradeEnded t when t.Hero == _hero.Id: _friends.Table = null; _walkedOff = false; if (_menu.Name0 == "Trade") _menu.Close(); _sound.Play(t.Made ? "ui.loot" : "ui.back"); _hud.Banner(t.Made ? $"Traded with {_friends.TradingWith}" : t.Why, ""); break;
        }
    }
    /// <summary>Leaving the page, however that came about, ends the trade.</summary>
    void MindTrade() { if (_friends.Table is not null && _menu.Current is not TradeScreen) { _friends.Table = null; _walkedOff = true; _session.Do(new LeaveTrade()); } }
}
