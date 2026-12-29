using System.Numerics;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.World;
namespace Saddlewild.Sim.Net;

enum Msg : byte
{
    // client to host
    Hello = 1, Ready, Inputs, Command, Leaving,
    // host to client
    Welcome = 32, Refused, Spawned, Appear, Gone, Events, Snapshot, Closing, Character, Bag,
}

/// <summary>One tick of input as sent, with how far in the past the player saw everyone else, in half ticks.</summary>
public readonly record struct SentInput(InputFrame Frame, byte ViewLag)
{
    /// <summary>Rounds to what the wire can carry, so the client predicts with exactly what the host will use.</summary>
    public static InputFrame Round(in InputFrame f)
    {
        var m = new Vector2(Unit(f.Move.X), Unit(f.Move.Y)); if (m.LengthSquared() > 1) m = Vector2.Normalize(m);
        return f with { Move = new(MathF.Truncate(m.X * 127) / 127, MathF.Truncate(m.Y * 127) / 127), AimYaw = Wire.OpenYaw(Wire.PackYaw(f.AimYaw)), AimPitch = MathF.Round(Math.Clamp(float.IsFinite(f.AimPitch) ? f.AimPitch : 0, -1.57f, 1.57f) * 80) / 80 };
    }
    static float Unit(float v) => float.IsFinite(v) ? Math.Clamp(v, -1, 1) : 0;
    // Gaps go in steps of 4 cm, which covers more than any attack turns towards.
    const byte Unsaid = 255, Nobody = 254; const float Step = 0.04f;
    static byte PackGap(float g) => g < 0 ? Nobody : (byte)Math.Min(MathF.Round(g / Step), Nobody - 1);
    static float OpenGap(byte g) => g == Nobody ? -1 : g * Step;
    public static Facing RoundFacing(in Facing f) => new(Wire.OpenYaw(Wire.PackYaw(f.Yaw)), OpenGap(PackGap(f.Gap)));
    internal void Write(WireWriter w)
    {
        w.U16((ushort)Frame.Held); w.I8((sbyte)MathF.Round(Frame.Move.X * 127)); w.I8((sbyte)MathF.Round(Frame.Move.Y * 127)); w.Yaw(Frame.AimYaw); w.I8((sbyte)MathF.Round(Frame.AimPitch * 80)); w.U8(ViewLag);
        if (Frame.Facing is { } f) { w.U8(PackGap(f.Gap)); w.Yaw(f.Yaw); } else w.U8(Unsaid);
    }
    internal static SentInput Read(ref WireReader r, uint tick)
    {
        var held = (Buttons)(r.U16() & 0x7FFF); var move = new Vector2(Math.Max(r.I8(), (sbyte)-127) / 127f, Math.Max(r.I8(), (sbyte)-127) / 127f);
        if (move.LengthSquared() > 1.0001f) move = Vector2.Normalize(move);
        var frame = new InputFrame(tick, held, move, r.Yaw(), r.I8() / 80f); byte lag = r.U8(), gap = r.U8(); return new(gap == Unsaid ? frame : frame with { Facing = new(r.Yaw(), OpenGap(gap)) }, lag);
    }
}

/// <summary>Turns live actors into messages and back.</summary>
public sealed class ActorCodec(IContentDb content)
{
    readonly List<Items.ItemDef> _meals = [.. content.All<Items.ItemDef>().Where(d => d.Meal is not null)];
    readonly IReadOnlyList<ActionDef> _actions = content.All<ActionDef>();
    readonly Dictionary<ContentId, int> _index = content.All<ActionDef>().Select((a, i) => (a.Id, i)).ToDictionary(p => p.Id, p => p.i);

    /// <summary>Something to read an owner's mount into when only what follows it matters.</summary>
    internal Mounts.MountDef AnyMount => content.All<Mounts.MountDef>()[0];
    internal RideTuning AnyRide => content.All<RideTuning>()[0];

