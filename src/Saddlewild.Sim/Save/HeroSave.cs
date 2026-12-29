using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Items;
using Saddlewild.Sim.Progression;
namespace Saddlewild.Sim.Save;

/// <summary>Moves a character between the running game and its save. A new field on Hero belongs here or in <see cref="NotSaved"/>, and a test says so.</summary>
public static class HeroSave
{
    /// <param name="last">The save this character was loaded from. Whatever the running game does not hold is carried over from it.</param>
    /// <param name="world">Which world they stand in.</param>
    public static CharacterSave Capture(Hero h, CharacterSave last, Guid world, double playedSeconds) => last with
    {
        Version = SaveVersions.Character, Name = h.Name, Class = h.Class, Level = h.Level, Xp = h.Xp, Potions = h.Potions, SkillRanks = h.Skills is { } book ? new Dictionary<string, int>(book.Ranks) : last.SkillRanks,
        Bag = h.Items is { } i ? [.. i.Bag] : last.Bag, Equipped = h.Items is { } e ? new Dictionary<string, Guid>(e.Equipped) : last.Equipped, OverflowChest = h.Items is { } c ? [.. c.Chest] : last.OverflowChest,
        Facts = new Dictionary<string, int>(h.Facts.All), TrackedQuest = h.Tracked, Meal = h.Meal?.Id.Value ?? "", MealLeft = h.MealLeft, PlayedSeconds = playedSeconds, SavedAt = DateTime.UtcNow,
        Stable = [.. h.Stable.OrderBy(m => m.Id == h.Companion?.Record ? 0 : 1)],            // the one in use comes first
        // A fall or a fight in progress is not a place to come back to.
        Place = PlaceOf(h, world),
    };

    /// <summary>Puts the saved character into a hero that has just been added to the world. Returns them to where they were, if it is the same world and still free.</summary>
    public static void Apply(Hero h, CharacterSave s, SimWorld world, Guid worldId)
    {
        h.Character = s.Id; h.Name = s.Name; h.Level = s.Level; h.Xp = s.Xp; h.Potions = s.Potions; h.Tracked = s.TrackedQuest; h.Facts.Restore(s.Facts); h.Skills = new(world.Context.Content, h.Class, s.SkillRanks);
        h.MaxHealth = Formulas.PlayerHealth(s.Level); Inventory.Restore(world.Context.Content, h, s.Bag, s.Equipped, s.OverflowChest);
        if (h.Items!.Def(new ContentId(s.Meal)) is { Meal: { } m0 } meal) { h.Meal = meal; h.MealLeft = Math.Clamp(s.MealLeft, 1, m0.Minutes * 60); }
        HeroStats.Refresh(h); h.Health = h.MaxHealth;
        h.Stable.Clear(); h.Stable.AddRange(s.Stable.Take(Mounts.MountRules.StableSize).Select(m => m with { Level = Math.Clamp(m.Level, 1, h.Level), Breed = m.Breed < Mounts.MountRules.BreedsPerKind ? m.Breed : (byte)0, Xp = Math.Max(0, m.Xp), Bond = Math.Max(0, m.Bond), Name = Mounts.MountCare.Clean(m.Name), Tack = [.. m.Tack.Where(t => h.Items!.Find(t) is { } i && h.Items.Def(i)?.Tack is not null)] })); if (h.Stable.Count > 0) world.BringOut(h, h.Stable[0]);
        if (s.Place is not { } p || p.World != worldId) return;
        if (Free(world, h, p.Campfire) is { } fire) h.Campfire = fire;
        h.Place(Free(world, h, p.Feet) ?? h.Campfire, float.IsFinite(p.Yaw) ? p.Yaw : 0); h.AimYaw = h.Yaw; h.LastSafe = h.Feet;
        if (h.Companion is { } m) MountSystem.BringClose(world.Context, m, h, 4);
    }

    /// <summary>Where they will wake: here, or the last safe ground.</summary>
    public static SavedPlace PlaceOf(Hero h, Guid world) => new(world, h.Alive && h.Grounded && !h.InWater && h.Riding is null ? h.Feet : h.Alive ? h.LastSafe : h.Campfire, float.IsFinite(h.Yaw) ? h.Yaw : 0, h.Campfire);

    /// <summary>The land may have changed since the save. The same spot if it is free, the ground there if that is close, or nothing.</summary>
    static Vector3? Free(SimWorld world, Hero h, Vector3 at)
    {
        const float edge = SimConst.WorldMetres / 2f, far = World.FarLand.End / 2f; bool beyond = World.FarLand.Holds(at.X);
        if (!(MathF.Abs(at.X) < (beyond ? far : edge) && MathF.Abs(at.Z) < (beyond ? far : edge) && MathF.Abs(at.Y) < 1000)) return null;
        bool Room(Vector3 p) => !world.Terrain.Overlaps(p, h.HalfWidth, h.Height);
        if (Room(at) && !Room(at - new Vector3(0, 0.6f, 0))) return at;
        var ground = world.Terrain.StandingAt(at.X, at.Z); return Room(ground) && ground.Y > world.Terrain.WaterLevel ? ground : null;
    }

    /// <summary>Fields of Hero that are deliberately left out of the save, with the reason.</summary>
    public static readonly IReadOnlyDictionary<string, string> NotSaved = new Dictionary<string, string>
    {
        ["Riding"] = "you start on foot", ["Seat"] = "you start on foot", ["Companion"] = "made from the stable",
        ["Input"] = "this moment only", ["Previous"] = "this moment only", ["Buffered"] = "this moment only", ["BufferLeft"] = "this moment only", ["Cooldowns"] = "this moment only",
        ["DodgeLeft"] = "this moment only", ["DodgeWait"] = "this moment only", ["Coyote"] = "this moment only", ["AimYaw"] = "this moment only", ["RallyLeft"] = "this moment only",
        ["HealLeft"] = "this moment only", ["DefeatedLeft"] = "this moment only", ["SinceHurt"] = "this moment only", ["LeapPower"] = "this moment only", ["DodgeDirection"] = "this moment only",
        ["Rush"] = "this moment only", ["RushLeft"] = "this moment only", ["HiddenLeft"] = "this moment only", ["HawkLeft"] = "this moment only", ["RainLeft"] = "this moment only",
        ["ClimbOn"] = "this moment only", ["Arms"] = "this moment only", ["Climbing"] = "this moment only", ["Gliding"] = "this moment only", ["Combo"] = "this moment only", ["ComboLeft"] = "this moment only", ["Leaping"] = "this moment only", ["JumpHeld"] = "this moment only", ["WantsMount"] = "this moment only", ["PartyLow"] = "this moment only", ["PartyHigh"] = "this moment only", ["DownLeft"] = "this moment only", ["Help"] = "this moment only", ["Focus"] = "this moment only", ["LungeGap"] = "this moment only",
        ["Gear"] = "worked out from the items", ["Look"] = "worked out from the items",
        ["LastSafe"] = "set from the place", ["Talk"] = "this moment only", ["Interact"] = "this moment only", ["Swap"] = "this moment only",
        ["Difficulty"] = "belongs to the player's own settings, not the character", ["LastCommand"] = "counts from the start of each visit",
    };
    /// <summary>Fields of Hero that Capture and Apply carry.</summary>
    public static readonly IReadOnlySet<string> Saved = new HashSet<string> { "Character", "Name", "Class", "Xp", "Potions", "Facts", "Tracked", "Campfire", "Stable", "Items", "Skills", "Meal", "MealLeft" };
}
