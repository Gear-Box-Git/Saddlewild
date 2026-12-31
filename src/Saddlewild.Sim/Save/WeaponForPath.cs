using System.Text.Json.Nodes;
namespace Saddlewild.Sim.Save;

/// <summary>Until 0.4.1 a specialisation was picked on the skills screen. Since then it comes with the weapon in hand.
/// Whoever had picked the one that goes with their class's other weapon is handed that weapon, just as good as the one they held and with its cubes, so that they go on as they were.
/// The old weapon stays in the bag. Cubes that find no hold on the new shape are given back when the bag is opened: see Inventory.Restore.</summary>
sealed class WeaponForPath : ISaveMigration
{
    static readonly Dictionary<string, string> Kinds = new()
    {
        ["path.bulwark"] = "sword", ["path.rockbreaker"] = "mace", ["path.longshot"] = "bow", ["path.harrier"] = "crossbow",
        ["path.thunderhead"] = "staff", ["path.rainkeeper"] = "lantern", ["path.shade"] = "sickle", ["path.dancer"] = "blades",
    };
    public int From => 1;
    public JsonObject Apply(JsonObject save)
    {
        if (save["skillRanks"] is not JsonObject ranks) return save;
        string? kind = null; foreach (var (path, weapon) in Kinds) if (ranks[path] is { } rank) { if (rank.GetValue<int>() > 0) kind ??= weapon; ranks.Remove(path); }
        if (kind is null || save["bag"] is not JsonArray bag || save["equipped"] is not JsonObject worn || worn["weapon"]?.GetValue<string>() is not { } uid) return save;
        if (bag.OfType<JsonObject>().FirstOrDefault(i => i["uid"]?.GetValue<string>() == uid) is not { } held || held["def"]?.GetValue<string>().Split('.') is not ["weapon", var was, var make] || was == kind) return save;
        var twin = (JsonObject)held.DeepClone(); string id = Guid.NewGuid().ToString(); twin["uid"] = id; twin["def"] = $"weapon.{kind}.{make}"; held["cubes"] = new JsonArray();
        bag.Add(twin); worn["weapon"] = id; return save;
    }
}
