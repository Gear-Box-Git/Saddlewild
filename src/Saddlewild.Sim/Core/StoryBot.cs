using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Quests;
namespace Saddlewild.Sim.Core;

/// <summary>A scripted player that follows the pinned quest using only buttons and answers. It proves that a quest can be finished; it says nothing about how that feels.</summary>
public sealed class StoryBot(SimWorld world, Hero hero)
{
    /// <summary>The region it plays. Quests and packs of the others are left alone.</summary>
    public Region Region { get; init; } = Region.MarrowFord;
    readonly SimContext _ctx = world.Context; uint _stuckAt; Vector3 _was; float _dodgeFor, _side = 1; List<Vector3> _path = []; int _on; Vector3 _aim; public int AnswerDelay = 6; uint _next;
    readonly RescueBot _tamer = new(world, hero); readonly FieldBot _rider = new(world, hero, 0.8f); FieldBot? _fighter;
    public float CameraYaw { get; private set; }

    /// <summary>Whatever the plan is, nobody stands in one spot for fifteen seconds unless they are resting: then it is a walk in some other direction.</summary>
    public InputFrame Next()
    {
        uint t = _ctx.Tick; if (hero.Climbing) return new(t, 0, new(hero.Forward.X, hero.Forward.Z), CameraYaw, 0);      // up and over
        var f = Plan();
        if (Vector3.Distance(_spot, hero.Feet) > 3 || hero.Talk.Going || hero.Health < hero.MaxHealth / 2) (_spot, _since) = (hero.Feet, t);
        if (t - _since > 900 && _lost == 0) { _lost = 150; _way += 2; _path.Clear(); _since = t; }
        if (_lost == 0) return f;
        _lost--; return new(t, _lost > 146 && hero.Riding is not null ? Buttons.Whistle : _lost % 50 > 40 ? Buttons.Jump : 0, new(MathF.Sin(_way), MathF.Cos(_way)), CameraYaw, 0);
    }
    /// <summary>Ticks spent after each creature. One that cannot be got at in 45 seconds, behind a tree perhaps, is left alone.</summary>
    readonly Dictionary<EntityId, int> _chased = [];
    Vector3 _spot; uint _since; int _lost; float _way;

