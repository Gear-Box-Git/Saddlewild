using System.Numerics;
using System.Text.Json;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Content; using Saddlewild.Sim.Core; using Saddlewild.Sim.Mounts; using Saddlewild.Sim.World;
using Xunit;

public class BreedTests
{
    static readonly ContentDb Db = ContentDb.Load();

    [Fact] public void EveryKindHasFourNamedBreeds()
    {
        var all = Db.All<BreedDef>(); Assert.Equal(16, all.Count);
        foreach (var kind in Enum.GetValues<MountKind>())
        {
            var of = all.Where(b => b.Kind == kind).OrderBy(b => b.Number).ToList(); Assert.Equal([0, 1, 2, 3], of.Select(b => (int)b.Number)); Assert.Empty(of[0].Colours);
            foreach (var b in of) { Assert.NotEqual(b.NameKey, Db.Text(b.NameKey)); Assert.NotEqual(b.AboutKey, Db.Text(b.AboutKey)); Assert.Same(b, MountRules.BreedOf(Db, kind, b.Number)); }
            Assert.Same(of[0], MountRules.BreedOf(Db, kind, 99));
        }
    }

    /// <summary>A misspelt colour would change nothing, and nobody would notice.</summary>
    [Fact] public void BreedColoursAreInTheModel()
    {
        string root = AppContext.BaseDirectory; while (!File.Exists(Path.Combine(root, "Saddlewild.sln"))) root = Path.GetDirectoryName(root)!;
        foreach (var b in Db.All<BreedDef>())
        {
            using var model = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "game", "models", $"mount.{b.Kind.ToString().ToLowerInvariant()}.json"))); var palette = model.RootElement.GetProperty("palette").EnumerateArray().Select(c => c.GetProperty("name").GetString()).ToHashSet();
            foreach (var (name, colour) in b.Colours) { Assert.True(palette.Contains(name), $"{b.Id} colours {name}, which the model lacks"); Assert.Matches("^#[0-9a-f]{6}$", colour); }
        }
    }

    /// <summary>The map tells players where each breed lives, so one must live there, on open dry ground and out of reach of the packs.</summary>
    [Fact] public void EveryBreedLivesWhereTheMapSays()
    {
        var w = Story.Open(FirstField.Seed); var bad = new List<string>(); var packs = Db.All<PackDef>(); var seen = new HashSet<(MountKind, int)>();
        foreach (var (kind, breed, at) in w.Taming.Homes)
        {
            var b = MountRules.BreedOf(Db, kind.Kind, breed); var region = Db.All<LocationDef>().MinBy(l => Vector2.DistanceSquared(l.Centre, new(at.X, at.Z)))!.Region; if (region == b.Region) seen.Add((kind.Kind, breed));
            float lowest = float.MaxValue, highest = float.MinValue; for (int i = 0; i < 9; i++) { float y = w.OnGround(at.X + i % 3 * 1.5f - 1.5f, at.Z + i / 3 * 1.5f - 1.5f).Y; (lowest, highest) = (MathF.Min(lowest, y), MathF.Max(highest, y)); }
            if (!kind.Swims && lowest < w.Terrain.WaterLevel) bad.Add($"{b.Id} at {at} is in water"); if (!kind.Swims && highest - lowest > 3) bad.Add($"{b.Id} at {at} has {highest - lowest:0.0} m of slope");
            if (breed > 0 && packs.MinBy(p => Vector2.Distance(p.Centre, new(at.X, at.Z))) is { } near && Vector2.Distance(near.Centre, new(at.X, at.Z)) < 20) bad.Add($"{b.Id} at {at} lives among {near.Id}");
        }
        foreach (var b in Db.All<BreedDef>()) if (!seen.Contains((b.Kind, b.Number))) bad.Add($"no wild {b.Id} in {b.Region}"); Assert.True(bad.Count == 0, string.Join("\n", bad));
    }

    [Fact] public void ABreedLastsFromTheWildToTheSave()
    {
        var w = new SimWorld(7); var h = w.AddHero(HeroClass.Warden, 3, w.OnGround(0, 4)); var wild = w.AddWild("mount.emberjack", 0, -1, 3, breed: 2); Assert.Equal(2, wild.Breed); Pantry.Give(w.Context, h, wild.Kind.Food, 4, default);
        for (int i = 0; i < 1800 && h.Companion is null; i++) { h.Input = new(w.Context.Tick, i < 3 ? Buttons.Interact : 0, default, 0, 0); w.Step(); } Assert.Equal(2, h.Companion!.Breed); Assert.Equal(2, h.Stable[0].Breed);
        var save = Saddlewild.Sim.Save.HeroSave.Capture(h, Saddlewild.Sim.Save.CharacterSave.Fresh("Wren", HeroClass.Warden), Guid.Empty, 0); save = save with { Stable = [save.Stable[0], save.Stable[0] with { Id = Guid.NewGuid(), Breed = 77 }] };
        var other = new SimWorld(7); var k = other.AddHero(HeroClass.Warden, 1, other.OnGround(0, 4)); Saddlewild.Sim.Save.HeroSave.Apply(k, save, other, Guid.Empty); Assert.Equal(2, k.Companion!.Breed); Assert.Equal([2, 0], k.Stable.Select(m => (int)m.Breed));
    }

    /// <summary>Nobody should have to ride a breed they like less.</summary>
    [Fact] public void ABreedNeverChangesWhatAMountCanDo()
    {
        var w = new SimWorld(7); foreach (var d in Db.All<MountDef>()) { var all = Enumerable.Range(0, 4).Select(b => MountRules.Create(w.Context, d.Id, 9, w.OnGround(0, 0), 0, breed: b)).ToList(); Assert.All(all, m => { Assert.Same(all[0].Tuning, m.Tuning); Assert.Equal(all[0].MaxHealth, m.MaxHealth); Assert.Equal(all[0].HalfWidth, m.HalfWidth); }); }
    }
}