    public ushort IndexOf(ActionDef? d) => d is null ? (ushort)0 : (ushort)(_index[d.Id] + 1);
    public ActionDef? Action(int index) => index <= 0 || index > _actions.Count ? null : _actions[index - 1];

    // ---- what others see ----

    /// <summary>What a hero on their feet is doing, sent in the byte that otherwise says how far a fallen one has been helped up.</summary>
    public const byte ClimbingMood = 250, GlidingMood = 251;
    public ActorState Read(Actor a, uint tick)
    {
        ActorFlags f = 0; byte trust = 0, wild = 0; ushort action = 0; float time = 0; var other = EntityId.None; byte mood = 0;
        if (a.Grounded) f |= ActorFlags.Grounded; if (a.InWater) f |= ActorFlags.InWater;
        if (a.StaggerLeft > 0) f |= ActorFlags.Staggered; if (a.StaggerLeft > 0.35f) f |= ActorFlags.Reeling;
        if (a.Action.Def is { } d) { action = IndexOf(d); time = a.Action.Time; }
        switch (a)
        {
            case Hero h: other = h.Riding?.Id ?? EntityId.None; if (h.Seat == 1) f |= ActorFlags.SecondSeat; if (h.Leaping) f |= ActorFlags.Leaping; if (h.DodgeLeft > 0) f |= ActorFlags.Dodging; if (h.RallyLeft > 0) f |= ActorFlags.Rallied; if (h.HiddenLeft > 0) f |= ActorFlags.Hidden; if (h.HawkLeft > 0) f |= ActorFlags.Hawk; if (h.RainLeft > 0) f |= ActorFlags.Raining; if (h is { Alive: false, DownLeft: > 0 }) mood = (byte)(1 + Math.Clamp(h.Help, 0, 1) * 200); else if (h.Climbing) mood = ClimbingMood; else if (h.Gliding) mood = GlidingMood; break;
            case Mount m: if (m.Charging) f |= ActorFlags.Charging; if (m.ChargeWindup > 0) f |= ActorFlags.ChargeWindup; if (m.Skidding) f |= ActorFlags.Skidding; mood = (byte)((int)m.State | (int)m.Doing << 4);
                if (m.Wild is { } wd) { f |= ActorFlags.Wild; trust = (byte)MathF.Round(wd.Trust * 50); wild = (byte)wd.Mood; other = wd.Suitor?.Id ?? EntityId.None; } break;
            case Enemy e:
                other = e.Target?.Id ?? EntityId.None; mood = (byte)e.Mood; if (e.Tumbling) f |= ActorFlags.Tumbling; if (e.Guarding) f |= ActorFlags.Guarding; if (e.Roused > 0) f |= ActorFlags.Roused; if (e.Calm > 0) { f |= ActorFlags.Wild; trust = (byte)MathF.Ceiling(e.Calm * 200); wild = e.Soother is null ? (byte)0 : (byte)1; }
                if (e.Attack is { } atk) { for (int i = 0; i < e.Kind.Attacks.Count; i++) if (ReferenceEquals(e.Kind.Attacks[i], atk)) action = (ushort)(i + 1); time = e.AttackTime; }
                break;
        }
        uint started = tick - Math.Min(tick, (uint)MathF.Round(time * SimConst.TicksPerSecond));
        return new(a.Id, a.Def, a.Feet, a.Velocity, a.Yaw, a.Health, a.MaxHealth, action, started, other, 0) { Flags = f, Mood = mood, Level = (byte)a.Level, Trust = trust, WildMood = wild };
    }