    InputFrame Plan()
    {
        uint t = _ctx.Tick; Buttons held = 0; var move = Vector2.Zero;
        if (hero.Talk is { Npc: { } with, Node: { } node })
        {
            if (t >= _next) { var first = TalkSystem.Choices(node, hero.Facts).FirstOrDefault(); int pick = -1; if (first is not null) for (int i = 0; i < node.Choices!.Count; i++) if (node.Choices[i] == first) pick = i; _ctx.Commands.Add((hero, new AnswerTalk(with.Id, node.Name, pick))); _next = t + (uint)AnswerDelay; }
            return new(t, 0, default, CameraYaw, 0);
        }
        _next = t + (uint)AnswerDelay;
        Enemy? foe = null; float gap = 10; foreach (var a in _ctx.Actors) if (a is Enemy { Alive: true } e && Vector3.Distance(e.Feet, hero.Feet) is var d && d < gap && Clear(e.Centre)) { gap = d; foe = e; }
        var goal = Aim(); Vector3? to = null; float near = 1.6f;
        if (goal is not null && (goal.Fact.StartsWith("freed.", StringComparison.Ordinal) || goal.Fact.StartsWith("tamed.", StringComparison.Ordinal))) { var f = _tamer.Next(); CameraYaw = _tamer.CameraYaw; return f; }
        var prey = goal?.Fact is "did.saddle_hit" or "did.leap_off" or "killed.mounted" ? _ctx.Actors.OfType<Enemy>().Where(e => e.Alive && _chased.GetValueOrDefault(e.Id) < 2700).MinBy(e => Vector3.Distance(e.Feet, hero.Feet)) : null;
        if (prey is not null) _chased[prey.Id] = _chased.GetValueOrDefault(prey.Id) + 1;
        if (prey is not null && Vector3.Distance(prey.Feet, hero.Feet) < 22 && Clear(prey.Centre)) { var f = _rider.Next(); CameraYaw = _rider.CameraYaw; return f; }
        if (goal is not null && Den(goal) is { } den && Vector2.Distance(den.Centre, new(hero.Feet.X, hero.Feet.Z)) is var off && (off < 15 || off < 40 && _fighter?.Pack == world.PackNumber(den.Id.Value)) && Sees(den))
        {
            _fighter ??= new(world, hero, 0.8f) { OnFootOnly = true }; _fighter.Pack = world.PackNumber(den.Id.Value);
            foreach (var a in _ctx.Actors) if (a is Enemy { Alive: true } e && e.Pack == _fighter.Pack) { var f = _fighter.Next(); CameraYaw = _fighter.CameraYaw; return f; }
            if (off < 8 && goal.Count > 1) _empty[den] = t;
        }
        // Set upon by a pack on the way: fight it properly, on foot, and then go on.
        if (foe is { Pack: > 0 } && hero.Riding is null && (_chased[foe.Id] = _chased.GetValueOrDefault(foe.Id) + 1) < 2700) { _fighter ??= new(world, hero, 0.8f) { OnFootOnly = true }; _fighter.Pack = foe.Pack; var f = _fighter.Next(); CameraYaw = _fighter.CameraYaw; return f; }
        if (foe is not null && hero.Riding is not null && goal?.Fact.StartsWith("killed.", StringComparison.Ordinal) == true) { if (t % 60 < 3) held |= Buttons.Whistle; }      // step off and fight
        else if (foe is not null && hero.Riding is null) { to = foe.Feet; near = 1.4f; if (foe.Attack is { } atk && foe.AttackTime > atk.Windup * .6f && foe.AttackTime < atk.Windup && gap < 4) held |= Buttons.Dodge; else if (gap < 2.6f && t % 12 < 6) held |= Buttons.Attack; }
        else if (hero.Health < hero.MaxHealth / 2) { }       // stand and recover, as a careful player would
        else if (goal is not null) to = prey?.Feet ?? Where(goal);
        // A galloping mount circles whoever is waiting, so rein in and step off a little way short.
        if (hero.Riding is not null && goal is not null && to is { } person && Vector3.Distance(person, hero.Feet) < 9 && QuestLog.Teller(_ctx.Content, goal.Fact, hero.Facts) is not null) { to = null; if (t % 60 < 3) held |= Buttons.Whistle; }
        // Hemmed in on a mount, between tables perhaps: step off and walk a while. Otherwise ride when it is a long way.
        if (hero.Riding is not null && _path.Count == 1 && to is { } far && Vector3.Distance(far, hero.Feet) > 6) { _walk = t + 1200; if (t % 60 < 3) held |= Buttons.Whistle; }
        if (t > _walk && hero is { Riding: null, Companion: not null, WantsMount: <= 0 } && foe is null && to is { } off_ && Vector3.Distance(off_, hero.Feet) > 80 && t % 120 < 3) held |= Buttons.Whistle;
        if (goal?.Fact.StartsWith("foraged.", StringComparison.Ordinal) == true && foe is null && t % 30 == 0) held |= Buttons.Interact;
        if ((foe is null || hero.Riding is not null) && goal is not null && world.Quests.Talk.Near(_ctx, hero) is { } n && Tells(n, goal.Fact) && t % 30 == 0) held |= Buttons.Interact;
        if (to is { } at)
        {
            if ((foe is null || at != foe.Feet) && Vector3.Distance(at, hero.Feet) > 6) at = Along(ByRoad(at));
            var way = Angles.Flat(at - hero.Feet); CameraYaw = Angles.Towards(CameraYaw, Angles.Of(way), .05f); if (way.Length() > near) { var u = Vector3.Normalize(way); move = new(u.X, u.Z); }
            // A wall on the way: square on to it, jump and hold, and up.
            if (hero.Riding is null && foe is null && at.Y - hero.Feet.Y > 1.3f && way.Length() < 3.4f) { move = MathF.Abs(way.X) > MathF.Abs(way.Z) ? new(MathF.Sign(way.X), 0) : new(0, MathF.Sign(way.Z)); if (t % 50 < 34) held |= Buttons.Jump; if ((_wall += 2) > 600) { _path.Clear(); _wall = 0; _tired = t + 3600; } return new(t, held, move, CameraYaw, 0); }
            _wall = Math.Max(0, _wall - 1);
            // Blocked: hop, and go round to one side for a moment.
            if (move != default && _dodgeFor <= 0 && t - _stuckAt > 40) { if (Vector3.Distance(_was, hero.Feet) < 1) { _dodgeFor = 50; _side = -_side; _path.Clear(); } _was = hero.Feet; _stuckAt = t; }
            if (_dodgeFor > 0) { _dodgeFor--; if (_dodgeFor > 40) held |= Buttons.Jump; move = _path.Count == 1 && hero.Riding is null ? Wall(move) : new(move.Y * .8f * _side + move.X * .3f, -move.X * .8f * _side + move.Y * .3f); }
        }
        return new(t, held, move, CameraYaw, 0);
    }

