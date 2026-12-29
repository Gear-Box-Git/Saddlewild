using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Content;

/// <summary>Loads the JSON built into this library from data/. Each file is {"kind": "enemy", "items": [...]}.</summary>
public sealed class ContentDb : IContentDb
{
    static readonly Dictionary<string, Type> Kinds = new()
    {
        ["action"] = typeof(ActionDef), ["enemy"] = typeof(EnemyDef), ["mount"] = typeof(Mounts.MountDef), ["taming"] = typeof(Mounts.TamingDef), ["forage"] = typeof(Mounts.ForageDef),
        ["heroTuning"] = typeof(HeroTuning), ["rideTuning"] = typeof(RideTuning),
    };
    static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, RespectRequiredConstructorParameters = true,
        Converters = { new JsonStringEnumConverter(), new IdConverter() },
    };
    readonly Dictionary<(Type, ContentId), IContentDef> _defs = [];
    readonly Dictionary<Type, object> _lists = [];

    public static ContentDb Load()
    {
        var db = new ContentDb(); var from = typeof(ContentDb).Assembly;
        foreach (string name in from.GetManifestResourceNames().Where(n => n.StartsWith("data/", StringComparison.Ordinal)).Order(StringComparer.Ordinal))
        {
            using var stream = from.GetManifestResourceStream(name)!;
            using var doc = JsonDocument.Parse(stream);
            string kind = doc.RootElement.GetProperty("kind").GetString()!;
            if (!Kinds.TryGetValue(kind, out var type)) throw new InvalidDataException($"{name}: unknown kind '{kind}'");
            foreach (var item in doc.RootElement.GetProperty("items").EnumerateArray())
            {
                var def = (IContentDef)item.Deserialize(type, Options)!;
                if (!db._defs.TryAdd((type, def.Id), def)) throw new InvalidDataException($"{name}: '{def.Id}' is defined twice");
            }
        }
        return db;
    }

    public T Get<T>(ContentId id) where T : class, IContentDef =>
        _defs.TryGetValue((typeof(T), id), out var d) ? (T)d : throw new KeyNotFoundException($"No {typeof(T).Name} called '{id}'");

    public IReadOnlyList<T> All<T>() where T : class, IContentDef
    {
        if (!_lists.TryGetValue(typeof(T), out var list)) _lists[typeof(T)] = list = _defs.Values.OfType<T>().OrderBy(d => d.Id.Value, StringComparer.Ordinal).ToArray();
        return (IReadOnlyList<T>)list;
    }

    sealed class IdConverter : JsonConverter<ContentId>
    {
        public override ContentId Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) => new(reader.GetString()!);
        public override void Write(Utf8JsonWriter writer, ContentId value, JsonSerializerOptions options) => writer.WriteStringValue(value.Value);
    }
}
