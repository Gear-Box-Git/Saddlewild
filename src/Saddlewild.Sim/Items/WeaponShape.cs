using System.Collections.Concurrent;
using System.Text.Json;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Items;

public readonly record struct Cell(int X, int Y, int Z)
{
    public static readonly Cell[] Sides = [new(1, 0, 0), new(-1, 0, 0), new(0, 1, 0), new(0, -1, 0), new(0, 0, 1), new(0, 0, -1)];
    public static Cell operator +(Cell a, Cell b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    public static Cell Of(in WeaponCube c) => new(c.X, c.Y, c.Z);
}

/// <summary>The cells a bare weapon fills, read from the model that is drawn, and where cubes may be added to it.</summary>
public sealed class WeaponShape
{
    /// <summary>How many cells out from the bare weapon a cube may sit, so nobody carries a five metre pole.</summary>
    public const int Reach = 4;
    static readonly ConcurrentDictionary<string, WeaponShape> Known = new();
    readonly HashSet<Cell> _cells = [], _near = [], _clear = [];

    /// <summary>Filled by the weapon itself.</summary>
    public IReadOnlySet<Cell> Cells => _cells;
    /// <summary>True if a cube could ever sit here, whatever else has been placed.</summary>
    public bool CanHold(Cell c) => _near.Contains(c);
    /// <summary>True for space a hand or a bowstring needs.</summary>
    public bool KeptClear(Cell c) => _clear.Contains(c);

    public static WeaponShape Of(string model, IContentDb content) => Known.GetOrAdd(model, m => new(m, content.Get<WeaponFrameDef>(new(m))));

    WeaponShape(string model, WeaponFrameDef frame)
    {
        using var file = typeof(WeaponShape).Assembly.GetManifestResourceStream($"models/{model}.json") ?? throw new KeyNotFoundException($"no weapon model called '{model}'");
        using var doc = JsonDocument.Parse(file); if (!doc.RootElement.GetProperty("grid").GetBoolean()) throw new InvalidDataException($"{model} is not on the cube grid");
        foreach (var b in doc.RootElement.GetProperty("boxes").EnumerateArray())
            if (b[0].GetInt32() == 0) Fill(_cells, [.. Enumerable.Range(1, 6).Select(i => b[i].GetInt32())]);       // other bones move, such as a bowstring
        foreach (var b in frame.KeepClear) Fill(_clear, b);
        var edge = new List<Cell>(_cells); var seen = new HashSet<Cell>(_cells);
        for (int i = 0; i < Reach; i++)
        {
            var next = new List<Cell>();
            foreach (var c in edge) foreach (var s in Cell.Sides) if (seen.Add(c + s)) { next.Add(c + s); if (!_clear.Contains(c + s)) _near.Add(c + s); }
            edge = next;
        }
    }
    static void Fill(HashSet<Cell> into, int[] b)
    {
        for (int x = 0; x < b[3]; x++) for (int y = 0; y < b[4]; y++) for (int z = 0; z < b[5]; z++) into.Add(new(b[0] + x, b[1] + y, b[2] + z));
    }

    /// <summary>Splits cubes into those that hold on to the weapon, directly or through each other, and those that do not.</summary>
    public (List<WeaponCube> Held, List<WeaponCube> Loose) Settle(IEnumerable<WeaponCube> cubes)
    {
        var left = new Dictionary<Cell, WeaponCube>(); var loose = new List<WeaponCube>(); var held = new List<WeaponCube>(); var edge = new Queue<Cell>();
        foreach (var c in cubes) if (!CanHold(Cell.Of(c)) || !left.TryAdd(Cell.Of(c), c)) loose.Add(c);
        foreach (var at in left.Keys.ToArray()) if (Cell.Sides.Any(s => _cells.Contains(at + s))) Hold(at);
        while (edge.TryDequeue(out var at)) foreach (var s in Cell.Sides) Hold(at + s);
        loose.AddRange(left.Values); return (held, loose);
        void Hold(Cell at) { if (left.Remove(at, out var c)) { held.Add(c); edge.Enqueue(at); } }
    }

    public string? WhyNot(IReadOnlyList<WeaponCube> placed, Cell at)
    {
        if (_cells.Contains(at)) return "the weapon is in the way";
        if (_clear.Contains(at)) return "that space must stay clear";
        if (!_near.Contains(at)) return "too far from the weapon";
        foreach (var c in placed) if (Cell.Of(c) == at) return "a cube is already there";
        foreach (var s in Cell.Sides) { if (_cells.Contains(at + s)) return null; foreach (var c in placed) if (Cell.Of(c) == at + s) return null; }
        return "it must touch the weapon";
    }
}
