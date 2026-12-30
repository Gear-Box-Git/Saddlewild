using System;
using System.Collections.Generic;
using Godot;
using Saddlewild.Game.Models;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Items;
using Saddlewild.Sim.Mounts;
using Saddlewild.Sim.World;

namespace Saddlewild.Game.Play;

/// <summary>Draws one actor: blends between ticks, softens stairs, and picks its clips.</summary>
public sealed partial class ActorView : Node3D
{
    public Actor Actor { get; private set; } = null!;
    public BoxModel Model { get; private set; } = null!;
    public BoxAnimator Anim => Model.Animator!;
    /// <summary>The sound of a mount's own voice or steps, such as "emberjack.happy".</summary>
    public static string Call(Actor m, string what) => m is Mount { Kind.Kind: var k } ? $"{k.ToString().ToLowerInvariant()}.{what}" : what;
    /// <summary>Where the feet are drawn, after softening.</summary>
    public Vector3 Feet { get; private set; }
    public float SpeedNow { get; private set; }
    /// <summary>Holding food out to a wild mount.</summary>
    public bool Offering { get; set; }
    float _lift, _lastTickY, _flash, _freeze, _pitch, _shownYaw, _tumble, _fade; bool _wasGrounded = true, _yawSet, _ground = true; Node3D? _seat;
    VoxelWorld _land = null!; int _swing;

    public static ActorView Create(Actor a, VoxelWorld land)
    {
        var v = new ActorView { Actor = a, _land = land, Name = $"actor{a.Id.Value}" };
        v.Model = a is Mount beast ? TackLooks.Build(a.Def.Value, v._tack = beast.Wild is null ? beast.Look : null, beast.Breed) : BoxModel.Create(a.Def.Value); v.Model.AutoAdvance = false; v.AddChild(v.Model);
        if (a is Hero h) v.Arm(h.Class, h.Look);
        v.Model.Scale = Vector3.One * v.Big; OffTheGround(v.Model); v._lastTickY = a.Feet.Y; return v;
    }

    /// <summary>Puts the hero's own weapon in their hands, with its colours and cubes. Slipknives hold two, and only Wardens carry a shield.</summary>
    void Arm(HeroClass c, WeaponLook? look)
    {
        _look = look; foreach (var old in _held) { Model.Detach(old); old.QueueFree(); } _held.Clear(); _handsFull = false;
        var (plain, hands) = c switch { HeroClass.Fletcher => ("weapon.bow", new[] { "hand_l" }), HeroClass.Stormhand => ("weapon.staff", ["hand_r"]), HeroClass.Slipknife => ("weapon.twinblade", ["hand_r", "hand_l"]), _ => ("weapon.mace", ["hand_r"]) };
        foreach (string hand in hands) Hold(look is null ? BoxModel.Create(plain) : ItemLooks.Build(Content.Get<ItemDef>(look.Weapon), look.Cubes), hand);
        if (c == HeroClass.Warden) Hold(BoxModel.Create("weapon.shield"), "shield");
    }
    void Hold(BoxModel m, string socket) { Model.Attach(m, socket); m.AutoAdvance = false; OffTheGround(m); _held.Add(m); }
    WeaponLook? _look; readonly List<BoxModel> _held = []; static readonly IContentDb Content = ContentDb.Load();

    /// <summary>Puts a model on its own drawing layer, so ground warnings paint the ground and not the creatures on it.</summary>
    static void OffTheGround(Node n) { if (n is VisualInstance3D v) v.Layers = 2; foreach (var c in n.GetChildren(true)) OffTheGround(c); }

    /// <summary>After every simulation tick: turn a stair into a slope.</summary>
    public void Ticked()
    {
        float dy = Actor.Feet.Y - _lastTickY; _lastTickY = Actor.Feet.Y;
        if (Actor.Grounded && _wasGrounded && MathF.Abs(dy) > .05f && MathF.Abs(dy) < 1.3f) _lift = Mathf.Clamp(_lift - dy, -1.1f, 1.1f);
        _wasGrounded = Actor.Grounded;
    }

