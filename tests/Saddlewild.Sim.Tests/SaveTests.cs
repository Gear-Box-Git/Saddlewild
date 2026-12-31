using System.Numerics; using System.Reflection; using System.Text; using System.Text.Json.Nodes;
using Saddlewild.Sim.Actors; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Core; using Saddlewild.Sim.Items; using Saddlewild.Sim.Mounts; using Saddlewild.Sim.Save;
using Xunit;
public sealed class SaveTests : IDisposable
{
    readonly string _folder = Path.Combine(Path.GetTempPath(), "saddlewild-" + Guid.NewGuid().ToString("N"));
    SaveFiles<CharacterSave> Files() => new(SaveFormats.Character, _folder, s => s.Id);
    public void Dispose() { if (Directory.Exists(_folder)) Directory.Delete(_folder, true); }
    string[] Copies(Guid id) => [.. Directory.GetFiles(Path.Combine(_folder, id.ToString("N")), "*.json").Order(StringComparer.Ordinal)];

    static CharacterSave Full() => CharacterSave.Fresh("Wren", HeroClass.Fletcher) with
    {
        Level = 7, Xp = 321, Specialisation = 1, SkillRanks = new Dictionary<string, int> { ["riding.bond"] = 2 }, Facts = new Dictionary<string, int> { ["killed.enemy.snapper"] = 12 },
        Bag = [new(Guid.NewGuid(), new("weapon.bow"), 6, Rarity.Rare, 1, [new(1, 2, -3, CubeMaterial.Copper)], [ItemTrait.Hearty])], Equipped = new Dictionary<string, Guid> { ["weapon"] = Guid.NewGuid() },
        Stable = [new(Guid.NewGuid(), MountKind.Emberjack, 2, "Biscuit", 7, 40, 3, [])], Place = new(Guid.NewGuid(), new(1.5f, 20.25f, -3), 0.5f, new(0, 1, 2)), Potions = 2, SavedAt = new(2026, 12, 29, 1, 2, 3, DateTimeKind.Utc),
    };
    static string Text(CharacterSave s) => Encoding.UTF8.GetString(SaveFormats.Character.Write(s));

    [Fact] public void ASaveComesBackExactly()
    {
        var s = Full(); Files().Write(s); var back = Files().Read(s.Id);
        Assert.Equal(SaveTrouble.None, back.Trouble); Assert.False(back.Older); Assert.Equal(Text(s), Text(back.Save!)); Assert.Equal(s.Bag[0].Cubes[0], back.Save!.Bag[0].Cubes[0]);
    }

    [Fact] public void KeepsFiveCopiesAndTheNewestWins()
    {
        var s = Full(); var files = Files(); for (int i = 1; i <= 12; i++) files.Write(s with { Xp = i });
        Assert.Equal(5, Copies(s.Id).Length); Assert.Equal(12, files.Read(s.Id).Save!.Xp);
    }

    [Fact] public void TheLastCopyOfEachEarlierDayIsKeptToo()
    {
        var s = Full(); var files = Files(); var now = DateTime.UtcNow;
        for (int day = 6; day >= 0; day--) for (int i = 0; i < 2; i++) { files.Write(s with { Xp = day * 10 + i }); File.SetLastWriteTimeUtc(Copies(s.Id)[^1], now.AddDays(-day)); }
        for (int i = 0; i < 6; i++) files.Write(s with { Xp = 100 + i });
        var kept = Copies(s.Id).Select(p => { SaveFormats.Character.Read(File.ReadAllBytes(p), out var c); return c!.Xp; }).ToArray();
        Assert.Equal([31, 21, 11, 101, 102, 103, 104, 105], kept);
    }

    /// <summary>Cuts and spoils the newest file at every length and at every byte: the one before it must always load.</summary>
    [Fact] public void ADamagedFileFallsBackToTheOneBefore()
    {
        var s = Full(); var files = Files(); files.Write(s with { Xp = 1 }); files.Write(s with { Xp = 2 });
        string newest = Copies(s.Id)[^1]; byte[] good = File.ReadAllBytes(newest);
        for (int i = 0; i < good.Length - 1; i++)
        {
            File.WriteAllBytes(newest, good[..i]); Check($"cut at {i}");
            var bad = (byte[])good.Clone(); bad[i] ^= 0x15; File.WriteAllBytes(newest, bad); Check($"byte {i}");
        }
        void Check(string what)
        {
            var back = files.Read(s.Id); Assert.True(back.Trouble == SaveTrouble.None, what);
            // A changed letter in the header's own field names may still leave a good save. It must then be the true one.
            Assert.True(back.Older ? back.Save!.Xp == 1 : back.Save!.Xp == 2 && Text(back.Save) == Text(s with { Xp = 2 }), what);
        }
    }

