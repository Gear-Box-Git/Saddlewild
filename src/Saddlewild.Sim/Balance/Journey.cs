using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Items;
using Saddlewild.Sim.Mounts;
using Saddlewild.Sim.Quests;
using Saddlewild.Sim.Save;
namespace Saddlewild.Sim.Balance;

/// <summary>What a person does that a script does not. These are guesses, kept in one place so that real play can correct them.</summary>
/// <param name="WordsPerMinute">Reading speed. The words are the game's own.</param>
/// <param name="Wander">Time spent on the way somewhere, against someone who knows the way and never looks round.</param>
/// <param name="Fumble">Time a fight takes, against the script's.</param>
/// <param name="Breather">Seconds to look about and pick up the thread after each fight.</param>
/// <param name="LevelMenu">Seconds spent choosing skills at each new level.</param>
/// <param name="GearMenu">Seconds to look at each piece of gear found.</param>
/// <param name="CubeMenu">Seconds to place each cube found.</param>
/// <param name="LineSeconds">Seconds to take in who is speaking and press the button, for each line.</param>
public sealed record Person(float WordsPerMinute = 200, float LineSeconds = 1.2f, float Wander = 2.2f, float Fumble = 1.3f, float Breather = 10, float LevelMenu = 45, float GearMenu = 15, float CubeMenu = 8);

public enum XpFrom : byte { Fights, Places, Quests, Taming }
/// <summary>Seconds of a scripted player's time by what they were doing, and what a person would add.</summary>
public sealed class Diary
{
    public float Fighting, Travelling, Resting, Taming;
    /// <summary>Of all that, the seconds in which every quest was waiting for a higher level.</summary>
    public float Grinding; public float Words, Lines; public int Fights, Falls, Kills, Gear, Cubes, Levels;
    public readonly int[] Xp = new int[4];
    /// <summary>The same, counted in ordinary creatures of the hero's level at the time, so that it can be carried over to other levels. The boss is not in it.</summary>
    public readonly float[] Units = new float[4];
    public float Script => (Fighting + Travelling + Resting + Taming) / 60;
    /// <summary>Minutes the same deeds would take this person.</summary>
    public float Minutes(Person p) => (Fighting * p.Fumble + Travelling * p.Wander + Resting + Taming * p.Fumble + Words / p.WordsPerMinute * 60 + Lines * p.LineSeconds + Fights * p.Breather + Levels * p.LevelMenu + Gear * p.GearMenu + Cubes * p.CubeMenu) / 60;
}
/// <param name="At">Which level was reached, or 0 for the end.</param>
/// <param name="Quest">The quest just finished, or "".</param>
public sealed record Mark(int At, string Quest, float ScriptMinutes, float PersonMinutes);

/// <summary>One region of a whole playthrough, with the hero's level on the way in and out.</summary>
public sealed record Chapter(Region Region, Diary Diary, bool Finished, int From, int To);

/// <summary>Plays one region of the real story with a scripted player and keeps time: Marrow Ford from a new character, any other with a hero who has just come from the regions before it.</summary>
public static class Journey
{
    public static (Diary Diary, List<Mark> Marks, bool Finished, int Level) Play(HeroClass kind, uint seed, Person person, float mostHours = 1.5f, Region region = Region.MarrowFord)
    {
        var (w, h) = Arrive(kind, region); Luck(w, seed); return Through(w, h, person, mostHours, region);
    }
    static void Luck(SimWorld w, uint seed) { w.Context.Random = new(seed * 7919u + 3); w.Context.Loot = new(seed * 104729u + 5); }

    /// <summary>The whole story in one sitting: a new character goes through the regions in the order given and keeps everything on the way. It stops at the first region it cannot finish.</summary>
    /// <param name="mostHours">Of the script's own time, for each region.</param>
    public static IEnumerable<Chapter> Whole(HeroClass kind, uint seed, Person person, IReadOnlyList<Region> order, float mostHours = 3)
    {
        var (w, h) = Arrive(kind, Region.MarrowFord); Luck(w, seed);
        foreach (var region in order)
        {
            int from = h.Level; var (d, _, done, level) = Through(w, h, person, mostHours, region); yield return new(region, d, done, from, level); if (!done) yield break;
        }
    }