    public static void Write(WireWriter w, in ActorState s, uint tick)
    {
        w.Id(s.Id); w.U16((ushort)s.Flags); w.Place(s.Feet); w.Speed(s.Velocity); w.Yaw(s.Yaw); w.Var((ulong)s.Health); w.Var((ulong)s.MaxHealth); w.U8(s.Level); w.U8(s.Mood); w.Id(s.RidingOn); if ((s.Flags & ActorFlags.Wild) != 0) { w.U8(s.Trust); w.U8(s.WildMood); }
        w.Var(s.ActionIndex); if (s.ActionIndex != 0) w.Var(tick - s.ActionTick);
    }
    public static ActorState Read(ref WireReader r, uint tick)
    {
        var id = r.Id(); var flags = (ActorFlags)r.U16(); var feet = r.Place(); var speed = r.Speed(); float yaw = r.Yaw(); int health = r.Int(), most = r.Int(); byte level = r.U8(), mood = r.U8(); var other = r.Id(); byte trust = 0, wild = 0; if ((flags & ActorFlags.Wild) != 0) { trust = r.U8(); wild = r.U8(); }
        ushort action = (ushort)r.Count(ushort.MaxValue); uint started = action == 0 ? 0 : tick - (uint)Math.Min(r.Var(), tick);
        return new(id, default, feet, speed, yaw, health, most, action, started, other, 0) { Flags = flags, Mood = mood, Level = level, Trust = trust, WildMood = wild };
    }

    // ---- first sight ----

    public static void WriteAppear(WireWriter w, Actor a, uint tick)
    {
        w.U8((byte)Msg.Appear); w.U32(tick); w.Id(a.Id); w.U8(a switch { Hero => 0, Mount => 1, Forage => 3, _ => 2 }); w.Text(a.Def.Value); w.Var((ulong)a.Level); w.Var((ulong)a.Health); w.Var((ulong)a.MaxHealth); w.Place(a.Feet); w.Yaw(a.Yaw);
        switch (a) { case Hero h: w.U8((byte)h.Class); w.Text(h.Name); BagCodec.Look(w, h.Look); break; case Mount m: w.Id(m.Owner?.Id ?? EntityId.None); w.Text(m.Tuning.Id.Value); w.U8((byte)m.State); w.Uid(m.Record); w.Text(m.Look.Saddle); w.Text(m.Look.Barding); w.Text(m.Look.Bell); w.U8(m.Breed); break; case Enemy e: w.Var((ulong)e.Pack); w.U8((byte)e.Mood); w.U8(e.Broken); break; }
    }
    public Actor ReadAppear(ref WireReader r, SimContext ctx, out EntityId owner)
    {
        owner = EntityId.None; var id = r.Id(); byte kind = r.U8(); var def = new ContentId(r.Text()); int level = r.Int(), health = r.Int(), most = r.Int(); var feet = r.Place(); float yaw = r.Yaw(); Actor a;
        switch (kind)
        {
            case 0: { var of = (HeroClass)r.U8(); a = new Hero { Class = of, Name = r.Text(), Skills = new(content, of), Look = BagCodec.Look(ref r) }; break; }
            case 1: { owner = r.Id(); var of = content.Get<Mounts.MountDef>(def); a = new Mount { Kind = of, Tuning = content.Get<RideTuning>(new(r.Text())), HalfWidth = of.BodyHalfWidth, Height = of.BodyHeight, Owner = ctx.Find(owner) as Hero, State = (Mounts.MountState)r.U8(), Record = r.Uid(), Look = new(r.Text(), r.Text(), r.Text()), Breed = r.U8(), Wild = owner == EntityId.None ? new() : null }; break; }
            case 2: { var e = content.Get<EnemyDef>(def); a = new Enemy { Kind = e, Side = Side.Beasts, Pack = r.Int(), Mood = (EnemyMood)r.U8(), Broken = r.U8(), HalfWidth = e.BodyHalfWidth, Height = e.BodyHeight, Home = feet, WanderTo = feet }; break; }
            case 3: a = new Forage { Kind = content.Get<Mounts.ForageDef>(def), HalfWidth = 0.4f, Height = 0.9f }; break;
            default: throw new WireException("unknown kind of actor");
        }
        a.Id = id; a.Def = def; a.Level = level; a.Health = health; a.MaxHealth = most; a.Place(feet, yaw); a.Grounded = true; return a;
    }

    // ---- everything the owner needs to carry on from ----
    // Exact, not rounded: replaying the same inputs from here must give the host's own numbers.
    // A field added to Hero, Mount or Actor belongs here or in OwnerFields.NotSent, and a test says so.