    [Fact] public void DamagedCopiesNeverPushOutGoodOnes()
    {
        var s = Full(); var files = Files(); for (int i = 1; i <= 5; i++) files.Write(s with { Xp = i });
        foreach (string p in Copies(s.Id)[1..]) File.WriteAllText(p, "ruined");
        files.Write(s with { Xp = 6 }); File.WriteAllText(Copies(s.Id)[^1], "ruined");
        var back = files.Read(s.Id); Assert.True(back.Older); Assert.Equal(1, back.Save!.Xp);
    }

    [Fact] public void AHalfWrittenFileIsIgnoredAndCleanedUp()
    {
        var s = Full(); var files = Files(); files.Write(s); string part = Copies(s.Id)[0].Replace("0001", "0002", StringComparison.Ordinal) + ".part"; File.WriteAllText(part, "half");
        Assert.False(files.Read(s.Id).Older); files.Write(s with { Xp = 9 }); Assert.False(File.Exists(part)); Assert.Equal(9, files.Read(s.Id).Save!.Xp);
    }

    [Fact] public void ASaveFromANewerGameIsRefusedAndNeverReplacedByAnOlderCopy()
    {
        var s = Full(); var files = Files(); files.Write(s);
        var newer = new SaveFormat<CharacterSave>("character", SaveVersions.Character + 1, [], x => x); new SaveFiles<CharacterSave>(newer, _folder, x => x.Id).Write(s);
        var back = files.Read(s.Id); Assert.Equal(SaveTrouble.TooNew, back.Trouble); Assert.Null(back.Save);
    }

    sealed class Rename(int from, string old, string now) : ISaveMigration
    { public int From => from; public JsonObject Apply(JsonObject s) { var v = s[old]; s.Remove(old); s[now] = v; return s; } }
    [Fact] public void OldSavesAreCarriedForwardStepByStepAndTheOldFileIsKept()
    {
        const int now = SaveVersions.Character; var s = Full(); var files = Files(); files.Write(s);
        var later = new SaveFormat<CharacterSave>("character", now + 2, [new Rename(now + 1, "gone", "xp"), new Rename(now, "xp", "gone")], SaveFormats.Tidy); var next = new SaveFiles<CharacterSave>(later, _folder, x => x.Id);
        var back = next.Read(s.Id); Assert.Equal(SaveTrouble.None, back.Trouble); Assert.Equal(321, back.Save!.Xp);
        next.Write(back.Save); Assert.Single(Directory.GetFiles(Path.Combine(_folder, s.Id.ToString("N")), $"version-{now}.bak"));
    }
    [Fact] public void TheFirstVersionStillOpens()
    {   // reading a version 1 file walks every step there is
        Assert.Equal(SaveTrouble.None, SaveFormats.Character.Read(Example("character", 1), out var c)); Assert.Equal("Wren", c!.Name); Assert.Equal(12, c.Facts["killed.enemy.snapper"]); Assert.Equal("Biscuit", c.Stable[0].Name);
        Assert.Equal(SaveTrouble.None, SaveFormats.World.Read(Example("world", 1), out var w)); Assert.Equal(7u, w!.Seed);
    }