    static (Diary Diary, List<Mark> Marks, bool Finished, int Level) Through(SimWorld w, Hero h, Person person, float mostHours, Region region)
    {
        var bot = new StoryBot(w, h) { Region = region }; var d = new Diary(); var marks = new List<Mark>(); var db = w.Context.Content; var quests = db.All<QuestDef>().Where(q => q.Region == region).ToArray(); bool fought = false; float calm = 9;
        for (int t = 0; t < mostHours * 3600 * SimConst.TicksPerSecond; t++)
        {
            h.Input = bot.Next(); w.Step(); bool fight = false, tame = false;
            foreach (var a in w.Context.Actors) { fight |= a is Enemy { Alive: true, Mood: EnemyMood.Fight or EnemyMood.Alert } e && e.Target == h; tame |= a is Mount { Wild.Suitor: { } s } && s == h; }
            calm = fight ? 0 : calm + SimConst.Dt; if (fight && !fought) d.Fights++; fought = calm < 4;       // a pause of a few seconds is the same fight
            if (h.Talk.Going) { }                                         // counted by the words
            else if (fight) d.Fighting += SimConst.Dt; else if (tame) d.Taming += SimConst.Dt; else if (!h.Alive || h.Health < h.MaxHealth / 2) d.Resting += SimConst.Dt; else d.Travelling += SimConst.Dt;
            if (bot.Practising) d.Grinding += SimConst.Dt; var from = XpFrom.Fights;
            foreach (var e in w.Events)
                switch (e)
                {
                    case PlaceFound: from = XpFrom.Places; break;
                    case QuestCompleted q: from = XpFrom.Quests; marks.Add(new(0, q.Quest.Value, d.Script, d.Minutes(person))); break;
                    case MountTamed: from = XpFrom.Taming; break;
                    case ActorDefeated f when f.Actor == h.Id: d.Falls++; break;
                    case ActorDefeated: from = XpFrom.Fights; d.Kills++; break;
                    case XpGained x: d.Xp[(int)from] += x.Amount; if (x.Amount < Progression.Formulas.EnemyXp(h.Level) * 10 || from != XpFrom.Fights) d.Units[(int)from] += x.Amount / (float)Progression.Formulas.EnemyXp(h.Level); from = XpFrom.Fights; break;
                    case LevelledUp l: d.Levels++; marks.Add(new(l.Level, "", d.Script, d.Minutes(person))); Lab.SpendPoints(h); break;
                    case LootGained g: var def = db.Get<ItemDef>(g.Item); if (def.Wearable) { d.Gear++; Wear(h, def); } else if (def.Kind == ItemKind.Cube) d.Cubes += g.Count; break;
                    case TalkTurned { Node: not "" } s: foreach (string line in TalkSystem.Find(db, s.Npc, s.Node)!.Lines) { d.Lines++; d.Words += Words.Of(db, line).Split(' ').Length; } break;
                }
            if (t % 60 == 0 && quests.All(q => QuestLog.StateOf(q, h.Facts) == QuestState.Done)) return (d, marks, true, h.Level);
        }
        return (d, marks, false, h.Level);
    }
    /// <summary>A new character at Clover Rest, or, for a later region, one of the level it begins at, in everyday gear and with an Emberjack, standing at its first campfire
    /// with every quest done that its own quests wait for.</summary>
    /// <param name="at">The level to arrive at, or 0 for the one the region begins at.</param>
    public static (SimWorld World, Hero Hero) Arrive(HeroClass kind, Region region, int at = 0)
    {
        var world = WorldSave.Fresh("w", FirstField.Seed); if (region == Region.MarrowFord) return Story.Create(CharacterSave.Fresh("a", kind), world);
        var db = ContentDb.Load(); var mine = db.All<QuestDef>().Where(q => q.Region == region).ToArray(); int level = at > 0 ? at : mine.Min(q => q.Level); var (w, h) = Story.Create(CharacterSave.Fresh("a", kind) with { Level = level }, world);
        void Done(Core.ContentId id) { var q = db.Get<QuestDef>(id); if (q.Region == region || h.Facts.Has(Facts.Done(id))) return; h.Facts.Add(Facts.Started(id), 1); h.Facts.Add(Facts.Done(id), 1); foreach (var n in q.NeedsQuests) Done(n); }
        foreach (var q in mine) foreach (var n in q.NeedsQuests) Done(n);
        var fires = db.All<World.SpotDef>().Where(s => s.Kind == World.SpotKind.Campfire && db.Get<World.LocationDef>(s.Location).Region == region).ToArray(); var fire = fires.OrderBy(s => db.Get<World.LocationDef>(s.Location).MinLevel).ThenBy(s => s.Centre.LengthSquared()).FirstOrDefault() ?? throw new InvalidOperationException($"{region} has no campfire");
        h.Place(w.OnGround(fire.Centre.X + 2.2f, fire.Centre.Y + 1.4f), 0); h.Campfire = h.LastSafe = h.Feet; Lab.SpendPoints(h); Lab.Equip(h, new(kind, null, level)); w.AddMount("mount.emberjack", h, w.OnGround(fire.Centre.X + 5, fire.Centre.Y + 3), "tuning.ride.emberjack"); h.Facts.Add("tamed.emberjack", 1); h.Facts.Add("tamed.any", 1); return (w, h);
    }
    /// <summary>Puts on whatever is better than what is worn.</summary>
    internal static void Wear(Hero h, ItemDef found)
    {
        if (h.Items is not { } bag) return; float Worth(ItemInstance i) => HeroStats.Quality(i.Level, h.Level) * (found.Slot == Slots.Weapon ? HeroStats.WeaponRarity(i.Rarity) : HeroStats.ArmourRarity(i.Rarity));
        var best = bag.Bag.Where(i => bag.Def(i) is { } d && d.Slot == found.Slot && d.Suits(h.Class)).MaxBy(Worth);
        if (best is not null && !bag.IsWorn(best.Uid)) { bag.Do(new Equip(best.Uid)); HeroStats.Refresh(h); }
    }
}