    bool _detour, _walks; World.RoadMap? _map; List<Vector2> _road = []; int _mile; Vector3 _bound; Vector3 _step; int _wall; uint _tired, _across, _aimed;
    /// <summary>To somewhere far, the road is the way: a stretch of it at a time. Otherwise the goal itself.</summary>
    Vector3 ByRoad(Vector3 goal)
    {
        var at = new Vector2(hero.Feet.X, hero.Feet.Z); if (_ctx.Tick < _across || Angles.Flat(goal - hero.Feet).Length() < 110 && !_detour) { _road.Clear(); return goal; }
        if (_road.Count == 0 || Vector3.Distance(goal, _bound) > 20 || Vector2.Distance(_road[_mile], at) > 90)
        {
            if (world.Terrain.Generator is not World.ReachGenerator land) return goal;
            _bound = goal; _mile = 0; _road = (_map ??= new(land, world.Terrain.Seed, World.ReachPlan.Default)).Route(at, new(goal.X, goal.Z), _detour); if (_road.Count == 0) return goal; Aim(0);
        }
        if (Vector2.Distance(_road[_mile], at) < 12) { if (_mile == _road.Count - 1) { _detour = false; return goal; } Aim(Math.Min(_road.Count - 1, _mile + 5)); }
        if (_ctx.Tick - _aimed > 1500) { _across = _ctx.Tick + 3600; _detour = false; _road.Clear(); return goal; }      // cannot get to the road either
        return _step;
        void Aim(int to) { _mile = to; _aimed = _ctx.Tick; _step = world.OnGround(_road[to].X, _road[to].Y); }
    }
    /// <summary>No way out on foot, at the bottom of a canyon perhaps: straight at a wall, to climb it. Walls face one of four ways, so first the one nearest the goal, then the one beside it.</summary>
    Vector2 Wall(Vector2 way) => MathF.Abs(way.X) > MathF.Abs(way.Y) == _side > 0 ? new(MathF.Sign(way.X), 0) : new(0, MathF.Sign(way.Y));

