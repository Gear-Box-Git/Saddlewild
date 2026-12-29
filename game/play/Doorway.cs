using System;
using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;
using Godot;
using Saddlewild.Net;
using Saddlewild.Sim.Net;

namespace Saddlewild.Game.Play;

/// <summary>Makes an open world reachable and writes the invite. It asks the home router, and nobody else, to pass the port on and for the address it is known by.
/// The router can take some seconds, so this happens beside the game.</summary>
public sealed class Doorway : IDisposable
{
    /// <summary>Half a day, so that a crash does not leave the port open for good. Asked for again before it runs out.</summary>
    const int Seconds = 43200;
    readonly int _port; readonly uint _key; readonly object _lock = new(); Upnp? _router; Invite _invite = null!; bool _closed, _asking; ulong _askedAt; string _state = "Asking your router to let friends in...";

    /// <summary>Null on a computer without a network.</summary>
    public string? Invite { get { lock (_lock) return _invite.Places.Count == 0 ? null : _invite.ToString(); } }
    /// <summary>For a friend who would rather type an address: this goes after it.</summary>
    public string KeyText => Sim.Net.Invite.KeyText(_key);
    /// <summary>Who the invite works for, in words for the player.</summary>
    public string State { get { lock (_lock) return _state; } }

    public Doorway(int port, uint key)
    {
        _port = port; _key = key; var near = HomeAddress.Local(); _invite = new(near is null ? [] : [new IPEndPoint(near, port)], key); Ask();
    }

    /// <summary>Whether the router has answered, or been given up on.</summary>
    public bool Ready { get; private set; }

    /// <summary>Call now and then: keeps the router's promise fresh.</summary>
    public void Tend() { if (!_asking && Time.GetTicksMsec() - _askedAt > Seconds * 500ul) Ask(); }

    void Ask()
    {
        _asking = true; _askedAt = Time.GetTicksMsec();
        Task.Run(() =>
        {
            IPAddress? far = null; Upnp? router = null;
            try
            {
                router = new Upnp(); if (router.Discover(2500) == (int)Upnp.UpnpResult.Success && router.GetGateway()?.IsValidGateway() == true
                    && (Passes(router, Seconds) || Passes(router, 0)) && IPAddress.TryParse(router.QueryExternalAddress(), out var told)) far = told;
            }
            catch (Exception e) { GD.PushWarning($"The router could not be asked: {e.Message}"); }
            lock (_lock)
            {
                _asking = false; Ready = true; if (_closed) { Shut(router); return; }
                if (far is null) { router?.Dispose(); router = null; }
                _router = router; if (far is not null && HomeAddress.IsPublic(far))
                {
                    var places = new List<IPEndPoint> { new(far, _port) }; foreach (var p in _invite.Places) if (places.Count < Sim.Net.Invite.MostPlaces && !p.Address.Equals(far)) places.Add(p);
                    _invite = new(places, _key); _state = "It works from anywhere.";
                }
                else _state = far is not null ? "It works on your home network only: your internet provider shares one address between many homes."
                    : "It works on your home network only: your router did not open the way.";
            }
        });
    }
    bool Passes(Upnp router, int seconds) => router.AddPortMapping(_port, _port, "Saddlewild", "UDP", seconds) == (int)Upnp.UpnpResult.Success;
    void Shut(Upnp? router) { try { router?.DeletePortMapping(_port, "UDP"); router?.Dispose(); } catch (Exception e) { GD.PushWarning(e.Message); } }

    /// <summary>Closes the port again. Waits a second at most, so that quitting is never held up by a slow router.</summary>
    public void Dispose()
    {
        Upnp? router; lock (_lock) { if (_closed) return; _closed = true; router = _router; _router = null; }
        if (router is not null) Task.Run(() => Shut(router)).Wait(1000);
    }
}