    /// <summary>Before version 2 the specialisation was picked in a menu. Nobody may lose theirs, or any of their things, when it moves to the weapon.</summary>
    [Theory]
    [InlineData(HeroClass.Fletcher, "weapon.bow.third", "path.harrier", "weapon.crossbow.third")] [InlineData(HeroClass.Stormhand, "weapon.staff.bell", "path.rainkeeper", "weapon.lantern.bell")]
    [InlineData(HeroClass.Slipknife, "weapon.blades.field", "path.shade", "weapon.sickle.field")] [InlineData(HeroClass.Warden, "weapon.mace.second", "path.bulwark", "weapon.sword.second")]
    [InlineData(HeroClass.Warden, "weapon.sword.third", "path.rockbreaker", "weapon.mace.third")] [InlineData(HeroClass.Fletcher, "weapon.bow.third", "path.longshot", "weapon.bow.third")]
    [InlineData(HeroClass.Warden, "weapon.mace.third", null, "weapon.mace.third")]
    public void APathPickedInTheMenuBecomesTheWeaponInHand(HeroClass c, string had, string? path, string now)
    {
        var (w, h, _) = FirstField.Create(packs: false, kind: c); h.Level = 12; var i = new ItemInstance(Guid.NewGuid(), new(had), 11, Rarity.Storied, 1, [], [ItemTrait.Hearty]); h.Items!.Add(i); h.Items.Do(new Equip(i.Uid)); h.Items.Add(ItemIds.Cubes[CubeMaterial.Oak], 10);
        var shape = h.Items.ShapeOf(i)!; foreach (var at in shape.Cells.SelectMany(x => Cell.Sides, (x, s) => x + s).Distinct()) if (h.Items.Count(ItemIds.Cubes[CubeMaterial.Oak]) > 0) h.Items.Do(new PlaceCube(i.Uid, new((sbyte)at.X, (sbyte)at.Y, (sbyte)at.Z, CubeMaterial.Oak)));
        Assert.Equal(10, h.Items.Worn(Slots.Weapon)!.Cubes.Count); var s = HeroSave.Capture(h, CharacterSave.Fresh("Old", c), Guid.Empty, 0); var ranks = new Dictionary<string, int>(s.SkillRanks) { ["riding.bond"] = 1 }; if (path is not null) ranks[path] = 1;
        var old = new SaveFormat<CharacterSave>("character", 1, [], x => x).Write(s with { Version = 1, SkillRanks = ranks }); Assert.Equal(SaveTrouble.None, SaveFormats.Character.Read(old, out var read));
        Assert.DoesNotContain(read!.SkillRanks.Keys, k => k.StartsWith("path.", StringComparison.Ordinal)); Assert.Equal(1, read.SkillRanks["riding.bond"]);
        var (w2, h2, _) = FirstField.Create(packs: false, kind: c); HeroSave.Apply(h2, read, w2, Guid.Empty); var worn = h2.Items!.Worn(Slots.Weapon)!;
        Assert.Equal((now, 11, Rarity.Storied), (worn.Def.Value, worn.Level, worn.Rarity)); Assert.Equal([ItemTrait.Hearty], worn.Traits!); if (path is not null) Assert.Equal(path, h2.Path!.Id.Value);
        Assert.Contains(h2.Items.Bag, x => x.Def.Value == had); Assert.Equal(10, h2.Items.Bag.Sum(x => x.Cubes.Count) + h2.Items.Count(ItemIds.Cubes[CubeMaterial.Oak])); if (had != now) Assert.Empty(h2.Items.Find(i.Uid)!.Cubes);
    }

