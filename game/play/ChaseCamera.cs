using System;
using Godot;
using Saddlewild.Sim.World;

namespace Saddlewild.Game.Play;

/// <summary>Third-person camera. The player always owns the view; while riding it drifts in behind when left alone.</summary>
public sealed partial class ChaseCamera : Camera3D
{
    public VoxelWorld Terrain = null!;
    public bool ReducedMotion;
    /// <summary>The rider steers up and down by looking, so the view must not level itself.</summary>
    public bool FreeLook;
    /// <summary>The water line, while whoever it follows is above it: the lens stays above it too. Null when they are under water or over land.</summary>
    public float? Waterline;
    /// <summary>How strongly blows shake the view, 0 to 1.</summary>
    public float Shake = 1;
    /// <summary>How firmly the view swings in behind a mount when the player leaves it alone.</summary>
    public float Trail = 2.4f;
    /// <summary>On the wing: further back, and looking down a little more, so the land below shows.</summary>
    public bool Aloft; float _aloft;
    public float Yaw, Pitch = -.17f;
    /// <summary>Going up a cliff: look up to where it leads.</summary>
    public bool Climbing;
    float _distance = 5, _pulled = 5, _alone = 9, _trauma, _kick, _time; Vector3 _pivot; bool _started; float _lookAhead;

    public void Jolt(float amount) => _trauma = MathF.Min(1, _trauma + amount * Shake);
    public void Kick(float degrees) => _kick = MathF.Max(_kick, degrees * Shake);
    /// <summary>Metres from the lens to whoever it follows.</summary>
    public float Reach => _pulled;
    public void Snap() => _started = false;