    /// <summary>Thins out a mount that stands in front of the lens or between it and the hero.</summary>
    /// <param name="foe">A boss no bigger than a hero, who would be lost behind it too.</param>
    public void KeepClearOf(Vector3 lens, Vector3 hero, Vector3? foe, float delta)
    {
        float Hides(Vector3 what, float near)
        {
            var middle = Feet + Vector3.Up * 1.1f; var line = what - lens; float along = Mathf.Clamp((middle - lens).Dot(line) / MathF.Max(.01f, line.LengthSquared()), 0, 1);
            return along > near ? 0 : Mathf.Clamp((1.9f - middle.DistanceTo(lens + line * along)) / .8f, 0, 1) * .8f;
        }
        float want = MathF.Max(Hides(hero, .85f), foe is { } f ? Hides(f, .99f) * .75f : 0);
        _thin = Mathf.MoveToward(_thin, want, delta * 5); Model.SetFade(MathF.Max(_faded, MathF.Round(_thin * 16) / 16));
    }
    float _thin, _airFor;

    /// <summary>1 for full flashes on a hit, less for those who want them softer.</summary>
    public static float Brightness { get; set; } = 1;
    public void Flash(float amount = 1) => _flash = amount * Brightness;
    float _faded; public void Fade(float amount) { if (amount == _faded) return; _faded = amount; Model.SetFade(MathF.Max(amount, MathF.Round(_thin * 16) / 16)); }
    public void Freeze(float seconds) => _freeze = MathF.Max(_freeze, seconds);

    /// <param name="behind">In the second seat, behind whoever steers.</param>
    public void SitOn(ActorView? mount, bool behind = false)
    {
        var seat = mount?.Model.Socket(behind ? "saddle2" : "saddle"); if (seat == _seat) return;
        Model.GetParent()?.RemoveChild(Model); _seat = seat; if (seat is null) AddChild(Model); else seat.AddChild(Model);
        Model.Transform = seat is null ? Transform3D.Identity : new(Basis.FromScale(Vector3.One / mount!.Big), Vector3.Zero); Anim.Mounted = seat is not null;
    }
    /// <summary>Drawn larger than it was modelled, to look like an animal that carries people. Riders keep their own size, and the rules do not know.</summary>
    float Big => Actor is Mount { Kind.Kind: var k } ? k switch { MountKind.Pondback => 1.42f, MountKind.Hushwing => 1.3f, _ => 1 } : 1;

    /// <summary>Speed over the ground for the clips. A larger body takes longer strides, so it needs fewer of them.</summary>
    float Pace => SpeedNow / Big;

    TackLook? _tack;
    public void Draw(float alpha, float delta)
    {
        if (Actor is Mount { Wild: null } worn && !ReferenceEquals(worn.Look, _tack)) TackLooks.Put(Model, _tack = worn.Look, worn.Breed);
        _lift *= MathF.Exp(-13 * delta);
        var p = Conv.View(Actor.PrevFeet).Lerp(Conv.View(Actor.Feet), alpha); if (Actor.PrevFeet == Actor.Feet) p = Conv.View(Actor.Feet);
        Feet = p + new Vector3(0, _lift, 0); Position = Feet;
        float yaw = Mathf.LerpAngle(Actor.PrevYaw, Actor.Yaw, alpha); if (!_yawSet) { _shownYaw = yaw; _yawSet = true; }
        _shownYaw = Mathf.LerpAngle(_shownYaw, yaw, 1 - MathF.Exp(-28 * delta)); Rotation = new(0, _shownYaw, 0);
        var v = Actor.Velocity; SpeedNow = new Vector2(v.X, v.Z).Length();
        if (_freeze > 0) { _freeze -= delta; Anim.TimeScale = .04f; } else Anim.TimeScale = 1;
        if (_flash > 0) { _flash = MathF.Max(0, _flash - delta * 9); Model.SetFlash(MathF.Min(1, _flash) * .85f); }
        switch (Actor) { case Hero h: DrawHero(h); break; case Mount m: DrawMount(m, delta); break; case Enemy e: DrawEnemy(e, delta); break; }
        Anim.Advance(delta);
    }