    public void WriteOwner(WireWriter w, Hero h, Mount? m)
    {
        Common(w, h);
        w.Var((ulong)h.Level); w.Signed(h.Xp); w.U16((ushort)h.Previous); w.U16((ushort)h.Buffered); w.F32(h.BufferLeft); foreach (float c in h.Cooldowns) w.F32(c);
        w.F32(h.DodgeLeft); w.F32(h.DodgeWait); w.F32(h.Coyote); w.F32(h.AimYaw); w.F32(h.RallyLeft); w.F32(h.HealLeft); w.F32(h.DefeatedLeft); w.F32(h.SinceHurt); w.F32(h.LeapPower); w.Exact(h.DodgeDirection);
        w.U8((byte)h.Combo); w.F32(h.ComboLeft); w.Bool(h.Leaping); w.Bool(h.JumpHeld); w.Var((ulong)h.Potions); w.F32(h.WantsMount); w.Exact(h.Campfire); w.Exact(h.LastSafe); w.Id(h.Focus); w.F32(h.LungeGap); w.F32(h.DownLeft); w.F32(h.Help); w.Var((ulong)h.PartyLow); w.Var((ulong)h.PartyHigh); w.Var(h.LastCommand); w.U8((byte)h.Difficulty);
        w.Exact(h.Rush); w.F32(h.RushLeft); w.F32(h.HiddenLeft); w.F32(h.HawkLeft); w.F32(h.RainLeft); w.F32(h.Arms); w.F32(h.ClimbOn); w.Bool(h.Climbing); w.Bool(h.Gliding);
        var g = h.Gear; w.F32(g.Damage); w.F32(g.Copper); w.F32(g.Speed); w.F32(g.Handling); w.F32(g.Mounted); w.F32(g.Armour); w.F32(g.Health); w.F32(g.Mending); w.F32(g.Breath);
        w.U8((byte)(h.Meal is { } eaten ? _meals.IndexOf(eaten) + 1 : 0)); w.F32(h.MealLeft);
        w.U8((byte)(h.Skills?.Nodes.Count ?? 0)); if (h.Skills is { } book) foreach (var n in book.Nodes) w.U8((byte)book.Rank(n.Id));
        bool behind = h.Seat == 1 && h.Riding is not null; w.U8((byte)((h.Riding is not null && !behind ? 1 : 0) | (m is not null ? 2 : 0) | (behind ? 4 : 0))); if (behind) w.Id(h.Riding!.Id);
        if (m is null) return;
        w.Id(m.Id); Common(w, m); w.Var((ulong)m.Level); w.U8((byte)m.State);
        w.F32(m.Meter); w.F32(m.YawRate); w.F32(m.Speed); w.F32(m.ChargeWindup); w.F32(m.ChargeLeft); w.F32(m.FireTimer); w.F32(m.RunOn); w.F32(m.StuckFor); w.F32(m.BiteWait); w.F32(m.RetreatLeft); w.F32(m.SinceHurt); w.Bool(m.Skidding); w.Bool(m.WarnedLow); w.U8((byte)m.Doing); w.U8((byte)m.Wingbeats); w.F32(m.BeatWait); w.F32(m.FloatFor); w.F32(m.DropFrom); w.Id(m.DropMark); m.Gear.Write(w); w.F32(m.ShellFor);
    }
    /// <summary>Returns the id of the mount the state is about, or None. The caller must check it is the one it gave.</summary>
    /// <param name="behind">The friend's mount they are riding on, for the caller to seat them on, or None.</param>
    public EntityId ReadOwner(ref WireReader r, Hero h, Mount? m, out EntityId behind)
    {
        Common(ref r, h);
        h.Level = r.Int(); h.Xp = r.Signed(); h.Previous = (Buttons)r.U16(); h.Buffered = (Buttons)r.U16(); h.BufferLeft = r.F32(); for (int i = 0; i < h.Cooldowns.Length; i++) h.Cooldowns[i] = r.F32();
        h.DodgeLeft = r.F32(); h.DodgeWait = r.F32(); h.Coyote = r.F32(); h.AimYaw = r.F32(); h.RallyLeft = r.F32(); h.HealLeft = r.F32(); h.DefeatedLeft = r.F32(); h.SinceHurt = r.F32(); h.LeapPower = r.F32(); h.DodgeDirection = r.Exact();
        h.Combo = r.U8() % 3; h.ComboLeft = r.F32(); h.Leaping = r.Bool(); h.JumpHeld = r.Bool(); h.Potions = r.Int(); h.WantsMount = r.F32(); h.Campfire = r.Exact(); h.LastSafe = r.Exact(); h.Focus = r.Id(); h.LungeGap = r.F32(); h.DownLeft = r.F32(); h.Help = r.F32(); h.PartyLow = r.Int(); h.PartyHigh = r.Int(); h.LastCommand = (uint)r.Var(); h.Difficulty = (Difficulty)Math.Min(r.U8(), (byte)Difficulty.Fierce);
        h.Rush = r.Exact(); h.RushLeft = r.F32(); h.HiddenLeft = r.F32(); h.HawkLeft = r.F32(); h.RainLeft = r.F32(); h.Arms = r.F32(); h.ClimbOn = r.F32(); h.Climbing = r.Bool(); h.Gliding = r.Bool();
        h.Gear = new(r.F32(), r.F32(), r.F32(), r.F32(), r.F32(), r.F32(), r.F32(), r.F32(), r.F32());
        int meal = r.U8(); h.Meal = meal > 0 && meal <= _meals.Count ? _meals[meal - 1] : null; h.MealLeft = r.F32();
        for (int i = 0, n = r.U8(); i < n; i++) { int rank = r.U8(); h.Skills?.Set(i, rank); }
        byte has = r.U8(); h.Riding = null; h.Seat = (byte)((has & 4) != 0 ? 1 : 0); behind = h.Seat == 1 ? r.Id() : EntityId.None;
        if ((has & 2) == 0) return EntityId.None;
        if (m is null) throw new WireException("state for a mount that has not appeared");
        var id = r.Id(); Common(ref r, m); m.Level = r.Int(); m.State = (Mounts.MountState)r.U8(); m.Rider = (has & 1) != 0 ? h : null; h.Riding = (has & 1) != 0 ? m : null;
        m.Meter = r.F32(); m.YawRate = r.F32(); m.Speed = r.F32(); m.ChargeWindup = r.F32(); m.ChargeLeft = r.F32(); m.FireTimer = r.F32(); m.RunOn = r.F32(); m.StuckFor = r.F32(); m.BiteWait = r.F32(); m.RetreatLeft = r.F32(); m.SinceHurt = r.F32(); m.Skidding = r.Bool(); m.WarnedLow = r.Bool(); m.Doing = (Mounts.MountDoing)r.U8(); m.Wingbeats = r.U8(); m.BeatWait = r.F32(); m.FloatFor = r.F32(); m.DropFrom = r.F32(); m.DropMark = r.Id(); m.Gear = Mounts.MountGear.Read(ref r); m.ShellFor = r.F32(); return id;
    }
    void Common(WireWriter w, Actor a)
    {
        w.Var((ulong)a.Health); w.Var((ulong)a.MaxHealth); w.F32(a.Armour); w.Exact(a.Feet); w.Exact(a.Velocity); w.F32(a.Yaw); w.Bool(a.Grounded); w.Bool(a.InWater); w.F32(a.StaggerLeft); w.F32(a.SafeLeft);
        w.Var(IndexOf(a.Action.Def)); if (a.Action.Def is null) return;
        w.F32(a.Action.Time); w.Signed(a.Action.Struck); w.U32(a.Action.StartTick); w.Bool(a.Action.Released);
    }
    void Common(ref WireReader r, Actor a)
    {
        a.Health = r.Int(); a.MaxHealth = r.Int(); a.Armour = r.F32(); a.Feet = r.Exact(); a.Velocity = r.Exact(); a.Yaw = r.F32(); a.Grounded = r.Bool(); a.InWater = r.Bool(); a.StaggerLeft = r.F32(); a.SafeLeft = r.F32();
        var def = Action(r.Count(ushort.MaxValue)); var ids = a.Action.HitIds; a.Action = new() { HitIds = ids }; if (def is null) return;
        a.Action = new() { Def = def, Time = r.F32(), Struck = (int)r.Signed(), StartTick = r.U32(), Released = r.Bool(), HitIds = ids };
    }
}