    /// <summary>The next corner on the way to somewhere far, worked out once and again when stuck.</summary>
    Vector3 Along(Vector3 goal)
    {
        bool walks = hero.Riding is null; if (_on >= _path.Count || Vector3.Distance(_aim, goal) > 12 || walks != _walks)
        {
            List<Vector3> Find(float spare, float climb = 0) => hero.Riding is { } m ? World.Footpath.Find(_ctx.World, m.Feet, goal, m.HalfWidth + spare, m.Height + 1.2f, 80000) : World.Footpath.Find(_ctx.World, hero.Feet, goal, .3f + spare, most: 80000, climb: climb);
            _path = Find(.15f); if (_path.Count == 1) _path = Find(0);       // with a shoulder against a wall there is nothing to spare
            if (walks && _ctx.Tick > _tired && Angles.Flat(_path[^1] - goal).Length() > 12) _path = Find(.15f, 7);
            _on = 0; _aim = goal; _walks = walks; if (_road.Count == 0 && Angles.Flat(_path[^1] - goal).Length() > 12) _detour = true;      // cannot be got to from here: back to the road and in by the front
        }
        while (_on < _path.Count - 1 && Angles.Flat(_path[_on] - hero.Feet).Length() < (walks ? 1.6f : Clear(_path[_on + 1] + Vector3.UnitY) ? 5 : 2) && _path[_on].Y - hero.Feet.Y is > -2 and var rise && rise < (walks ? 1.3f : 2)) _on++;
        return _on == _path.Count - 1 && Angles.Flat(_path[_on] - hero.Feet).Length() < 2 ? goal : _path[_on];      // boxed in: push on and hop, and look again
    }

    /// <summary>What to do next. When the main quest only asks for a higher level, or there is none, other people's errands come first.</summary>
    FactGoal? Aim()
    {
        var active = QuestLog.All(_ctx.Content, hero.Facts).Where(v => v.State == QuestState.Active && v.Def.Region == Region).ToList(); var main = (active.Find(v => v.Def.Id.Value == hero.Tracked) ?? active.FirstOrDefault())?.Goals.FirstOrDefault(g => !g.Met).Goal; if (main is not null && main.Fact != Facts.Level) return main;
        var other = QuestLog.All(_ctx.Content, hero.Facts).Where(v => !v.Def.Main && v.Def.Region == Region && (v.State == QuestState.Active || v.State == QuestState.Offered && v.Def.Level <= hero.Level)).OrderBy(v => v.Def.Level).FirstOrDefault(v => v.State == QuestState.Active || Offers(v.Def));
        return other is null ? main : other.State == QuestState.Offered ? new(Facts.Started(other.Def.Id), 1) : other.Goals.First(g => !g.Met).Goal;
    }
    /// <summary>Whether its giver would bring it up now.</summary>
    bool Offers(QuestDef q) => _ctx.Content.All<TalkDef>().Where(t => t.Npc == q.Giver).SelectMany(t => t.Nodes).FirstOrDefault(n => n.Open && When.All(n.When, hero.Facts))?.Choices?.Any(c => c.Go is { } go && TalkSystem.Find(_ctx.Content, q.Giver!.Value, go)?.Starts == q.Id) == true;

