using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.After;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Items;
using Saddlewild.Sim.Quests;
using Saddlewild.Sim.World;
namespace Saddlewild.Sim.Balance;

/// <summary>Plays on past the story with a scripted player: from bell to bell across the Far Reach, a pack on the way to each, until some level or some number of hours.
/// Every fight is really fought. The ways between are not walked, only charged for, at a mount's pace and with a person's wandering.</summary>
public static class Beyond
{
    /// <param name="Hours">What a person would take to reach each level after the first.</param>
    public sealed record Trip(int Level, float Hours, IReadOnlyList<float> At, int Bells, int Hoards, int Echoes, int League, int Falls, int Fights, float Fighting, float Units, int Unfinished);

    public static Trip Play(HeroClass kind, uint seed, Person person, int from = 20, int to = 30, float mostHours = 30, float skill = 0.7f)
    {
        var w = new SimWorld(FirstField.Seed + seed); w.Context.Random = new(seed * 7919u + 3); w.Context.Loot = new(seed * 104729u + 5); var h = w.AddHero(kind, from, w.OnGround(1672, 66)); Lab.SpendPoints(h); Lab.Equip(h, new(kind, null, from)); h.Potions = 3;
        w.AddMount("mount.emberjack", h, w.OnGround(1676, 66), "tuning.ride.emberjack"); float seconds = 0, fighting = 0, units = 0; int falls = 0, fights = 0, unfinished = 0; var at = new List<float>(); var skip = new HashSet<(int, int)>(); var stood = h.Feet; int league = 1;
        while (h.Level < to && seconds < mostHours * 3600)
        {
            // The nearest place not dealt with, and never one far beyond the hero.
            FarSite? next = null; float least = float.MaxValue; var (cx, cz) = FarLand.CellAt(stood.X, stood.Z);
            for (int j = -3; j <= 3; j++) for (int i = -3; i <= 3; i++)
                {
                    if (cx + i < 0 || skip.Contains((cx + i, cz + j))) continue; var (site, phase, _) = w.After.Far.Look(cx + i, cz + j); if (phase == FarPhase.Done && site.Kind != FarSiteKind.Hoard) continue;
                    float d = Vector2.Distance(site.Centre, new(stood.X, stood.Z)) + (FarReach.BaseLevel + site.League > h.Level + 1 ? 1500 : 0); if (d < least) (least, next) = (d, site);
                }
            if (next is not { } goal) break; skip.Add((goal.CellX, goal.CellZ)); var packs = w.After.Far.Look(goal.CellX, goal.CellZ).Packs;
            if (packs.Count > 0) { Travel(packs[0]); Fight(() => !Foes(60), packs[0]); }
            var middle = w.OnGround(goal.Centre.X, goal.Centre.Y); Travel(middle + new Vector3(0, 0, 3)); int before = Done();
            if (goal.Kind == FarSiteKind.Bell) Press(); if (!Fight(() => Now() == FarPhase.Done, middle)) unfinished++; if (goal.Kind == FarSiteKind.Hoard && Now() == FarPhase.Done) { h.Place(middle + new Vector3(1, 0, 1), 0); Press(); }
            league = Math.Max(league, goal.League);
            FarPhase Now() => w.After.Far.Look(goal.CellX, goal.CellZ).Phase;
        }
        return new(h.Level, seconds / 3600, at, h.Facts.Get("far.bells"), h.Facts.Get("far.hoards"), h.Facts.Get("far.echoes"), league, falls, fights, fighting, units, unfinished);

        int Done() => h.Facts.Get("far.bells") + h.Facts.Get("far.hoards") + h.Facts.Get("far.echoes");
        bool Foes(float reach) { foreach (var a in w.Context.Actors) if (a is Enemy { Alive: true } e && Vector3.Distance(e.Feet, h.Feet) < reach) return true; return false; }
        void Travel(Vector3 there)
        {
            seconds += Vector3.Distance(stood, there) / 11.5f * person.Wander; h.Riding = null; h.Place(there + new Vector3(0, 0.05f, 0), 0); h.LastSafe = there; stood = there; h.Health = h.MaxHealth; if (h.Companion is { } m) { m.Rider = null; m.Health = m.MaxHealth; m.State = Mounts.MountState.Following; m.Place(w.OnGround(there.X + 3, there.Z + 1), 0); }
            for (int t = 0; t < 130; t++) Tick(new(w.Context.Tick, 0, default, h.Yaw, 0));                 // the land wakes up
        }
        void Press() { for (int t = 0; t < 4; t++) Tick(new(w.Context.Tick, t < 2 ? Buttons.Interact : 0, default, h.Yaw, 0)); }
        bool Fight(Func<bool> over, Vector3 middle)
        {
            fights++; var bot = new FieldBot(w, h, skill, seed * 31u + (uint)fights) { }; float quiet = 0; bool done = false; int t = 0;
            for (; t < 60 * 420 && !(done = over()); t++)
            {
                if (!h.Alive) { falls++; seconds += 40; h.Health = h.MaxHealth; h.DefeatedLeft = 0; for (int i = 0; i < 700 && Foes(80); i++) { h.Place(stood + new Vector3(300, 0, 0), 0); Tick(new(w.Context.Tick, 0, default, 0, 0)); } return false; }
                Tick(bot.Next()); quiet = Foes(46) ? 0 : quiet + SimConst.Dt; if (quiet > 14) break;
            }
            float took = t * SimConst.Dt; fighting += took; seconds += took * person.Fumble + person.Breather + Healing(); h.Potions = Math.Max(h.Potions, 1); return done;
            float Healing() => h.Health < h.MaxHealth / 2 ? 8 : 0;
        }
        void Tick(InputFrame input)
        {
            h.Input = input; w.Step();
            foreach (var e in w.Events)
                switch (e)
                {
                    case XpGained x: units += x.Amount / (float)Progression.Formulas.EnemyXp(h.Level); break;
                    case LevelledUp: at.Add(seconds / 3600); seconds += person.LevelMenu; Lab.SpendPoints(h); break;
                    case LootGained g: var def = w.Context.Content.Get<ItemDef>(g.Item); if (def.Wearable) { seconds += person.GearMenu; Journey.Wear(h, def); } else if (def.Kind == ItemKind.Cube) seconds += person.CubeMenu * 0.5f; break;
                }
        }
    }
}
