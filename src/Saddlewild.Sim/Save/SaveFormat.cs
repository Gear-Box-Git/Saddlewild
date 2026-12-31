using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Save;

public enum SaveTrouble : byte { None, Missing, Damaged, TooNew }

/// <summary>Turns one kind of save into bytes and back. A file is two lines of JSON: a header with the version and checksum, then the save.</summary>
public sealed class SaveFormat<T> where T : class
{
    sealed record Header(string Saddlewild, int Version, string Sha256);

    static readonly JsonSerializerOptions Options = new()
    {
        IncludeFields = false, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, DictionaryKeyPolicy = null,
        Converters = { new JsonStringEnumConverter(), new IdConverter(), new VectorConverter() },
    };
    readonly Dictionary<int, ISaveMigration> _steps; readonly Func<T, T> _tidy;
    public string Kind { get; }
    public int Version { get; }

    public SaveFormat(string kind, int version, IEnumerable<ISaveMigration> migrations, Func<T, T> tidy)
    { Kind = kind; Version = version; _steps = migrations.ToDictionary(m => m.From); _tidy = tidy; }

    public byte[] Write(T save)
    {
        byte[] body = JsonSerializer.SerializeToUtf8Bytes(save, Options);
        byte[] head = JsonSerializer.SerializeToUtf8Bytes(new Header(Kind, Version, Sum(Version, body)), Options);
        return [.. head, (byte)'\n', .. body, (byte)'\n'];
    }

    /// <summary>Checks the header and checksum only. Returns the version, or 0 if the file cannot be trusted.</summary>
    public int Check(ReadOnlySpan<byte> file) => Split(file, out _);

    int Split(ReadOnlySpan<byte> file, out ReadOnlySpan<byte> body)
    {
        body = default; int cut = file.IndexOf((byte)'\n'); if (cut <= 0) return 0;
        Header? h; try { h = JsonSerializer.Deserialize<Header>(file[..cut], Options); } catch (JsonException) { return 0; }
        body = file[(cut + 1)..].TrimEnd("\r\n"u8);
        return h is not null && h.Saddlewild == Kind && h.Version > 0 && h.Sha256 == Sum(h.Version, body) ? h.Version : 0;
    }

    /// <summary>Covers the version too, or one spoilt digit could pass for a save from a newer game. This must stay the same for ever.</summary>
    string Sum(int version, ReadOnlySpan<byte> body)
    {
        using var h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); h.AppendData(Encoding.UTF8.GetBytes($"{Kind} {version}\n")); h.AppendData(body); return Convert.ToHexStringLower(h.GetHashAndReset());
    }

    public SaveTrouble Read(ReadOnlySpan<byte> file, out T? save)
    {
        save = null; int version = Split(file, out var body);
        if (version == 0) return SaveTrouble.Damaged;
        if (version > Version) return SaveTrouble.TooNew;
        try
        {
            var node = JsonNode.Parse(body)!.AsObject();
            for (int v = version; v < Version; v++) { node = _steps[v].Apply(node); node["version"] = v + 1; }
            save = _tidy(node.Deserialize<T>(Options)!); return SaveTrouble.None;
        }
        // A migration that trips over odd data must cost one copy, never the game.
        catch (Exception e) when (e is JsonException or InvalidOperationException or KeyNotFoundException or FormatException or ArgumentException or NullReferenceException or InvalidCastException) { return SaveTrouble.Damaged; }
    }

    sealed class IdConverter : JsonConverter<ContentId>
    {
        public override ContentId Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o) => new(r.GetString() ?? "");
        public override void Write(Utf8JsonWriter w, ContentId v, JsonSerializerOptions o) => w.WriteStringValue(v.Value);
    }
    sealed class VectorConverter : JsonConverter<Vector3>
    {
        public override Vector3 Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
        {
            var a = JsonSerializer.Deserialize<float[]>(ref r, o); return a is { Length: 3 } ? new(a[0], a[1], a[2]) : throw new JsonException("A place needs three numbers");
        }
        // Not-a-number cannot be written as JSON. One bad position must not stop the whole save.
        public override void Write(Utf8JsonWriter w, Vector3 v, JsonSerializerOptions o) { w.WriteStartArray(); w.WriteNumberValue(Safe(v.X)); w.WriteNumberValue(Safe(v.Y)); w.WriteNumberValue(Safe(v.Z)); w.WriteEndArray(); }
        static float Safe(float f) => float.IsFinite(f) ? f : 0;
    }
}

