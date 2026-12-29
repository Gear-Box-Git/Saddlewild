using System;
using System.Globalization;
using Godot;
using Saddlewild.Net;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Net;
using Saddlewild.Sim.Save;

namespace Saddlewild.Game.Play;

/// <summary>What the next world should be: alone, open to friends, or someone else's. Kept while the scene is reloaded.
/// Options after "--": "--host [port]" (add "--invite" to let in only those with one), "--join" and an invite or address, "--name Ada", and for checks "--bot" and "--for seconds [picture.jpg]".</summary>
public static class Online
{
    public static string? Join { get; set; }
    public static int? HostPort { get; set; }
    /// <summary>What friends see. Chosen in the menu, never taken from the computer's account.</summary>
    public static string Name { get; set; } = "Rider";
    /// <summary>Who you play. Null until chosen, so the start screen asks once.</summary>
    public static Sim.Combat.HeroClass? Kind { get; set; }
    /// <summary>Something to tell the player once the next world opens.</summary>
    public static string? Notice { get; set; }
    /// <summary>The invite and the open port, while friends can join.</summary>
    public static Doorway? Door { get; private set; }
    /// <summary>A world opened from the command line lets in anyone with the address, for checks.</summary>
    static bool _anyone;
    public static bool Bot { get; private set; }
    public static float For { get; private set; }
    public static string? Picture { get; private set; }
    /// <summary>Who is being played, as last loaded or captured. Travels to a friend's world and back.</summary>
    public static CharacterSave? Character { get; set; }
    /// <summary>Which world is your own, so that you come home to where you stood.</summary>
    public static Guid Home { get; set; } = Guid.NewGuid();
    /// <summary>Start without a mount, beside a snared Emberjack: "--rescue", or a recording called "rescue".</summary>
    public static bool Rescue { get; private set; }
    /// <summary>Start on the beach with a Pondback: "--shore", or a recording called "shore".</summary>
    public static bool Shore { get; private set; }
    /// <summary>Start on a Hushwing over Fernreach: "--fly", or a recording called "fly".</summary>
    public static bool Fly { get; private set; }
    static bool _read;

    public static void ReadArguments()
    {
        if (_read) return;
        _read = true; var a = OS.GetCmdlineUserArgs(); string? After(string key, int skip = 1) { int i = Array.IndexOf(a, key); return i >= 0 && i + skip < a.Length && !a[i + skip].StartsWith("--", StringComparison.Ordinal) ? a[i + skip] : null; }
        Join = After("--join"); var kept = new ConfigFile(); kept.Load("user://options.cfg"); Name = After("--name") ?? (kept.GetValue("online", "name", "").AsString().Trim() is { Length: > 0 } n ? n : Name); Bot = Array.IndexOf(a, "--bot") >= 0; Rescue = Array.IndexOf(a, "--rescue") >= 0 || Array.IndexOf(a, "rescue") >= 0; Shore = Array.IndexOf(a, "--shore") >= 0 || Array.IndexOf(a, "shore") >= 0; Fly = Array.IndexOf(a, "--fly") >= 0 || Array.IndexOf(a, "fly") >= 0;
        if (Enum.TryParse<Sim.Combat.HeroClass>(After("--class"), true, out var kind)) Kind = kind;
        if (Array.IndexOf(a, "--host") >= 0) { _anyone = Array.IndexOf(a, "--invite") < 0; HostPort = int.TryParse(After("--host"), out int p) ? p : Protocol.DefaultPort; }
        if (float.TryParse(After("--for"), CultureInfo.InvariantCulture, out float s)) { For = s; Picture = After("--for", 2); }
    }

    /// <summary>The session to play, or null with a notice if someone else's world could not be reached.</summary>
    /// <param name="own">Makes the player's own world. The practice field if left out.</param>
    public static ISession Start(Func<(SimWorld, Sim.Actors.Hero)>? own = null)
    {
        if (Join is { } address)
        {
            Join = null;
            try { var (net, key) = UdpTransport.JoinBy(address); return new NetClient(net, new(Name, Character?.Class ?? Kind ?? default, Character, key)); } catch (System.IO.IOException e) { Notice = e.Message; }
        }
        SimWorld world; Sim.Actors.Hero hero;
        if (own is not null) (world, hero) = own(); else { (world, hero, _) = Shore ? ShoreField.Create(kind: Character?.Class ?? Kind ?? default) : Rescue ? RescueField.Create() : Fly ? FlightField.Create(kind: Character?.Class ?? Kind ?? default) : FirstField.Create(kind: Character?.Class ?? Kind ?? default); if (Character is { } c) HeroSave.Apply(hero, c, world, Home); }
        hero.Name = Name; world.Context.Loot = new((ulong)DateTime.UtcNow.Ticks); var host = new NetHost(world, hero) { WorldId = Home }; if (HostPort is not null) Open(host); return host;
    }

    /// <summary>Ends a session and keeps the character. Takes up to a second, while a friend's host sends the last of it.</summary>
    public static void Finish(ISession session)
    {
        if (session is NetHost { Me: { } me } host) Character = HeroSave.Capture(me, Character ?? CharacterSave.Fresh(Name, me.Class), host.WorldId, (Character?.PlayedSeconds ?? 0) + host.World.Context.Tick / (double)SimConst.TicksPerSecond);
        else if (session is NetClient client)
        {
            client.Leave(); long until = System.Environment.TickCount64 + 1000;
            while (client.State != SessionState.Ended && System.Environment.TickCount64 < until) { client.Step(default); System.Threading.Thread.Sleep(5); }
            Character = client.Character ?? Character;
        }
        session.Dispose(); Door?.Dispose(); Door = null;
    }

    /// <summary>Lets friends into the world being played. False with a notice if the port is taken.</summary>
    public static bool Open(NetHost host)
    {
        try { if (!_anyone) host.Key = Invite.NewKey(); host.Open(UdpTransport.Listen(HostPort ??= Protocol.DefaultPort)); if (!_anyone) Door = new(HostPort.Value, host.Key); return true; } catch (System.IO.IOException e) { Notice = e.Message; HostPort = null; return false; }
    }
}
