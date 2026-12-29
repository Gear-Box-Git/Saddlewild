using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Saddlewild.Sim.Core;

namespace Saddlewild.Game.Play;

/// <summary>One thing the player can do. Button is what the rules see, or none for walking and menus.</summary>
/// <param name="Key">Usual key: a Godot key name, or Mouse1 to Mouse9.</param>
/// <param name="Pad">Usual pad button: A B X Y LB RB LT RT L3 R3 UP DOWN LEFT RIGHT VIEW, or empty.</param>
public sealed record GameControl(string Id, string Name, string Group, Buttons Button, string Key, string Pad);

/// <summary>Which key and pad button does what. Knows nothing of Godot, so the tests can check it.
/// No two controls share a button, except Interact and Potion, which one pad button can hold as a tap and a long press.</summary>
public sealed class ControlMap
{
    static GameControl C(Buttons b, string name, string group, string key, string pad) => new(b.ToString(), name, group, b, key, pad);
    public static readonly GameControl[] All =
    [
        new("Forward", "Forward", "Moving", 0, "W", ""), new("Back", "Back", "Moving", 0, "S", ""), new("Left", "Left", "Moving", 0, "A", ""), new("Right", "Right", "Moving", 0, "D", ""),
        C(Buttons.Jump, "Jump", "Moving", "Space", "A"), C(Buttons.Dodge, "Dodge, or saddle skill", "Moving", "Shift", "LB"), C(Buttons.Walk, "Walk", "Moving", "Ctrl", "L3"),
        C(Buttons.Attack, "Attack", "Fighting", "Mouse1", "X"), C(Buttons.Skill1, "Defence skill", "Fighting", "Mouse2", "Y"), C(Buttons.Skill2, "Second skill, or leap off", "Fighting", "Q", "B"),
        C(Buttons.Skill3, "Third skill", "Fighting", "E", "RB"), C(Buttons.Skill4, "Fourth skill", "Fighting", "R", "RT"), C(Buttons.AltSkill, "Second skill while riding", "Fighting", "F", "LT"),
        C(Buttons.Whistle, "Whistle, or step off", "Mounts", "V", "UP"), C(Buttons.SwapPrev, "Last mount", "Mounts", "Z", "LEFT"), C(Buttons.SwapNext, "Next mount", "Mounts", "X", "RIGHT"),
        C(Buttons.Interact, "Interact", "Other", "G", "DOWN"), C(Buttons.Potion, "Drink a potion", "Other", "1", "DOWN"),
        new("Bag", "Open the bag", "Other", 0, "I", "VIEW"), new("Skills", "Open skills", "Other", 0, "K", ""), new("Journal", "Open the journal", "Other", 0, "J", ""), new("Map", "Open the map", "Other", 0, "M", ""),
    ];
    static readonly Dictionary<string, GameControl> ById = All.ToDictionary(c => c.Id);
    /// <summary>These always open the menu, so nobody can lock themselves out of the settings.</summary>
    public const string MenuKey = "Escape", MenuPad = "MENU";

    readonly Dictionary<string, string> _keys = All.ToDictionary(c => c.Id, c => c.Key), _pads = All.ToDictionary(c => c.Id, c => c.Pad);
    Dictionary<string, string> Side(bool pad) => pad ? _pads : _keys;

    public string Code(string id, bool pad) => Side(pad)[id];
    public string Code(Buttons b, bool pad) => Side(pad).GetValueOrDefault(b.ToString(), "");
    /// <summary>One pad button serves both: a tap interacts, a long press drinks.</summary>
    public bool TapAndHold => _pads["Interact"] != "" && _pads["Interact"] == _pads["Potion"];
    static bool MayShare(string a, string b, bool pad) => pad && (a, b) is ("Interact", "Potion") or ("Potion", "Interact");

    /// <summary>Gives a control a new button. Whatever held it takes the old one, so nothing is ever lost.</summary>
    /// <returns>Why it was refused, or null. Swapped names what changed places.</returns>
    public string? Bind(string id, string code, bool pad, out string? swapped)
    {
        swapped = null; var side = Side(pad); string old = side[id];
        if (code == (pad ? MenuPad : MenuKey)) return "That one always opens the menu";
        if (code == "" || code == old) return null;
        var holders = All.Where(c => c.Id != id && side[c.Id] == code && !MayShare(id, c.Id, pad)).ToArray();
        // An empty place cannot be traded for something the player needs.
        if (holders.Length > 0 && old == "") return $"{Short(holders[0])} uses that. Change it first";
        // The other half of a shared button stays put, so the old button is still in use there.
        if (holders.Length > 0 && All.Any(c => c.Id != id && side[c.Id] == old && !holders.All(h => MayShare(h.Id, c.Id, pad)))) return $"{Short(holders[0])} uses that. Change it first";
        foreach (var h in holders) side[h.Id] = old;
        side[id] = code; if (holders.Length > 0) swapped = string.Join(" and ", holders.Select(Short)); return null;
    }
    static string Short(GameControl c) => c.Name.Split(',')[0];
    public void Reset() { foreach (var c in All) (_keys[c.Id], _pads[c.Id]) = (c.Key, c.Pad); }

    sealed record Saved([property: JsonPropertyName("keys")] Dictionary<string, string>? Keys, [property: JsonPropertyName("pad")] Dictionary<string, string>? Pad);
    public string ToJson() => JsonSerializer.Serialize(new Saved(_keys, _pads), new JsonSerializerOptions { WriteIndented = true });

    /// <summary>Reads a saved file, or the flat list of keys that 0.1 used. Anything that would leave two controls on one button is ignored.</summary>
    /// <returns>False if it could not be read; the usual controls are then in place.</returns>
    public bool Read(string json)
    {
        Reset();
        try
        {
            using var doc = JsonDocument.Parse(json); bool split = doc.RootElement.TryGetProperty("keys", out _) || doc.RootElement.TryGetProperty("pad", out _);
            var s = split ? doc.RootElement.Deserialize<Saved>()! : new(doc.RootElement.Deserialize<Dictionary<string, string>>(), null);
            Take(s.Keys, false); Take(s.Pad, true); return true;
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException) { Reset(); return false; }
    }
    void Take(Dictionary<string, string>? from, bool pad)
    {
        if (from is null) return; var side = Side(pad); var want = new Dictionary<string, string>(side);
        foreach (var (id, code) in from) if (ById.TryGetValue(id, out var c) && code is not null && (code != "" || (pad ? c.Pad : c.Key) == "") && code != (pad ? MenuPad : MenuKey)) want[id] = code;
        bool clash = want.Any(a => a.Value != "" && want.Any(b => b.Key != a.Key && b.Value == a.Value && !MayShare(a.Key, b.Key, pad)));
        if (!clash) foreach (var (id, code) in want) side[id] = code;
    }
}