    bool Tells(NpcDef n, string fact) => fact.StartsWith("quest.started.", StringComparison.Ordinal) ? _ctx.Content.Get<QuestDef>(new(fact[14..])).Giver == n.Id : fact == "did.place_cube" ? n.Id.Value == "npc.bettany" : _ctx.Content.All<TalkDef>().Any(t => t.Npc == n.Id && t.Nodes.Any(x => x.Facts?.Contains(fact) == true));
    PackDef? Den(FactGoal g) => g.Fact == Facts.Level ? Practice() : QuestLog.Den(_ctx.Content, g.Fact, null, hero.Facts) is { } d && !(_empty.TryGetValue(d, out uint at) && _ctx.Tick - at < 7200) ? d : null;
    PackDef? _practice; bool _round; uint _chosen, _walk; readonly HashSet<PackDef> _tried = [];
    /// <summary>Told only to get stronger: the nearest pack not yet beaten that is no match for the hero. One that takes more than two and a half minutes to get at is left for later.</summary>
    IEnumerable<PackDef> Open() => _ctx.Content.All<PackDef>().Where(d => _ctx.Content.Get<World.LocationDef>(d.Location) is { Kind: not World.LocationKind.Dungeon } l && l.Region == Region);
    PackDef? Practice()
    {
        // Once everything has been beaten it is round again, so then a pack is done with when nobody is left in it.
        if (_practice is { } p && _ctx.Tick - _chosen < 9000 && !(_round ? Vector2.Distance(p.Centre, new(hero.Feet.X, hero.Feet.Z)) < 8 && !_ctx.Actors.Any(a => a is Enemy { Alive: true } e && e.Pack == world.PackNumber(p.Id.Value)) : hero.Facts.Has("cleared." + p.Id.Value))) return p;
        if (_practice is { } done) _tried.Add(done); _chosen = _ctx.Tick;
        var at = new Vector2(hero.Feet.X, hero.Feet.Z); var left = Open().Where(d => !hero.Facts.Has("cleared." + d.Id.Value)).ToList(); if (_round = left.Count == 0) left = [.. Open().Where(d => Vector2.Distance(d.Centre, at) > 60)]; if (left.All(_tried.Contains)) _tried.Clear();
        return _practice = left.Where(d => d.Level <= hero.Level + 1 && !_tried.Contains(d)).MinBy(d => Vector2.Distance(d.Centre, at)) ?? left.Where(d => !_tried.Contains(d)).MinBy(d => d.Level);
    }
    /// <summary>When each home was last found with nobody in.</summary>
    readonly Dictionary<PackDef, uint> _empty = [];
    bool Sees(PackDef den) { var at = world.OnGround(den.Centre.X, den.Centre.Y); return MathF.Abs(at.Y - hero.Feet.Y) < 5 && Clear(at + Vector3.UnitY * 1.5f); }      // seen up on a wall is not yet reached
    bool Clear(Vector3 to) => !world.Terrain.Raycast(hero.Centre, to - hero.Centre, Vector3.Distance(to, hero.Centre), out _);
    Vector3? Where(FactGoal g)
    {
        if (Den(g) is { } den) return world.OnGround(den.Centre.X, den.Centre.Y);
        foreach (var n in _ctx.Content.All<NpcDef>()) if (When.All(n.When, hero.Facts) && Tells(n, g.Fact)) return TalkSystem.PlaceOf(_ctx, n);
        if (g.Fact.StartsWith("visited.", StringComparison.Ordinal)) { var c = _ctx.Content.Get<World.LocationDef>(new(g.Fact[8..])).Centre; return world.OnGround(c.X, c.Y); }
        if (g.Fact.StartsWith("foraged.", StringComparison.Ordinal)) return _ctx.Actors.OfType<Forage>().Where(f => "foraged." + f.Kind.Food.Value == g.Fact).MinBy(f => Vector3.Distance(f.Feet, hero.Feet))?.Feet;
        if (!g.Fact.StartsWith("killed.", StringComparison.Ordinal)) return null;
        Enemy? best = null; float d = float.MaxValue; foreach (var a in _ctx.Actors) if (a is Enemy { Alive: true } e && "killed." + e.Def.Value == g.Fact && Vector3.Distance(e.Feet, hero.Feet) < d) { d = Vector3.Distance(e.Feet, hero.Feet); best = e; }
        if (best is not null) return best.Feet;
        // None is awake near here, so go to where the weakest of them live.
        var home = _ctx.Content.All<PackDef>().Where(p => p.Needs is null && p.Members.Contains(g.Fact[7..])).OrderBy(p => _ctx.Content.Get<World.LocationDef>(p.Location).Region != Region).ThenBy(p => _empty.GetValueOrDefault(p)).ThenBy(p => p.Level).FirstOrDefault();
        if (home is not null && Vector2.Distance(home.Centre, new(hero.Feet.X, hero.Feet.Z)) < 8) _empty[home] = _ctx.Tick;        // nobody in: on to the next, and round again
        return home is null ? null : world.OnGround(home.Centre.X, home.Centre.Y);
    }
}