    static byte[] Example(string kind, int version) => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "saves", $"{kind}-{version}.json"));
    static SortedSet<string> Names(byte[] file)
    {
        var found = new SortedSet<string>(StringComparer.Ordinal); Walk(JsonNode.Parse(Encoding.UTF8.GetString(file).Split('\n')[1]), ""); return found;
        void Walk(JsonNode? n, string at)
        {
            if (n is JsonObject o) foreach (var (k, v) in o) { string to = at + "/" + (at is "/facts" or "/skillRanks" or "/equipped" ? "*" : k); found.Add(to); Walk(v, to); }
            if (n is JsonArray a) foreach (var v in a) Walk(v, at + "[]");
        }
    }
    /// <summary>If this fails and the current version has been in a release, raise SaveVersions and add a migration. If it has not, write the examples again.</summary>
    [Fact] public void TheShapeOfASaveOnlyChangesWithItsVersion()
    {
        Assert.Equal(Names(Example("character", SaveVersions.Character)), Names(SaveFormats.Character.Write(Full())));
        Assert.Equal(Names(Example("world", SaveVersions.World)), Names(SaveFormats.World.Write(WorldSave.Fresh("Home", 7))));
    }

    [Fact] public void MissingAndOddValuesAreMadeSafe()
    {
        var s = SaveFormats.Tidy(Full() with { Level = 900, Xp = -4, Bag = null!, Stable = null!, Facts = null!, Equipped = null!, SkillRanks = null!, OverflowChest = null!, Name = " ", TrackedQuest = null!, PlayedSeconds = double.NaN });
        Assert.Equal(30, s.Level); Assert.Equal(0, s.Xp); Assert.Empty(s.Bag); Assert.Equal("Rider", s.Name); Assert.Equal(0, s.PlayedSeconds);
    }

    [Fact] public void RemovingACharacterOnlyMovesIt()
    {
        var s = Full(); var files = Files(); files.Write(s); files.Remove(s.Id); Assert.Equal(SaveTrouble.Missing, files.Read(s.Id).Trouble); Assert.Empty(files.List());
        Assert.Single(Directory.GetFiles(Path.Combine(_folder, "removed", s.Id.ToString("N")))); files.Write(s); files.Remove(s.Id); Assert.Equal(2, Directory.GetDirectories(Path.Combine(_folder, "removed")).Length);
    }

    [Fact] public void TheWorkerWritesTheLatestAndReportsTrouble()
    {
        var s = Full(); using (var store = new SaveStore(_folder)) { for (int i = 1; i <= 200; i++) store.Put(s with { Xp = i }); store.Put(WorldSave.Fresh("Home", 7)); Assert.True(store.Flush()); Assert.Equal(200, store.Characters.Read(s.Id).Save!.Xp); Assert.Single(store.Worlds.List()); }
        string blocked = Path.Combine(_folder, "file"); File.WriteAllText(blocked, ""); using var bad = new SaveStore(blocked); bad.Put(s); Assert.False(bad.Flush()); Assert.NotNull(bad.Problem);
    }

    [Fact] public void AHeroReturnsAsTheyLeft()
    {
        var home = Guid.NewGuid(); var (w, h, _) = FirstField.Create(packs: false); h.Level = 5; h.Xp = 77; h.Potions = 1; h.Facts.Add("talked.npc.mara", 1); h.Place(w.OnGround(12, 9), 1); for (int i = 0; i < 30; i++) w.Step(); h.Tracked = "quest.other";
        h.Items!.Add(ItemIds.Cubes[CubeMaterial.Copper], 3); Assert.Null(h.Items.Do(new PlaceCube(h.Items.Worn(Slots.Weapon)!.Uid, new(0, 20, 0, CubeMaterial.Copper))));
        var tack = new ItemInstance(Guid.NewGuid(), new("tack.bell.brass"), 5, Rarity.Fine, 1, []); h.Items.Add(tack); h.Stable[0] = h.Stable[0] with { Name = "Moss", Bond = 210, Level = 4, Tack = [tack.Uid, Guid.NewGuid()] }; var full = Full(); var s = HeroSave.Capture(h, full, home, 60); Assert.Equal("Moss", Assert.Single(s.Stable).Name); Assert.Equal(h.Items.Bag, s.Bag);
        var (w2, h2, _) = FirstField.Create(packs: false); HeroSave.Apply(h2, s, w2, home); Assert.Equal(2, h2.Items!.Count(ItemIds.Cubes[CubeMaterial.Copper])); Assert.Single(h2.Look!.Cubes); Assert.Equal(h2.Items.Worn(Slots.Weapon)!.Uid, h.Items.Worn(Slots.Weapon)!.Uid);
        Assert.Equal(("Moss", 210, 4), (h2.Stable[0].Name, h2.Stable[0].Bond, h2.Stable[0].Level)); Assert.Equal([tack.Uid], h2.Stable[0].Tack); Assert.Equal(4, h2.Companion!.Level); Assert.Equal("tack.bell.brass", h2.Companion.Look.Bell);
        Assert.Equal((5, h.Xp, 1, 1, "quest.other"), (h2.Level, h2.Xp, h2.Potions, h2.Facts.Get("talked.npc.mara"), h2.Tracked)); Assert.True(Vector3.Distance(h.Feet, h2.Feet) < 0.01f); Assert.Equal(h2.MaxHealth, h2.Health);
        var (w3, h3, _) = FirstField.Create(packs: false); var start = h3.Feet; HeroSave.Apply(h3, s, w3, Guid.NewGuid()); Assert.Equal(start, h3.Feet);
        foreach (var odd in new[] { new Vector3(float.NaN, 0, 0), new(9e9f, 0, 0), h.Feet - new Vector3(0, 5, 0), h.Feet + new Vector3(0, 40, 0) })
        {
            var (w4, h4, _) = FirstField.Create(packs: false); HeroSave.Apply(h4, s with { Place = s.Place! with { Feet = odd } }, w4, home); Assert.False(w4.Terrain.Overlaps(h4.Feet, h4.HalfWidth, h4.Height)); for (int i = 0; i < 60; i++) w4.Step(); Assert.True(h4.Grounded);
        }
    }

    [Fact] public void OnlyOneCopyOfTheGameSavesACharacter()
    {
        var s = Full(); using var first = new SaveStore(_folder); Assert.True(first.Claim(s)); first.Put(s); Assert.True(first.Flush());
        using (var second = new SaveStore(_folder)) { Assert.False(second.Claim(s)); Assert.True(second.Claim(s with { Id = Guid.NewGuid() })); Assert.Equal(321, second.Characters.Read(s.Id).Save!.Xp); }
        first.Dispose(); using var next = new SaveStore(_folder); Assert.True(next.Claim(s)); next.Put(s with { Xp = 5 }); Assert.True(next.Flush()); Assert.Equal(5, next.Characters.Read(s.Id).Save!.Xp);
    }

    [Fact] public void ALostWorldIsMadeAgainAndTheHeroStillWakesWhereTheyWere()
    {
        using var store = new SaveStore(_folder); var world = WorldSave.Fresh("Home", 41); var at = new Vector3(60, 0, 40); var who = CharacterSave.Fresh("Wren", HeroClass.Fletcher) with { SavedAt = DateTime.UtcNow };
        var (w, h) = Story.Create(who, world); h.Place(w.Terrain.StandingAt(at.X, at.Z), 0); h.Grounded = true; who = HeroSave.Capture(h, who, world.Id, 5); store.Put(who); store.Put(world); store.Put(WorldSave.Fresh("Other", 41) with { SavedAt = DateTime.UtcNow }); Assert.True(store.Flush());
        foreach (string f in Directory.GetFiles(Path.Combine(_folder, "worlds", world.Id.ToString("N")))) File.WriteAllText(f, "ruined");
        var (c2, w2) = Story.Continue(store, out var note); Assert.Equal((world.Id, 41u, (string?)null), (w2.Id, w2.Seed, note)); var (_, h2) = Story.Create(c2, w2); Assert.True(Vector3.Distance(h.Feet, h2.Feet) < .1f, $"{h.Feet} {h2.Feet}");
        // One character spoilt beyond help is said aloud when its class is chosen, though another can still be played.
        var lost = CharacterSave.Fresh("Ash", HeroClass.Warden); store.Put(lost); Assert.True(store.Flush()); foreach (string f in Directory.GetFiles(Path.Combine(_folder, "characters", lost.Id.ToString("N")))) File.WriteAllText(f, "");
        Assert.Equal(who.Id, Story.Continue(store, out note, HeroClass.Fletcher).Item1.Id); Assert.Null(note); Assert.NotEqual(lost.Id, Story.Continue(store, out note, HeroClass.Warden).Item1.Id); Assert.Contains("could not be read", note);
    }

    [Fact] public void ABadNumberInAHeroNeverStopsTheSave()
    {
        var (w, h, _) = FirstField.Create(packs: false); w.Step(); h.Yaw = float.NaN; h.Feet = new(float.NaN, 1, float.PositiveInfinity); h.Velocity = new(float.NaN); var s = HeroSave.Capture(h, Full(), Guid.NewGuid(), 1);
        Assert.Equal(SaveTrouble.None, SaveFormats.Character.Read(SaveFormats.Character.Write(s), out var back)); var (w2, h2, _) = FirstField.Create(packs: false); HeroSave.Apply(h2, back!, w2, back!.Place!.World); for (int i = 0; i < 60; i++) w2.Step(); Assert.True(h2.Grounded);
    }

    [Fact] public void EveryHeroFieldIsSavedOrListedAsNotNeedingIt()
    {
        var fields = typeof(Hero).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly).Select(f => f.Name).ToHashSet();
        string[] forgotten = [.. fields.Where(f => !HeroSave.Saved.Contains(f) && !HeroSave.NotSaved.ContainsKey(f))], gone = [.. HeroSave.Saved.Concat(HeroSave.NotSaved.Keys).Where(f => !fields.Contains(f))]; Assert.Empty(forgotten); Assert.Empty(gone);
    }


    /// <summary>Run by hand with SADDLEWILD_WRITE_SAVES=folder when a new version needs its example files.</summary>
    [Fact] public void WriteExamples()
    {
        if (Environment.GetEnvironmentVariable("SADDLEWILD_WRITE_SAVES") is not { } to) return;
        Directory.CreateDirectory(to); File.WriteAllBytes(Path.Combine(to, $"character-{SaveVersions.Character}.json"), SaveFormats.Character.Write(Full())); File.WriteAllBytes(Path.Combine(to, $"world-{SaveVersions.World}.json"), SaveFormats.World.Write(WorldSave.Fresh("Home", 7)));
    }
}