/// <summary>Movement fields that are deliberately not sent to their owner, with the reason.</summary>
public static class OwnerFields
{
    public static readonly IReadOnlyDictionary<string, string> NotSent = new Dictionary<string, string>
    {
        ["Id"] = "sent once, on first sight", ["Def"] = "sent once", ["Side"] = "never changes", ["HalfWidth"] = "set from the kind", ["Height"] = "set from the kind",
        ["PrevFeet"] = "only for drawing", ["PrevYaw"] = "only for drawing", ["Class"] = "sent once", ["Name"] = "sent once", ["Input"] = "the client made it",
        ["Kind"] = "sent once", ["Tuning"] = "sent once", ["Owner"] = "sent once", ["Companion"] = "sent once", ["Riding"] = "sent as a flag", ["Seat"] = "sent as a flag", ["Rider"] = "sent as a flag", ["Passenger"] = "read from the friend's own state",
        ["Interact"] = "used up by the host within the tick", ["Swap"] = "used up by the host within the tick", ["Rushed"] = "used up within the tick", ["Stable"] = "sent whole as StableTold", ["Record"] = "sent once", ["Breed"] = "sent once", ["Wild"] = "nobody owns a wild one",
        ["Facts"] = "each change is sent as FactRaised", ["Character"] = "only for saving", ["Tracked"] = "the client chose it", ["Talk"] = "each turn is sent as TalkTurned",
        ["Items"] = "sent whole when it changes", ["Look"] = "sent on first sight and when it changes",
        ["ChargeHits"] = "the client keeps its own, so a replay never strikes twice",
    };
}