public static class SaveFormats
{
    /// <summary>Add new steps at the end; never change one that has been released.</summary>
    static readonly ISaveMigration[] CharacterSteps = [new WeaponForPath()], WorldSteps = [];
    public static readonly SaveFormat<CharacterSave> Character = new("character", SaveVersions.Character, CharacterSteps, Tidy);
    public static readonly SaveFormat<WorldSave> World = new("world", SaveVersions.World, WorldSteps, Tidy);

    /// <summary>Makes any readable save safe to play: nothing missing and numbers in range.
    /// Content this build does not know is kept, not thrown away.</summary>
    public static CharacterSave Tidy(CharacterSave s)
    {
        if (s.Id == Guid.Empty) throw new FormatException("a character without an id");
        // Repeated ids and broken links are for Inventory to mend, because it can do so without losing an item.
        static List<Items.ItemInstance> Whole(IReadOnlyList<Items.ItemInstance>? list) => [.. (list ?? []).Where(i => i is not null && i.Count > 0 && !string.IsNullOrEmpty(i.Def.Value)).Select(i => i with { Cubes = i.Cubes ?? [] })];
        var mounts = new HashSet<Guid>();
        int level = Math.Clamp(s.Level, 1, Progression.Formulas.LevelCap);
        return s with
        {
            Version = SaveVersions.Character, Name = string.IsNullOrWhiteSpace(s.Name) ? "Rider" : s.Name, Class = Enum.IsDefined(s.Class) ? s.Class : Combat.HeroClass.Warden,
            Level = level, Xp = level >= Progression.Formulas.LevelCap ? 0 : Math.Max(0, s.Xp), Specialisation = Math.Clamp(s.Specialisation, 0, 2), Potions = Math.Max(0, s.Potions),
            SkillRanks = Counts(s.SkillRanks), Facts = Counts(s.Facts), Bag = Whole(s.Bag), OverflowChest = Whole(s.OverflowChest),
            Equipped = s.Equipped ?? new Dictionary<string, Guid>(),
            Stable = [.. (s.Stable ?? []).Where(m => m is not null && mounts.Add(m.Id)).Select(m => m with { Tack = m.Tack ?? [], Name = m.Name ?? "" })],
            LastCampfire = s.LastCampfire ?? "", TrackedQuest = s.TrackedQuest ?? "", Meal = s.Meal ?? "", MealLeft = float.IsFinite(s.MealLeft) ? Math.Max(0, s.MealLeft) : 0, PlayedSeconds = double.IsFinite(s.PlayedSeconds) ? Math.Max(0, s.PlayedSeconds) : 0,
        };
    }
    public static WorldSave Tidy(WorldSave s) => s.Id == Guid.Empty ? throw new FormatException("a world without an id") : s with
    {
        Version = SaveVersions.World, Name = string.IsNullOrWhiteSpace(s.Name) ? "The Reach" : s.Name, Facts = Counts(s.Facts), TimeOfDay = double.IsFinite(s.TimeOfDay) && s.TimeOfDay is >= 0 and < 1e6 ? s.TimeOfDay : 0.35,
    };
    static Dictionary<string, int> Counts(IReadOnlyDictionary<string, int>? c) => (c ?? new Dictionary<string, int>()).Where(p => p.Value > 0).ToDictionary();
}