    /// <param name="feet">Smoothed feet of whoever is being followed.</param>
    /// <param name="heading">Way the mount faces, used only while riding.</param>
    public void Follow(Vector3 feet, Vector3 velocity, float heading, bool riding, bool charging, Vector2 look, float delta, Vector3? fight = null)
    {
        _time += delta; _alone = look.LengthSquared() > 1e-8f ? 0 : _alone + delta;
        Yaw = Mathf.Wrap(Yaw - look.X, -Mathf.Pi, Mathf.Pi); Pitch = Mathf.Clamp(Pitch - look.Y, -1.25f, .75f);
        float speed = new Vector2(velocity.X, velocity.Z).Length(); _aloft += ((Aloft ? 1 : 0) - _aloft) * (1 - MathF.Exp(-1.6f * delta));
        if (fight is { } foes && _alone > .7f)
        {   // in a fight the enemies matter more than the road: keep the middle of them ahead, and let small shifts pass
            var to = foes - feet; float off = Mathf.Wrap(MathF.Atan2(-to.X, -to.Z) - Yaw, -Mathf.Pi, Mathf.Pi), slack = .35f, ease = Smooth((_alone - .7f) / 1.2f) * Mathf.Clamp(new Vector2(to.X, to.Z).Length() / 5, 0, 1);
            Pitch += (-.32f - Pitch) * (1 - MathF.Exp(-1.2f * ease * delta));          // look over the hero's shoulders at what they face
            if (MathF.Abs(off) > slack) Yaw += (off - MathF.Sign(off) * slack) * (1 - MathF.Exp(-Trail * ease * delta));
        }
        else if (riding && _alone > .7f && speed > 4)
        {   // ease round behind; never when the rider turns to face the lens, which would spin the view
            float off = Mathf.Wrap(heading - Yaw, -Mathf.Pi, Mathf.Pi), ease = Smooth((_alone - .7f) / 1.2f) * Mathf.Clamp(speed / 13, 0, 1);
            if (MathF.Abs(off) < 2.3f) Yaw += off * (1 - MathF.Exp(-Trail * ease * delta));
            if (!FreeLook) Pitch += (-.19f - .2f * _aloft - Pitch) * (1 - MathF.Exp(-.8f * ease * delta));
        }
        if (Climbing && _alone > .7f) Pitch += (.24f - Pitch) * (1 - MathF.Exp(-1.3f * Smooth((_alone - .7f) / 1.2f) * delta));
        var want = feet + new Vector3(0, riding ? 2.25f : 1.55f, 0);
        var clear = Basis.FromEuler(new(0, heading, 0)).Z; _off = Mathf.MoveToward(_off, Climbing ? 1 : 0, delta * 3); want += clear * (1.3f * _off);          // stand off a cliff, or its cubes fill the view
        if (!_started || _pivot.DistanceTo(want) > 12) { _pivot = want; _started = true; }
        float flat = 1 - MathF.Exp(-(charging ? 13 : 18) * delta), up = 1 - MathF.Exp(-9 * delta);
        _pivot = new(_pivot.X + (want.X - _pivot.X) * flat, _pivot.Y + (want.Y - _pivot.Y) * up, _pivot.Z + (want.Z - _pivot.Z) * flat);

        float target = riding ? 6.6f + speed / 13 * .7f + 2.2f * _aloft : fight is null ? 5.1f : 6.1f; _distance += (target - _distance) * (1 - MathF.Exp(-3.5f * delta));
        // With a wall close behind, climb and look down over the hero instead of pressing into their back.
        float lift = 0, most = 0;
        for (int i = 0; i < 5; i++)
        {
            float tilt = MathF.Max(MathF.Min(Pitch, -.95f), Pitch - i * .16f), room = Clear(_pivot, Basis.FromEuler(new(tilt, Yaw, 0)).Z, _distance); if (room > most + .25f) { most = room; lift = Pitch - tilt; }
            if (room >= MathF.Min(3.4f, _distance)) break;
        }
        _rise += (lift - _rise) * (1 - MathF.Exp(-(lift > _rise ? 7 : 2.5f) * delta));
        var basis = Basis.FromEuler(new(Pitch - _rise, Yaw, 0)); var back = basis.Z; _shoulder += ((Climbing && basis.X.Dot(clear) < -.25f ? -1 : 1) - _shoulder) * (1 - MathF.Exp(-4 * delta)); var side = basis.X * ((riding ? .75f : .55f) * _shoulder);
        float wide = side.Length(); var from = wide < .02f ? _pivot : _pivot + side * (Clear(_pivot, side, wide) / wide);
        float reach = Clear(from, back, _distance);
        _pulled = reach < _pulled ? reach : _pulled + (reach - _pulled) * (1 - MathF.Exp(-5 * delta));     // in at once, out gently
        var at = from + back * _pulled; float wet = Waterline is { } line ? MathF.Max(0, line + .4f - at.Y) : 0; _raised += (wet - _raised) * (1 - MathF.Exp(-12 * delta)); at.Y += _raised;

        _trauma = MathF.Max(0, _trauma - delta * 1.9f); _kick *= MathF.Exp(-9 * delta);
        float shake = ReducedMotion ? 0 : _trauma * _trauma;
        var jitter = new Vector3(MathF.Sin(_time * 61) + MathF.Sin(_time * 37), MathF.Sin(_time * 53 + 1) + MathF.Sin(_time * 41), 0) * shake * .011f;
        Transform = new(basis * Basis.FromEuler(jitter), at);
        float fov = 62 + (ReducedMotion ? 0 : Mathf.Clamp((speed - 6) / 7, 0, 1) * 7 + (charging ? 9 : 0) - _kick);
        Fov += (fov - Fov) * (1 - MathF.Exp(-(charging ? 12 : 5) * delta));
    }
    float _rise, _raised, _off, _shoulder = 1;
    /// <summary>How far back the camera could stand if it looked this way, up to five metres.</summary>
    public float Room(float yaw) => Clear(_pivot, Basis.FromEuler(new(-.2f, yaw, 0)).Z, 5);
    static float Smooth(float t) { t = Mathf.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

    float Clear(Vector3 from, Vector3 dir, float far)
    {
        // Five rays make a small box, so the view never clips a corner. Leaves do not stop it: the terrain shader parts them.
        float best = far; var x = Basis.X * .28f; var y = Vector3.Up * .24f;
        for (int i = 0; i < 5; i++)
        {
            var o = i switch { 0 => Vector3.Zero, 1 => x + y, 2 => x - y, 3 => -x + y, _ => -x - y };
            if (Terrain.Raycast(Conv.Sim(from + o * .5f), Conv.Sim(dir), far + .3f, true, out var hit)) best = MathF.Min(best, MathF.Max(.35f, hit.Distance - .3f));
        }
        return best;
    }
}

public static class Conv
{
    public static System.Numerics.Vector3 Sim(Vector3 v) => new(v.X, v.Y, v.Z);
    public static Vector3 View(System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z);
}