/// <summary>Checks that both machines have the same game and grow the same land.</summary>
public static class WorldCheck
{
    const ulong Start = 14695981039346656037, Prime = 1099511628211;
    /// <summary>Covers the content files and the event list.</summary>
    public static ulong BuildStamp { get; } = Stamp();
    static ulong Stamp()
    {
        ulong h = Start; var from = typeof(WorldCheck).Assembly;
        foreach (string name in from.GetManifestResourceNames().Where(n => n.StartsWith("data/", StringComparison.Ordinal)).Order(StringComparer.Ordinal))
        {
            // Compare the text, not the line endings a checkout may have changed.
            using var s = new StreamReader(from.GetManifestResourceStream(name)!); foreach (char c in name) h = (h ^ c) * Prime; foreach (char c in s.ReadToEnd()) if (c != '\r') h = (h ^ c) * Prime;
        }
        foreach (char c in EventCodec.Signature) h = (h ^ c) * Prime;
        return h;
    }
    /// <summary>Hashes chunks from the middle of the world out to its edge.</summary>
    public static ulong TerrainHash(IWorldGenerator g, uint seed)
    {
        const int P = SimConst.ChunkCubes + 2; var cubes = new byte[P * P * P]; ulong h = Start; var r = new SimRandom(seed ^ 0x5add1e);
        for (int i = 0; i < 64; i++)
        {
            int reach = i < 16 ? 4 : SimConst.WorldMetres / 32; int x = r.Range(-reach, reach), z = r.Range(-reach, reach), y = g.SurfaceCube(seed, x * 32 + 16, z * 32 + 16) >> 5;
            g.FillChunk(seed, new(x, y, z), cubes); foreach (byte b in cubes) h = (h ^ b) * Prime;
        }
        return h;
    }
}
