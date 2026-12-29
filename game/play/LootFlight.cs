using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Saddlewild.Game.Models;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Items;
using Saddlewild.Sim.Mounts;

namespace Saddlewild.Game.Play;

/// <summary>Colours and names of items, shared by the field and the screens.</summary>
public static class ItemLooks
{
    static readonly Dictionary<CubeMaterial, Color> Cubes = new() { [CubeMaterial.Skysteel] = new("7cc4ff"), [CubeMaterial.Copper] = new("d9763a"), [CubeMaterial.Oak] = new("8a5a30"), [CubeMaterial.SaddleGold] = new("ffce4a") };
    static readonly Color[] Rarities = [new("e8ecf4"), new("8fe39a"), new("6fb6ff"), new("c79bff"), new("ffb43a")];
    public static Color Of(CubeMaterial m) => Cubes[m];
    public static Color Of(Rarity r) => Rarities[(int)r];
    public static Color Of(ItemDef d, Rarity r) => d.Kind switch { ItemKind.Cube => Of(d.Cube!.Value), ItemKind.Material => new("98a5b0"), ItemKind.Potion => new("ff5a6a"), ItemKind.Food or ItemKind.Meal => new("ff9a56"), _ => Of(r) };
    public static string Name(IContentDb content, string key) { foreach (var t in content.All<TextDef>()) if (t.Id.Value == key) return t.Text; return key; }
    /// <summary>A weapon as it is drawn: its own colours and the cubes placed on it.</summary>
    public static BoxModel Build(ItemDef weapon, IReadOnlyList<WeaponCube> cubes)
    {
        var m = BoxModel.Create(weapon.Model!, weapon.Colours?.ToDictionary(c => c.Key, c => new Color(c.Value)));
        if (cubes.Count > 0) m.SetCubes(cubes.Select(c => (new Vector3I(c.X, c.Y, c.Z), Of(c.Material)))); return m;
    }
}

/// <summary>How a mount is drawn: its breed and its tack. Both replace the palette colours they name. A model has the box groups "tack" (what every saddle shares), "barding" and "bell",
/// and groups for one choice only, such as "saddle.war", "bell.brass" or "breed.2"; tools/models/tack.py says more.</summary>
public static class TackLooks
{
    static readonly ContentDb Db = ContentDb.Load(); static readonly Dictionary<string, ItemDef> Tack = Db.All<ItemDef>().Where(d => d.Tack is not null).ToDictionary(d => d.Id.Value);
    static readonly Dictionary<string, BreedDef> Breeds = Db.All<BreedDef>().ToDictionary(b => $"mount.{b.Kind.ToString().ToLowerInvariant()}.{b.Number}");
    /// <param name="look">Null for a wild one, which wears nothing.</param>
    public static BoxModel Build(string model, TackLook? look, int breed = 0) { var (colours, hide) = Of(model, look, breed); return BoxModel.Create(model, colours, hide); }
    public static void Put(BoxModel on, TackLook? look, int breed = 0) { var (colours, hide) = Of(on.Data.Id, look, breed); on.Redress(colours, hide); }
    public static BreedDef? BreedOf(string model, int breed) => Breeds.GetValueOrDefault($"{model}.{breed}") ?? Breeds.GetValueOrDefault(model + ".0");
    static (Dictionary<string, Color>?, string[]) Of(string model, TackLook? look, int breed)
    {
        var ink = new Dictionary<string, Color>(); if (BreedOf(model, breed) is { } b) { breed = b.Number; foreach (var (k, c) in b.Colours) ink[k] = new(c); }
        var hide = new List<string>(); string[] worn = look is null ? ["", "", ""] : [look.Saddle == "" ? "plain" : Last(look.Saddle), Last(look.Barding), Last(look.Bell)];
        foreach (string g in BoxModel.GroupsOf(model))
        {
            int dot = g.IndexOf('.'); string slot = dot < 0 ? g : g[..dot], one = slot switch { "tack" or "saddle" => worn[0], "barding" => worn[1], "bell" => worn[2], "breed" => $"{breed}", _ => "-" };
            if (one == "-") continue; if (one == "" || dot >= 0 && Array.IndexOf(g[(dot + 1)..].Split('+'), one) < 0) hide.Add(g);
        }
        if (look is not null) foreach (string id in new[] { look.Saddle, look.Barding, look.Bell }) if (Tack.TryGetValue(id, out var d) && d.Colours is { } own) foreach (var (k, c) in own) ink[k] = new(c);
        return (ink.Count > 0 ? ink : null, [.. hide]);
    }
    static string Last(string id) => id[(id.LastIndexOf('.') + 1)..];
}

/// <summary>Loot leaps out of a fallen creature, hangs for a moment, then flies to the hero it belongs to.</summary>
public sealed partial class LootFlight : Node3D
{
    const float Hang = .5f, Fly = .38f;
    sealed class Bit { public required Node3D Node; public Vector3 From, Up; public float Age, Wait; public Action? Landed; }
    readonly List<Bit> _bits = []; SimRandom _r = new(21); static readonly Dictionary<Color, BoxMesh> Meshes = [];

    public void Toss(ItemDef def, Rarity rarity, int count, Vector3 at, Action landed)
    {
        var colour = ItemLooks.Of(def, rarity); int show = def.Made ? 1 : Math.Clamp(count, 1, 6);
        for (int i = 0; i < show; i++)
        {
            Node3D node;
            if (def.Model is not null) { var m = ItemLooks.Build(def, []); m.Position = new(0, -.4f, 0); node = new Node3D(); node.AddChild(m); }
            else { float s = def.Made ? .42f : .24f; if (!Meshes.TryGetValue(colour, out var mesh)) Meshes[colour] = mesh = new() { Size = Vector3.One, Material = new StandardMaterial3D { AlbedoColor = colour, EmissionEnabled = true, Emission = colour, EmissionEnergyMultiplier = .35f, Roughness = 1 } }; node = new MeshInstance3D { Mesh = mesh, Scale = Vector3.One * s }; }
            AddChild(node); node.Position = at; float a = _r.NextFloat() * Mathf.Tau, out_ = .7f + _r.NextFloat() * .9f;
            _bits.Add(new() { Node = node, From = at, Up = new(MathF.Cos(a) * out_, 1.1f + _r.NextFloat() * .6f, MathF.Sin(a) * out_), Wait = i * .06f, Landed = i == show - 1 ? landed : null });
        }
    }

    public void Step(float delta, Vector3 to)
    {
        for (int i = _bits.Count - 1; i >= 0; i--)
        {
            var b = _bits[i]; b.Age += delta; float t = b.Age - b.Wait; if (t < 0) continue;
            float rise = MathF.Min(1, t / (Hang * .6f)); var hung = b.From + b.Up * (1 - (1 - rise) * (1 - rise)) + Vector3.Up * MathF.Sin(t * 7) * .05f; float go = Mathf.Clamp((t - Hang) / Fly, 0, 1);
            b.Node.Position = hung.Lerp(to, go * go); b.Node.Rotation = new(t * 2.2f, t * 5, 0);
            if (go < 1) continue; b.Node.QueueFree(); _bits.RemoveAt(i); b.Landed?.Invoke();
        }
    }
}
