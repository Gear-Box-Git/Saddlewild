using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Mounts;
namespace Saddlewild.Sim.Core;

/// <summary>A scripted player who wins a first mount: beats the guards, opens the snare, picks peppers, holds one out and rides away. For tests and recordings.</summary>
public sealed class RescueBot(SimWorld world, Hero hero, uint seed = 1)
{
    readonly FieldBot _fight = new(world, hero, 0.8f, seed); float _camera; int _hold; string _doing = "";
    public string Doing => _doing; public float CameraYaw => _doing == "fight" ? _fight.CameraYaw : _camera;

    public InputFrame Next()
    {
        var h = hero; Enemy? foe = null; Mount? beast = null; Forage? bush = null; float a = float.MaxValue, b = float.MaxValue, c = float.MaxValue;
        foreach (var x in world.Context.Actors)
        {
            float d = Vector3.Distance(x.Feet, h.Feet);
            if (x is Enemy { Alive: true } && d < a) { a = d; foe = (Enemy)x; } if (x is Mount { Owner: null } && d < b) { b = d; beast = (Mount)x; }
        }
        if (beast is not null) foreach (var x in world.Context.Actors) if (x is Forage f && f.Kind.Food == beast.Kind.Food && Vector3.Distance(f.Feet, h.Feet) is var d && d < c) { c = d; bush = f; }
        if (foe is not null && a < 45) { _doing = "fight"; return _fight.Next(); }
        if (h.Companion is not null || beast is null) { _doing = "ride"; return Frame(h.Riding is null && h.WantsMount <= 0 && h.Companion is not null ? Buttons.Whistle : 0, h.Riding is null ? default : h.Forward, h.Companion?.Feet ?? h.Feet + h.Forward); }
        if (beast.State == MountState.Trapped) { _doing = "free"; return b < 2.4f ? Frame(Buttons.Interact, default, beast.Feet) : Frame(0, beast.Feet - h.Feet, beast.Feet); }
        var w = beast.Wild!; int need = MountRules.TrustParts - (w.Suitor == h ? w.Parts : 0);
        if (w.Suitor == h && (w.Mood is WildMood.Testing or WildMood.Coming or WildMood.Eating) && (Pantry.Count(h, beast.Kind.Food) > 0 || w.Eating > 0)) { _doing = "wait"; return Frame(0, default, beast.Feet); }
        if (Pantry.Count(h, beast.Kind.Food) < need && bush is not null) { _doing = "pick"; return c < 2.2f ? Frame(Buttons.Interact, default, bush.Feet) : Frame(b < 16 ? Buttons.Walk : 0, bush.Feet - h.Feet, bush.Feet); }
        _doing = "offer"; if (b < 5.5f && Angles.Flat(h.Velocity).Length() < 0.2f) return Frame(Buttons.Interact, default, beast.Feet);
        return b < 5.5f ? Frame(0, default, beast.Feet) : Frame(b < 17 ? Buttons.Walk : 0, beast.Feet - h.Feet, beast.Feet);
    }
    InputFrame Frame(Buttons b, Vector3 way, Vector3 look)
    {
        // Press for a moment, then let go for a moment, as a person must.
        if (b is Buttons.Interact or Buttons.Whistle) { if (_hold++ % 24 > 3) b = 0; } else _hold = 0;
        var to = Angles.FlatUnit(way, Vector3.Zero); _camera = Angles.Wrap(_camera + Angles.Wrap(Angles.Of(look - hero.Feet) - _camera) * 0.05f); return new(world.Context.Tick, b, new(to.X, to.Z), _camera, 0);
    }
}
