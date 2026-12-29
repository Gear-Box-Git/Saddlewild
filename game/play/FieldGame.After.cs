using System;
using System.Globalization;
using System.Linq;
using Saddlewild.Game.Ui;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.After;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Quests;
using Saddlewild.Sim.Items;
using Saddlewild.Sim.World;

namespace Saddlewild.Game.Play;

/// <summary>Races, dungeons rung awake again and the Far Reach, as far as the field itself has to do with them. The rest is in AfterShow.</summary>
public sealed partial class FieldGame
{
    void SeeAfter(ISimEvent e)
    {
        _after.See(e);
        if (e is not ReplayOffered o || o.Hero != _hero.Id) return; var db = _world.Context.Content; var def = db.Get<ReplayDef>(o.Replay);
        _menu.Toll = new(Words.Of(db, db.Get<LocationDef>(def.Location).NameKey), ReplaySystem.Deepest(def, _hero.Facts), _hero.Facts.Get(def.TollFact), AfterStory.BestOf(_hero.Facts, def.BestFact), def.Par, n => ReplaySystem.LevelAt(db, def, _hero.Level, n), n => _session.Do(new BeginReplay(def.Id, n)));
        _menu.Open("Toll");
    }

    // ---- recordings: "race.canyon_run", "toll.snapper_hollow", "far.bell.3", "far.hoard.5" or "far.echo.4", with the league; "far.answer.3" is a bell whose creatures fall at a touch ----

    RaceBot? _racer; bool _beyond; float _beyondYaw;
    bool TourAfter()
    {
        var db = _world.Context.Content; var part = _tour.Split('.'); if (part[0] is not ("race" or "toll" or "far") || part.Length < 2) return false; _bot!.Pack = 0;
        void Go(System.Numerics.Vector2 at, float yaw) { _hero.Riding = null; _hero.Place(_world.OnGround(at.X, at.Y), yaw); _hero.Campfire = _hero.LastSafe = _hero.Feet; _hero.Companion?.Place(_world.OnGround(at.X + 2.4f, at.Y + 1), yaw); _camera.Yaw = yaw; foreach (var v in _views.Values) v.Ticked(); }
        void Level(int n) { _hero.Level = n; Sim.Balance.Lab.SpendPoints(_hero); Sim.Balance.Lab.Equip(_hero, new(_hero.Class, null, n)); HeroStats.Refresh(_hero); _hero.Health = _hero.MaxHealth; _hero.Potions = 5; }
        if (part[0] == "race")
        {
            var def = db.Get<RaceDef>(new(_tour)); var c = RaceCourse.Of(_world.Terrain, db, def); Level(20); string kind = def.Mount.ToString().ToLowerInvariant(); Go(db.Get<LocationDef>(def.Start).Centre, Angles.Of(c.Line[2] - c.Line[0]));
            if (_hero.Companion?.Kind.Kind != def.Mount) { _world.Context.Actors.Remove(_hero.Companion!); _world.AddMount("mount." + kind, _hero, _world.OnGround(_hero.Feet.X + 2.4f, _hero.Feet.Z + 1), "tuning.ride." + kind); }
            _hero.Companion!.Health = _hero.Companion.MaxHealth; _racer = new(_world, _hero, def); return true;
        }
        if (part[0] == "toll") { var def = db.Get<ReplayDef>(new("replay." + part[1])); Level(24); _hero.Facts.Add(def.NeedsFact, 1); Go(def.Bell + new System.Numerics.Vector2(0, 2), MathF.PI); _beyond = true; return true; }
        var land = ((ReachGenerator)_world.Terrain.Generator).Layout(_world.Terrain.Seed)!.Far!; int league = int.Parse(part[2], CultureInfo.InvariantCulture); var want = part[1] == "answer" ? FarSiteKind.Bell : Enum.Parse<FarSiteKind>(part[1], true); Level(Math.Min(30, 19 + league));
        for (int far = 0; far < 60; far++) for (int z = -far; z <= far; z++) for (int x = 0; x <= far; x++) if (Math.Max(x, Math.Abs(z)) == far && land.SiteOf(x, z) is var s && s.Kind == want && s.League == league) { Go(s.Centre + new System.Numerics.Vector2(1.5f, want == FarSiteKind.Echo ? 30 : 9), 0); _beyond = true; return true; }
        throw new InvalidOperationException("no such place");
    }
    InputFrame Beyond()
    {
        if (_racer is { } r) { foreach (var e in _world.Events) r.Hear(e); return r.Next(); }
        uint t = _world.Context.Tick; if (t < 150) return new(t, 0, default, _camera.Yaw, 0);
        if (t == 150 && _tour.StartsWith("toll", StringComparison.Ordinal)) _session.Do(new BeginReplay(new("replay." + _tour[5..]), 1));
        if (_tour.StartsWith("far.answer", StringComparison.Ordinal)) foreach (var a in _world.Context.Actors) if (a is Enemy { Alive: true } weak) weak.Health = Math.Min(weak.Health, 1);
        if (_after.Prompt() is not null) return new(t, t % 20 < 2 ? Buttons.Interact : 0, default, _camera.Yaw, 0);
        if (_world.Context.Actors.Any(a => a is Enemy { Alive: true } e && System.Numerics.Vector3.Distance(e.Feet, _hero.Feet) < 40)) { var f = _bot!.Next(); _beyondYaw = _bot.CameraYaw; return f; }
        if (FarReach.Near(_world.Terrain, _hero, 40) is not { } s) return new(t, 0, default, _camera.Yaw, 0); var to = s.Centre - new System.Numerics.Vector2(_hero.Feet.X, _hero.Feet.Z); if (to.Length() < 2 || _after.View.At(s.CellX, s.CellZ) is { Taken: true }) { if (_after.View.Seek(_world.Terrain, _hero) is { } next) _beyondYaw = Angles.Of(new System.Numerics.Vector3(next.Centre.X, 0, next.Centre.Y) - _hero.Feet); return new(t, 0, default, _camera.Yaw, 0); } to /= to.Length(); return new(t, 0, to, _camera.Yaw, 0);
    }
}
