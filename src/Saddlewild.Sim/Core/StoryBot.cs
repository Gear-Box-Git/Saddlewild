using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Quests;
namespace Saddlewild.Sim.Core;

/// <summary>A scripted player that follows the pinned quest using only buttons and answers. It proves that a quest can be finished; it says nothing about how that feels.</summary>
public sealed class StoryBot(SimWorld world, Hero hero)
{
    readonly SimContext _ctx = world.Context; uint _stuckAt; Vector3 _was; float _dodgeFor; List<Vector3> _path = []; int _on; Vector3 _aim; public int AnswerDelay = 6; uint _next;
    readonly RescueBot _tamer = new(world, hero); readonly FieldBot _rider = new(world, hero, 0.8f);
    public float CameraYaw { get; private set; }

    public InputFrame Next()
    {
        uint t = _ctx.Tick; Buttons held = 0; var move = Vector2.Zero;
        if (hero.Talk is { Npc: { } with, Node: { } node })
        {
            if (t >= _next) { var first = TalkSystem.Choices(node, hero.Facts).FirstOrDefault(); int pick = -1; if (first is not null) for (int i = 0; i < node.Choices!.Count; i++) if (node.Choices[i] == first) pick = i; _ctx.Commands.Add((hero, new AnswerTalk(with.Id, node.Name, pick))); _next = t + (uint)AnswerDelay; }
            return new(t, 0, default, CameraYaw, 0);
        }
        _next = t + (uint)AnswerDelay;
        Enemy? foe = null; float gap = 10; foreach (var a in _ctx.Actors) if (a is Enemy { Alive: true } e && Vector3.Distance(e.Feet, hero.Feet) is var d && d < gap) { gap = d; foe = e; }
        var goal = QuestLog.Tracked(_ctx.Content, hero.Facts, hero.Tracked)?.Goals.FirstOrDefault(g => !g.Met).Goal; Vector3? to = null; float near = 1.6f;
        if (goal is not null && (goal.Fact.StartsWith("freed.", StringComparison.Ordinal) || goal.Fact.StartsWith("tamed.", StringComparison.Ordinal))) { var f = _tamer.Next(); CameraYaw = _tamer.CameraYaw; return f; }
        if (goal?.Fact == "did.saddle_hit") { var f = _rider.Next(); CameraYaw = _rider.CameraYaw; return f; }
        if (foe is not null && hero.Riding is not null && goal?.Fact.StartsWith("killed.", StringComparison.Ordinal) == true) { if (t % 60 < 3) held |= Buttons.Whistle; }      // step off and fight
        else if (foe is not null && hero.Riding is null) { to = foe.Feet; near = 1.4f; if (foe.Attack is { } atk && foe.AttackTime > atk.Windup * .6f && foe.AttackTime < atk.Windup && gap < 4) held |= Buttons.Dodge; else if (gap < 2.6f && t % 12 < 6) held |= Buttons.Attack; }
        else if (hero.Health < hero.MaxHealth / 2) { }       // stand and recover, as a careful player would
        else if (goal is not null) to = Where(goal);
        if ((foe is null || hero.Riding is not null) && goal is not null && world.Quests.Talk.Near(_ctx, hero) is { } n && Tells(n, goal.Fact) && t % 30 == 0) held |= Buttons.Interact;
        if (to is { } at)
        {
            if (foe is null && Vector3.Distance(at, hero.Feet) > 6) at = Along(at);
            var way = Angles.Flat(at - hero.Feet); CameraYaw = Angles.Towards(CameraYaw, Angles.Of(way), .05f); if (way.Length() > near) { var u = Vector3.Normalize(way); move = new(u.X, u.Z); }
            // Blocked: hop, and go round to one side for a moment.
            if (move != default && t - _stuckAt > 40) { if (Vector3.Distance(_was, hero.Feet) < 1) { _dodgeFor = 50; _path.Clear(); } _was = hero.Feet; _stuckAt = t; }
            if (_dodgeFor > 0) { _dodgeFor--; if (_dodgeFor > 40) held |= Buttons.Jump; move = new(move.Y * .8f + move.X * .5f, -move.X * .8f + move.Y * .5f); }
        }
        return new(t, held, move, CameraYaw, 0);
    }

    /// <summary>The next corner on the way to somewhere far, worked out once and again when stuck.</summary>
    Vector3 Along(Vector3 goal)
    {
        if (_on >= _path.Count || Vector3.Distance(_aim, goal) > 12) { _path = World.Footpath.Find(_ctx.World, hero.Feet, goal); _on = 0; _aim = goal; }
        while (_on < _path.Count - 1 && Angles.Flat(_path[_on] - hero.Feet).Length() < (hero.Riding is null ? 1.6f : 5)) _on++;
        return _path[_on];
    }

    bool Tells(NpcDef n, string fact) => fact == "did.place_cube" ? n.Id.Value == "npc.bettany" : _ctx.Content.All<TalkDef>().Any(t => t.Npc == n.Id && t.Nodes.Any(x => x.Facts?.Contains(fact) == true));
    Vector3? Where(FactGoal g)
    {
        foreach (var n in _ctx.Content.All<NpcDef>()) if (Tells(n, g.Fact)) return TalkSystem.PlaceOf(_ctx, n);
        if (g.Fact.StartsWith("visited.", StringComparison.Ordinal)) { var c = _ctx.Content.Get<World.LocationDef>(new(g.Fact[8..])).Centre; return world.OnGround(c.X, c.Y); }
        if (!g.Fact.StartsWith("killed.", StringComparison.Ordinal)) return null;
        Enemy? best = null; float d = float.MaxValue; foreach (var a in _ctx.Actors) if (a is Enemy { Alive: true } e && "killed." + e.Def.Value == g.Fact && Vector3.Distance(e.Feet, hero.Feet) < d) { d = Vector3.Distance(e.Feet, hero.Feet); best = e; }
        if (best is not null) return best.Feet;
        // None is awake near here, so go to where the weakest of them live.
        var den = _ctx.Content.All<PackDef>().Where(p => p.Members.Contains(g.Fact[7..])).MinBy(p => p.Level); return den is null ? null : world.OnGround(den.Centre.X, den.Centre.Y);
    }
}