    Node3D? _glider; bool _handsFull;
    /// <summary>Cream cloth on a wooden frame, striped in the coral of the saddlebags. Made the first time it is opened.</summary>
    void Glider(bool open)
    {
        if (!open) { if (_glider is not null) _glider.Visible = false; return; }
        if (_glider is null)
        {
            AddChild(_glider = new()); _glider.Position = new(0, 1.9f, -.1f);
            void Box(string colour, Vector3 at, Vector3 size, float roll = 0) => _glider.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(colour), Roughness = .9f }, Position = at, Rotation = new(0, 0, roll) });
            Box("a8713f", new(0, .32f, 0), new(.1f, .1f, 1.7f)); Box("a8713f", new(0, -.22f, -.25f), new(1.1f, .08f, .08f)); foreach (int s in new[] { -1, 1 }) Box("a8713f", new(s * .42f, .06f, -.25f), new(.07f, .6f, .07f));
            for (int i = 0; i < 4; i++) foreach (int s in new[] { -1, 1 }) Box(i % 2 == 0 ? "f3e4b8" : "f47a54", new(s * (.24f + i * .44f), .36f - i * .09f, i * .1f), new(.46f, .07f, 1.6f - i * .26f), s * -.2f);
        }
        _glider.Visible = true;
    }

    void DrawHero(Hero h)
    {
        if (h.Look is not null && !ReferenceEquals(h.Look, _look)) Arm(h.Class, h.Look);
        if (h.Riding is { } m)
        {
            Glider(false); if (_handsFull) { _handsFull = false; foreach (var b in _held) b.Visible = true; } Anim.SetLocomotion(Cliffs.Climbs(m) ? m.Velocity.Length() > .6f ? "ride_climb" : "ride_cling" : m.Charging || m.ChargeWindup > 0 ? "ride_charge" : !m.Grounded && !m.InWater ? "ride_air" : SpeedNow > 6 ? "ride_run" : SpeedNow > .7f ? "ride_walk" : "ride_idle");
            Anim.SetAim(h.Action.Running ? Mathf.Wrap(h.Yaw - m.Yaw, -Mathf.Pi, Mathf.Pi) : 0, 0); return;
        }
        Anim.SetAim(0, 0);
        if (!h.Alive) { Glider(false); if (Anim.Locomotion != "defeated") { Anim.StopAction(); Anim.SetLocomotion("defeated"); } return; }
        Glider(h.Gliding); bool busy = h.Climbing || h.Gliding; if (busy != _handsFull) { _handsFull = busy; for (int i = 0; i < _held.Count; i++) _held[i].Visible = !busy || h.Class == HeroClass.Warden && i == _held.Count - 1; }      // both hands are needed; the shield hangs on the arm
        if (h.Climbing) { float pace = MathF.Max(.01f, h.Velocity.Length()); Anim.SetLocomotion("climb", h.Velocity.Y < -.3f && -h.Velocity.Y >= SpeedNow ? -pace : pace); return; }
        if (h.Gliding) { Anim.SetLocomotion("glide"); return; }
        float off = SpeedNow > .3f ? Mathf.Wrap(Angles.Of(h.Velocity) - h.Yaw, -Mathf.Pi, Mathf.Pi) : 0; bool faces = h.Action.Running || h.Bracing || h.StaggerLeft > 0 || Offering;       // looking at something, whichever way the feet go
        if (h.InWater) Anim.SetLocomotion(SpeedNow > .5f && !(faces && MathF.Abs(off) > 1.2f) ? "swim" : "tread", SpeedNow);
        else if (!h.Grounded && (h.Velocity.Y > 1 || h.Velocity.Y < -3)) Anim.SetLocomotion(h.Velocity.Y > 1 ? "jump" : "fall");
        else if (faces && SpeedNow > .6f)
        {   // shooting one way and walking another
            Anim.SetLocomotion(MathF.Abs(off) < .8f ? SpeedNow > 3.2f ? "run" : "walk" : MathF.Abs(off) > 2.3f ? "back" : off > 0 ? "strafe_l" : "strafe_r", SpeedNow);
        }
        else if (SpeedNow > 3.2f) Anim.SetLocomotion("run", SpeedNow); else if (SpeedNow > .3f) Anim.SetLocomotion("walk", SpeedNow); else Anim.SetLocomotion(Offering ? "offer" : "idle", 0, .16f);
    }

    void DrawMount(Mount m, float delta)
    {
        if (m.Kind.Swims && (m.InWater || m.Doing != MountDoing.None)) { DrawSwimmer(m, delta); return; }
        if (Stand(m, delta)) return;
        bool wings = m.Kind.Wingbeats > 0, aloft = wings && !m.Grounded && !m.InWater; if (aloft) _airFor += delta; else { if (_airFor > .5f && m.Grounded && Anim.Action is null) Anim.PlayAction("land"); _airFor = 0; }
        if (aloft) Anim.SetLocomotion(m.Doing == MountDoing.Dropping && m.ChargeWindup <= 0 ? "dive" : "glide", 0, m.Doing == MountDoing.Dropping ? .08f : .2f); else if (wings && m.InWater) Anim.SetLocomotion("swim", Pace);
        else if (!m.Grounded && MathF.Abs(m.Velocity.Y) > 2) Anim.SetLocomotion(m.Velocity.Y > 0 ? "jump" : "fall");
        else if (m.Charging) Anim.SetLocomotion("charge", Pace, .05f);
        else if (SpeedNow > .4f && System.Numerics.Vector3.Dot(m.Velocity, m.Forward) < -.5f * SpeedNow) Anim.SetLocomotion("walk", -Pace);        // thrown back off a wall
        else if (SpeedNow > 7) Anim.SetLocomotion("run", Pace); else if (SpeedNow > 3.4f) Anim.SetLocomotion("trot", Pace); else if (SpeedNow > .4f) Anim.SetLocomotion("walk", Pace); else Anim.SetLocomotion(Resting(m), 0, .2f);
        var f = Angles.Forward(m.Yaw) * .9f; float ahead = _land.GroundAt(m.Feet.X + f.X, m.Feet.Z + f.Z), behind = _land.GroundAt(m.Feet.X - f.X, m.Feet.Z - f.Z);
        float slope = m.Grounded && !m.InWater ? Mathf.Clamp(MathF.Atan2(ahead - behind, 1.8f), -.5f, .5f) : Mathf.Clamp(m.Velocity.Y * .03f, -.3f, .3f);
        _pitch += (slope - _pitch) * (1 - MathF.Exp(-7 * delta));
        Anim.SetLean(Mathf.Clamp(m.YawRate * SpeedNow * (aloft ? .02f : .0095f), aloft ? -.6f : -.36f, aloft ? .6f : .36f), _pitch, m.YawRate);
    }

    /// <summary>A turtle afloat, under water, or behind its wall anywhere.</summary>
    void DrawSwimmer(Mount m, float delta)
    {
        bool shell = m.Doing == MountDoing.Shelled, dive = m.Doing == MountDoing.Diving; float fast = m.Velocity.Length();
        if (shell) Anim.SetLocomotion(m.InWater ? "shell_swim" : "shell", 0, .08f);
        else if (dive) Anim.SetLocomotion(m.Velocity.Y < -2.5f ? "dive" : fast > 7.5f ? "swim_fast" : fast > 1 ? "swim" : "drift", 0, .2f);
        else Anim.SetLocomotion(fast > 7.5f ? "swim_fast" : fast > .8f ? "swim" : "tread", 0, .2f);
        float tilt = shell ? 0 : dive ? Mathf.Clamp(MathF.Atan2(m.Velocity.Y, MathF.Max(2.5f, SpeedNow)), -.8f, .8f) : Mathf.Clamp(m.Velocity.Y * .05f, -.3f, .3f);
        _pitch += (tilt - _pitch) * (1 - MathF.Exp(-6 * delta)); Anim.SetLean(Mathf.Clamp(m.YawRate * SpeedNow * .013f, -.4f, .4f), _pitch, m.YawRate);
    }
    /// <summary>Stands a climbing mount on end against the cliff, with its hooves on the rock however the wall leans, and lays it down again at the top.</summary>
    bool Stand(Mount m, float delta)
    {
        bool on = Cliffs.Climbs(m); if (!on && _wall == 0) return false;
        if (on && _wall == 0) (_gap, _lean, _slew) = (m.HalfWidth, Mathf.Pi / 2, 0);
        _wall = Mathf.MoveToward(_wall, on ? 1 : 0, delta * 5.5f);
        if (on)
        {
            var way = Angles.Forward(m.Yaw); var side = new System.Numerics.Vector3(-way.Z, 0, way.X); Span<float> near = stackalloc float[4];
            for (int i = 0; i < 4; i++) { near[i] = 9; for (int s = -1; s <= 1; s++) if (_land.Raycast(m.Feet + side * (s * .3f) + new System.Numerics.Vector3(0, .2f + i * .5f, 0), way, 2, out var hit)) near[i] = MathF.Min(near[i], hit.Distance); }
            float wall = MathF.Min(MathF.Min(near[0], near[1]), MathF.Min(near[2], near[3])); if (wall > 2) wall = _gap;
            for (int i = 0; i < 4; i++) near[i] = MathF.Min(near[i], wall + .9f);          // over the edge there is no wall: lean in towards it
            float slant = (near[2] + near[3] - near[0] - near[1]) / 2, gap = 9; for (int i = 0; i < 4; i++) gap = MathF.Min(gap, near[i] - slant * (.2f + i * .5f - Middle));
            float ease = 1 - MathF.Exp(-11 * delta); _gap += (gap - _gap) * ease; _lean += (Mathf.Clamp(Mathf.Pi / 2 - MathF.Atan(slant), .8f, 1.85f) - _lean) * ease;
            var v = m.Velocity; float along = System.Numerics.Vector3.Dot(v, side), pace = v.Length(); bool slides = m.Meter <= 0, down = v.Y < -.6f && MathF.Abs(along) < 2;
            _slew += ((slides || pace < .6f || down ? 0 : -MathF.Atan2(along, MathF.Max(1.5f, v.Y))) - _slew) * (1 - MathF.Exp(-7 * delta));
            if (slides) Anim.SetLocomotion("slide"); else if (pace > .6f) Anim.SetLocomotion("climb", down ? -pace : pace); else Anim.SetLocomotion("cling", 0, .16f);
            _pitch = 0; Anim.SetLean(0);
        }
        float t = _wall * _wall * (3 - 2 * _wall); if (_wall == 0) { Model.Transform = Transform3D.Identity; return false; }
        var basis = Basis.FromEuler(new(_lean * t, 0, 0)) * Basis.FromEuler(new(0, _slew * t, 0)); Model.Transform = new(basis, new Vector3(0, Middle, -_gap) * t); return on;
    }
    const float Middle = .82f; float _wall, _gap, _lean, _slew;

    static string Resting(Mount m) => m.State switch
    {
        MountState.Trapped or MountState.Waiting => "sit", MountState.Retreated => "rest",
        MountState.Wild when m.Wild is { Mood: WildMood.Eating or WildMood.Grazing } => "eat", _ => "idle",
    };

    /// <summary>Leaves out what the creature has lost: a limb that was broken off, the marks of a fraught beast once it is calm, or a guard while it is broken. Box groups in the model carry the names.</summary>
    void Dress(Enemy e)
    {
        bool calm = e.Mood == EnemyMood.Calm, bare = Bare > 0; if (e.Broken == _lost && calm == _calm && bare == _bare) return; (_lost, _calm, _bare) = (e.Broken, calm, bare);
        var gone = new List<string>(); if (calm) gone.Add("fraught"); if (bare) gone.Add("guard"); for (int i = 0; e.Kind.Parts is { } p && i < p.Count; i++) if ((e.Broken & 1 << i) != 0) gone.Add(p[i].Name); Model.Hide([.. gone]);
    }
    byte _lost; bool _calm, _bare;
    /// <summary>Seconds until a broken shield is drawn again.</summary>
    public float Bare { get; set; }

    void DrawEnemy(Enemy e, float delta)
    {
        Bare -= delta; Dress(e);
        if (e.Health <= 0)
        {   // tumble away and shrink into the grass
            if (_ground) { _ground = false; Anim.StopAction(); Anim.SetLocomotion("defeated"); }
            if (!e.Grounded) _tumble += delta * 9; else _tumble = Mathf.Lerp(_tumble, MathF.Round(_tumble / Mathf.Tau) * Mathf.Tau, 1 - MathF.Exp(-12 * delta));
            if (e.Boss) _tumble = 0; _fade = MathF.Max(0, e.GoneFor - (e.Boss ? 3.2f : 1.1f)) * (e.Boss ? 1.25f : 2); Pivot(e.Height); Model.Scale = Vector3.One * MathF.Max(.02f, 1 - _fade); return;
        }
        if (e.Tumbling && !e.Grounded) { _tumble += delta * 8; Pivot(e.Height); Anim.SetLocomotion("stagger"); return; }
        if (_tumble != 0) { _tumble = 0; Model.Transform = Transform3D.Identity; }
        float step = Step(e, delta);
        if (e.StaggerLeft > .35f) Anim.SetLocomotion("stagger");
        else if (e.Attack is { Style: AttackStyle.Rush } r && e.AttackTime >= r.Windup && e.AttackTime < r.Windup + r.Active) Anim.SetLocomotion("charge", SpeedNow, .05f);
        else if (SpeedNow > 3) Anim.SetLocomotion("run", step); else if (SpeedNow > .25f) Anim.SetLocomotion("walk", step); else Anim.SetLocomotion("idle", 0, .15f);
        if (e.Attack is { } a && e.AttackTime < a.Windup && e.AttackTime > a.Windup * .72f) Model.SetFlash(.35f * Brightness);          // the moment it commits
        else if (_flash <= 0) Model.SetFlash(0);
    }
    /// <summary>A hero dodging without a direction goes backwards, still facing the enemy, and rolls that way too.</summary>
    public void Dodge()
    {   // only the host and the player themselves know the direction; for everyone else the movement shows it
        var way = Actor is Hero h && h.DodgeDirection.LengthSquared() > .01f ? h.DodgeDirection : Actor.Velocity;
        Anim.PlayAction(System.Numerics.Vector3.Dot(way, Actor.Forward) < -.1f ? "dodge_back" : "dodge");
    }
    /// <summary>Creatures circle and back away with their eyes on the hero. The legs turn to where the body is going, the chest and head stay on the target,
    /// and going backwards plays the steps backwards.</summary>
    /// <returns>Speed for the clip, below zero when it backs away.</returns>
    float Step(Enemy e, float delta)
    {
        float off = SpeedNow > .25f && e.Attack is null && e.StaggerLeft <= .35f ? Mathf.Wrap(Angles.Of(e.Velocity) - e.Yaw, -Mathf.Pi, Mathf.Pi) : 0;
        _backs = MathF.Abs(off) > (_backs ? 1.35f : 1.9f); if (_backs) off = Mathf.Wrap(off + Mathf.Pi, -Mathf.Pi, Mathf.Pi);
        _twist += (Mathf.Clamp(off, -MostTwist, MostTwist) - _twist) * (1 - MathF.Exp(-9 * delta)); if (MathF.Abs(_twist) < .001f) _twist = 0;
        Model.Rotation = new(0, _twist, 0); Anim.SetAim(-_twist, 0); return _backs ? -SpeedNow : SpeedNow;
    }
    const float MostTwist = 1.2f; float _twist; bool _backs;
    void Pivot(float height) { var c = new Vector3(0, height * .5f, 0); var b = Basis.FromEuler(new(_tumble, 0, 0)); Model.Transform = new(b, c - b * c); }

    public void Act(string action, float windup)
    {
        switch (Actor)
        {
            case Hero h:
                if (h.Action.Def is not { } d) return;
                string clip = action switch { "attack.mace.1" => "mace_1", "attack.mace.2" => "mace_2", "attack.mace.3" => "mace_3", "attack.mace.mounted" => ++_swing % 2 == 0 ? "mace_2" : "mace_1", "skill.leap_off" => "leap_land",
                    "attack.bow.3" => "pinning_shot", "attack.staff.1" => "staff_1", "attack.staff.2" => "staff_2", "attack.staff.3" => "arc", "attack.staff.mounted" => ++_swing % 2 == 0 ? "staff_2" : "staff_1",
                    "attack.blades.1" => "blades_1", "attack.blades.2" => "blades_2", "attack.blades.3" => "blades_3", "attack.blades.mounted" => ++_swing % 2 == 0 ? "blades_2" : "blades_1", _ when action.StartsWith("attack.bow", StringComparison.Ordinal) => "bow_shot", _ => action["skill.".Length..] };
                if (clip == "brace") Anim.PlayAction(clip); else Anim.PlayAction(clip, MathF.Max(.02f, windup), action.StartsWith("skill.", StringComparison.Ordinal) ? d.Active : d.Active / HeroSystem.PaceOf(h, d), d.Recovery / HeroSystem.PaceOf(h, d)); break;
            case Mount: Anim.PlayAction("bite", windup, .08f, .35f); break;
            case Enemy { Attack: { Style: AttackStyle.Rush } a }: Anim.PlayAction(a.PoseKey, a.Windup, .02f, .15f); break;
            case Enemy { Attack: { } a }: Anim.PlayAction(a.PoseKey, a.Windup, a.Active, a.Recovery); break;
        }
    }
}
