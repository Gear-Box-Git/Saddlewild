using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.After;
using Saddlewild.Sim.Mounts;
namespace Saddlewild.Sim.Core;

/// <summary>Rides a race by the buttons alone: calls it, follows the course, and jumps or beats its wings when something is in the way.</summary>
public sealed class RaceBot(SimWorld world, Hero hero, RaceDef race)
{
    readonly RaceCourse _course = RaceCourse.Of(world.Terrain, world.Context.Content, race); float _along; int _tick, _stuck, _gate; bool _called; int _aside; float _side = 1; uint _go;
    /// <summary>How far ahead of itself it looks, in metres. A careful rider looks further.</summary>
    public float Look { get; set; } = 9;
    public float CameraYaw { get; private set; }
    public string Doing => $"{race.Id.Value} gate {_gate} of {_course.Gates.Count - 1}, {_along:0} of {_course.Length:0} m";
    public void Hear(ISimEvent e) { if (e is RaceCalled c && c.Hero == hero.Id) { _called = true; _go = c.Go; _along = 0; _gate = 0; } if (e is RaceGate g && g.Hero == hero.Id) { _gate = g.Passed; _along = MathF.Max(_along, _course.GateAlong[_gate]); } }

    public InputFrame Next()
    {
        _tick++; uint t = world.Context.Tick; if (hero.Riding is not { } m) return new(t, _tick % 40 == 0 ? Buttons.Whistle : 0, default, CameraYaw, 0);
        if (!_called) return new(t, _tick % 30 == 0 ? Buttons.Interact : 0, default, CameraYaw, 0);
        if (t < _go || _gate >= _course.Gates.Count - 1) return new(t, 0, default, CameraYaw, 0);
        // The furthest point of the line it has come near, but never past a gate it has not been through.
        var line = _course.Line; int i = 0; while (i < line.Count - 1 && _course.Along[i] < _along) i++; float limit = _course.GateAlong[_gate + 1];
        for (int k = i; k < line.Count && _course.Along[k] < _along + 25 && _course.Along[k] <= limit; k++) if (Angles.Flat(line[k] - m.Feet).Length() < 6) _along = MathF.Max(_along, _course.Along[k]);
        var goal = _course.Gates[_gate + 1]; for (int k = i; k < line.Count && _course.Along[k] <= limit; k++) if (_course.Along[k] > _along + (m.Kind.Kind == MountKind.Pondback && m.Feet.Y > world.Terrain.WaterLevel ? 4 : Look)) { goal = line[k]; break; }
        var way = Angles.FlatUnit(goal - m.Feet, m.Forward); CameraYaw = Angles.Of(way); Buttons b = 0; float fast = Angles.Flat(m.Velocity).Length(); _stuck = fast < 2.5f ? _stuck + 1 : 0;
        if (fast < 2.5f && _stuck > 45) { _aside = 50; _side = -_side; _stuck = 0; } if (_aside-- > 0) way = Vector3.Transform(way, Quaternion.CreateFromAxisAngle(Vector3.UnitY, _side * 1.3f));
        if (race.Flown && m.Kind.Wingbeats > 0) { if (_tick % 4 < 2 && m.Wingbeats > 0 && m.Velocity.Y < 0.5f && m.Feet.Y < goal.Y + 1.5f && (goal.Y > world.Terrain.GroundAt(m.Feet.X, m.Feet.Z) + 2 || goal.Y > m.Feet.Y + 1 || _stuck > 10)) b |= Buttons.Jump; }
        else { if (_stuck > 20 && _stuck % 30 < 4) b |= Buttons.Jump; if (m.Meter >= 0.95f && m.Kind.Kind == MountKind.Emberjack && MathF.Abs(Angles.Wrap(Angles.Of(way) - m.Yaw)) < 0.12f && _tick % 4 == 0) b |= Buttons.Dodge; }
        return new(t, b, new(way.X, way.Z), CameraYaw, 0);
    }
}