/// <summary>Where a player stands at the end of a region.</summary>
public readonly record struct Leg(string Region, float Hours, int Level);

/// <summary>Carries the measured pace of Marrow Ford over to the regions that are not built yet. It is a projection: it holds only as far as the other regions
/// are made of the same things, and it shows how much each of them must hold for the story to end near level 20.</summary>
public static class Campaign
{
    /// <summary>The planned order and levels from docs/design/03. The three in the middle may be taken in any order.</summary>
    public static readonly (string Region, int From, int To, float Size)[] Plan = [("Fernreach", 8, 12, 1), ("Rustlands", 10, 15, 1), ("Belltide Sea", 12, 18, 1), ("Whitehorn", 14, 20, 1), ("Copperhold Keep", 18, 20, 0.5f)];

    /// <param name="marrow">One or more measured runs through all of Marrow Ford.</param>
    /// <param name="size">How much there is to do in a later region, against Marrow Ford.</param>
    /// <param name="share">How much of it the player does.</param>
    /// <returns>Where the player stands after each region, then when they reach level 20 if they carry on at the same pace.</returns>
    public static List<Leg> Project(IReadOnlyList<Diary> marrow, Person person, float size, float share)
    {
        float hours = marrow.Average(d => d.Minutes(person)) / 60, units = marrow.Average(d => d.Units.Sum()); var legs = new List<Leg> { new("Marrow Ford", hours, 0) };
        double xp = marrow.Average(d => d.Xp.Sum()); int level = 1; float at = 0, twenty = float.NaN; Climb();
        legs[0] = new("Marrow Ford", hours, level); at = hours;
        foreach (var (region, from, to, part) in Plan)
        {
            int steps = 200; for (int i = 0; i < steps; i++) Do(size * part * share / steps, from, to);
            xp += Progression.Formulas.RankXp(EnemyRank.Boss) * Progression.Formulas.EnemyXp(to); Climb(); legs.Add(new(region, at, level));
        }
        for (int i = 0; i < 100000 && float.IsNaN(twenty); i++) Do(0.005f, 14, 20);
        legs.Add(new("level 20", twenty, 20)); return legs;

        void Do(float part, int from, int to) { at += hours * part; xp += units * part * Progression.Formulas.EnemyXp(Math.Clamp(level, from, to)); Climb(); }
        void Climb() { while (level < Progression.Formulas.LevelCap && xp >= Progression.Formulas.XpToNext(level)) { xp -= Progression.Formulas.XpToNext(level++); if (level == 20) twenty = at; } }
    }
}
