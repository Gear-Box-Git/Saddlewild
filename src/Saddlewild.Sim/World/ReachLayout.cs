using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.World;

/// <summary>What one seed makes of the plan: heights of places, winding roads and rivers, and the buildings. Built once, then only read. Lengths in cubes.</summary>
public sealed class ReachLayout
{
    internal struct Segment { public float Ax, Az, Dx, Dz, Ha, Dh, Inverse; public int Road; }
    internal struct Pad { public float X, Z, Height, Flat2, Reach2, Basin; public bool Isle; }
    internal readonly struct Column(float height, float fern, float rust, float white, float road, float pad, byte sand = 0)
    { public readonly float Height = height, Fern = fern, Rust = rust, White = white, Road = road, Pad = pad; 
        /// <summary>1 on a bank of sand, where nothing grows; 2 on the beach of an isle, where palms do; 3 in a pool, which has a floor of rock and weed.</summary>
        public readonly byte Sand = sand; }

    const int Cell = 128, Half = 25, Across = Half * 2;               // index squares of 64 m
    const float RiverReach = 64, RoadReach = 26, SandReach = 62, BasinFloor = ReachGenerator.WaterCube - 1.5f, BasinSlope = 26, Steepest = 0.32f;
    public const float RoadHalf = 5;

    public uint Seed { get; }
    public ReachPlan Plan { get; }
    /// <summary>One for each place, in the plan's order, then the yards.</summary>
    internal readonly Pad[] Pads; internal readonly Segment[] Rivers, Roads, Sands; internal readonly Structure[] Structures;
    readonly int[][] _pads, _rivers, _roads, _sands;
    /// <summary>The land beyond the sea, or null where the plan has no landing.</summary>
    public FarLand? Far { get; }

    public ReachLayout(ReachPlan plan, uint seed)
    {
        Plan = plan; Seed = seed;
        _pads = Empty(); _rivers = Empty(); _roads = Empty(); _sands = Empty(); Roads = []; var made = new List<Segment>();
        // Sandbars first of all, for they are part of the sea bed. The number of the road holds which bar, the height its half width.
        for (int i = 0; i < plan.Sandbars.Count; i++) { var bar = plan.Sandbars[i]; for (int k = 0; k + 1 < bar.Course.Count; k++) made.Add(Line((bar.Course[k].X * 2, bar.Course[k].Y * 2), (bar.Course[k + 1].X * 2, bar.Course[k + 1].Y * 2), bar.Width, bar.Width)); }
        Sands = [.. made]; Index(_sands, Sands, SandReach + 46); made.Clear();
        // Places first: each takes the height of the land it stands on.
        Pads = new Pad[plan.Locations.Count];
        for (int i = 0; i < Pads.Length; i++)
        {
            var l = plan.Locations[i]; float x = l.Centre.X * 2, z = l.Centre.Y * 2, flat = l.FlatRadius * 2, reach = flat * 1.5f + (l.Isle ? 84 : 34);
            float h = l.Height > 0 ? l.Height * 2 : Natural(x, z).Height;
            h = l.Isle ? ReachGenerator.WaterCube + 5 + Noise.Unit(i, 3, seed + 91) * 4 : Math.Max(h, ReachGenerator.WaterCube + 4);
            Pads[i] = new() { X = x, Z = z, Height = h, Flat2 = flat * flat, Reach2 = reach * reach, Isle = l.Isle, Basin = l.Basin * 2 };
        }
        // Roads must never be too steep to walk, so neighbours pull each other down.
        for (int pass = 0; pass < 60; pass++)
        {
            bool moved = false;
            foreach (var (a, b) in plan.Roads)
            {
                var (from, to) = (Door(a, b), Door(b, a)); float dx = from.X - to.X, dz = from.Z - to.Z, most = Steepest * 0.7f * Length(dx, dz);
                int high = Pads[a].Height > Pads[b].Height ? a : b, low = a + b - high;
                if (Pads[high].Height - Pads[low].Height <= most + 0.01f) continue;
                if (plan.Locations[high].Height > 0) Pads[low].Height = Pads[high].Height - most; else Pads[high].Height = Pads[low].Height + most;
                moved = true;
            }
            if (!moved) break;
        }
        // Yards share the height of their place, once that is settled.
        var yards = new List<Pad>();
        for (int i = 0; i < Pads.Length; i++)
            if (plan.Locations[i].Yard is { } y) { float flat = y.Radius * 2, reach = flat * 1.25f + 30; yards.Add(Pads[i] with { Basin = 0, X = Pads[i].X + y.Offset.X * 2, Z = Pads[i].Z + y.Offset.Y * 2, Flat2 = flat * flat, Reach2 = reach * reach }); }
        Pads = [.. Pads, .. yards];
        if (plan.Landing is { } shore)
        {
            float flat = shore.FlatRadius * 2, reach = flat * 1.5f + 34; var pad = new Pad { X = shore.Centre.X * 2, Z = shore.Centre.Y * 2, Height = ReachGenerator.WaterCube + 5, Flat2 = flat * flat, Reach2 = reach * reach };
            Far = new(this, shore, pad); Pads = [.. Pads, pad];
        }
        for (int i = 0; i < Pads.Length; i++) { float r = ReachOf(Pads[i]); Put(_pads, i, Pads[i].X - r, Pads[i].Z - r, Pads[i].X + r, Pads[i].Z + r); }

        foreach (var course in plan.Rivers)
            for (int k = 0; k + 1 < course.Length; k++)
            {
                const int Parts = 7; var a = course[Math.Max(0, k - 1)]; var b = course[k]; var c = course[k + 1]; var d = course[Math.Min(course.Length - 1, k + 2)];
                // A smooth curve through the marked points, in cubes.
                static float Curve(float a, float b, float c, float d, float t) => 2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t;
                (float, float) On(int part) { float t = part / (float)Parts; return Wander(Curve(a.X, b.X, c.X, d.X, t), Curve(a.Z, b.Z, c.Z, d.Z, t)); }
                for (int part = 0; part < Parts; part++) made.Add(Line(On(part), On(part + 1), 0, 0));
            }
        Rivers = [.. made]; Index(_rivers, Rivers, RiverReach);
        made.Clear(); for (int i = 0; i < plan.Roads.Count; i++) Road(made, i, Door(plan.Roads[i].From, plan.Roads[i].To), Door(plan.Roads[i].To, plan.Roads[i].From));
        if (Far is not null)
        {
            // A dry, straight causeway from the last place on the coast. The land beyond only has to know where it comes ashore.
            int start = made.Count; Road(made, plan.Roads.Count, Pads[plan.CausewayFrom], Pads[^1], ReachGenerator.WaterCube + 3); Far = new(Far, [.. made.Skip(start)]);
        }
        Roads = [.. made]; Index(_roads, Roads, RoadReach);
        for (int i = 0; i < plan.Locations.Count; i++) if (Structure.FloorOf(plan.Locations[i].Id) is { } floor) _floors.Add((Pads[i], floor));
        Structures = Structure.Build(this);
    }

    /// <summary>The end of a road at one place: its middle, or the door nearest to the other end.</summary>
    Pad Door(int at, int other)
    {
        var p = Pads[at]; if (Plan.Locations[at].Doors is not { Count: > 0 } doors) return p;
        var best = doors[0]; float near = float.MaxValue; foreach (var d in doors) { float x = p.X + d.X * 2 - Pads[other].X, z = p.Z + d.Y * 2 - Pads[other].Z; if (x * x + z * z < near) (near, best) = (x * x + z * z, d); }
        return p with { X = p.X + best.X * 2, Z = p.Z + best.Y * 2, Flat2 = 16 * 16 };
    }
    /// <summary>Places with floors on several levels: each says how high the ground stands at a cube, counted from its own ground level, or null outside.</summary>
    readonly List<(Pad Pad, Func<int, int, int?> Floor)> _floors = [];
    Column Floored(in Column c, int cubeX, int cubeZ)
    {
        foreach (var (p, floor) in _floors) if (Math.Abs(cubeX - p.X) < 160 && Math.Abs(cubeZ - p.Z) < 160 && floor(cubeX - (int)p.X, cubeZ - (int)p.Z) is { } level) return new(Noise.Floor(p.Height) + level + 0.5f, c.Fern, c.Rust, c.White, c.Road, 1);
        return c;
    }

    static int[][] Empty() { var all = new int[Across * Across][]; Array.Fill(all, []); return all; }
    static int Square(float x, float z) { int a = Math.Clamp(Noise.Floor(x / Cell) + Half, 0, Across - 1), b = Math.Clamp(Noise.Floor(z / Cell) + Half, 0, Across - 1); return a + b * Across; }
    static void Put(int[][] to, int item, float x0, float z0, float x1, float z1)
    {
        int a = Square(x0, z0), b = Square(x1, z1);
        for (int z = a / Across; z <= b / Across; z++) for (int x = a % Across; x <= b % Across; x++) { ref var s = ref to[x + z * Across]; s = [.. s, item]; }
    }
    static void Index(int[][] to, Segment[] all, float reach)
    {
        for (int i = 0; i < all.Length; i++)
        {
            var s = all[i]; float bx = s.Ax + s.Dx, bz = s.Az + s.Dz;
            Put(to, i, Math.Min(s.Ax, bx) - reach, Math.Min(s.Az, bz) - reach, Math.Max(s.Ax, bx) + reach, Math.Max(s.Az, bz) + reach);
        }
    }
    /// <summary>Square root by repeated division, to stay with plain arithmetic.</summary>
    internal static float Length(float x, float z) { float n = x * x + z * z; if (n <= 0) return 0; float r = Math.Abs(x) + Math.Abs(z); for (int i = 0; i < 8; i++) r = 0.5f * (r + n / r); return r; }
    static float ReachOf(in Pad p) => RootOf(p.Reach2);
    static float RootOf(float n) { float r = n > 1 ? n / 2 : 1; for (int i = 0; i < 24; i++) r = 0.5f * (r + n / r); return r; }
    static Segment Line((float X, float Z) a, (float X, float Z) b, float ha, float hb)
    { float dx = b.X - a.X, dz = b.Z - a.Z; return new() { Ax = a.X, Az = a.Z, Dx = dx, Dz = dz, Ha = ha, Dh = hb - ha, Inverse = 1 / Math.Max(0.001f, dx * dx + dz * dz) }; }
    (float, float) Wander(float x, float z) => (x + (Noise.At(x, z, 210, Seed + 41) - 0.5f) * 84, z + (Noise.At(x, z, 210, Seed + 42) - 0.5f) * 84);

    /// <param name="dry">For a causeway: the lowest it may lie. It also runs straight.</param>
    internal void Road(List<Segment> into, int road, in Pad a, in Pad b, float dry = 0)
    {
        float floor = dry > 0 ? dry : ReachGenerator.WaterCube - 1, dx = b.X - a.X, dz = b.Z - a.Z, length = Length(dx, dz); int n = Math.Max(4, (int)(length / 14));
        var at = new (float X, float Z)[n + 1]; var h = new float[n + 1];
        // Straight inside both places, so that streets and buildings can be planned; winding only outside.
        float leaveA = RootOf(a.Flat2), leaveB = RootOf(b.Flat2);
        for (int i = 0; i <= n; i++)
        {
            float t = i / (float)n, sway = dry > 0 ? 0 : 4 * t * (1 - t) * Math.Min(90, length * 0.3f) * Noise.Smooth((t * length - leaveA) / 60) * Noise.Smooth(((1 - t) * length - leaveB) / 60), x = a.X + dx * t, z = a.Z + dz * t;
            float off = (Noise.At(x, z, 130, Seed + 45) - 0.5f) * 2 * sway; at[i] = (x - dz / length * off, z + dx / length * off);
            h[i] = Math.Max(Natural(at[i].X, at[i].Z).Height, floor);
        }
        h[0] = a.Height; h[n] = b.Height;
        for (int round = 0; round < 3; round++) for (int i = 1; i < n; i++) h[i] = Math.Max((h[i - 1] + h[i] * 2 + h[i + 1]) * 0.25f, floor);
        // Level inside both places, so that roads meet there without a step.
        float flatA = RootOf(a.Flat2) + 14, flatB = RootOf(b.Flat2) + 14; flatA *= flatA; flatB *= flatB; var (from, to) = ((a.X, a.Z), (b.X, b.Z));
        bool Level(int i) { float ax = at[i].X - from.X, az = at[i].Z - from.Z, bx = at[i].X - to.X, bz = at[i].Z - to.Z; return ax * ax + az * az < flatA || bx * bx + bz * bz < flatB; }
        float Most(int i) => Level(i) && Level(i - 1) ? 0 : Steepest * Length(at[i].X - at[i - 1].X, at[i].Z - at[i - 1].Z);
        // Squeeze between what both ends allow, then limit each step.
        var up = new float[n + 1]; float along = 0; for (int i = 1; i <= n; i++) up[i] = along += Most(i);
        for (int i = 1; i < n; i++)
        {
            float back = along - up[i];
            h[i] = Math.Min(h[i], Math.Min(h[0] + up[i], h[n] + back)); h[i] = Math.Max(h[i], Math.Max(h[0] - up[i], h[n] - back));
        }
        for (int i = 1; i < n; i++) h[i] = Math.Clamp(h[i], h[i - 1] - Most(i), h[i - 1] + Most(i));
        for (int i = n - 1; i > 0; i--) h[i] = Math.Clamp(h[i], h[i + 1] - Most(i + 1), h[i + 1] + Most(i + 1));
        for (int i = 0; i < n; i++) into.Add(Line(at[i], at[i + 1], h[i], h[i + 1]) with { Road = road });
    }

    static float Inside(float x, float z, float cx, float cz, float rx, float rz) { float a = (x - cx) / rx, b = (z - cz) / rz; return a * a + b * b; }
    internal static float Terrace(float h, float step, float sharp, float riser)
    {
        float q = h / step; int f = Noise.Floor(q); return Noise.Mix(h, (f + Noise.Smooth((q - f - 0.4f) / riser)) * step, sharp);
    }

    /// <summary>The land with places and rivers, before roads.</summary>
    Column Natural(float x, float z)
    {
        if (x >= FarLand.West && Far is not null) return Far.Natural(x, z);
        uint s = Seed; float warp = (Noise.At(x, z, 420, s + 51) - 0.5f) * 0.58f + (Noise.At(x, z, 150, s + 52) - 0.5f) * 0.24f + (Noise.At(x, z, 44, s + 53) - 0.5f) * 0.06f;
        float rustQ = Inside(x, z, -1420, -1640, 1300, 1120) + warp, whiteQ = Inside(x, z, 1300, -1740, 1330, 1120) + warp, seaQ = Inside(x, z, 1080, 2180, 1330, 1170) + warp;
        float rust = 1 - Noise.Smooth((rustQ - 0.80f) / 0.24f), white = 1 - Noise.Smooth((whiteQ - 0.86f) / 0.28f), sea = 1 - Noise.Smooth((seaQ - 0.86f) / 0.20f);
        float fern = 1 - Noise.Smooth((Inside(x, z, -1720, 1380, 1230, 1300) + warp - 0.84f) / 0.24f);

        float broad = Noise.At(x, z, 210, s + 1), middle = Noise.At(x, z, 70, s + 2), fine = Noise.At(x, z, 24, s + 3);
        float h = 23 + broad * 20 + middle * 7 + fine * 1.6f + fern * (2 + broad * 7 + middle * 3);
        if (rust > 0)
        {
            float u = (x + z) * 0.7f, v = (z - x) * 0.7f, a = Noise.At(u, v, 250, s + 5) - 0.5f, b = Noise.At(u * 0.9f + v * 0.4f, v * 0.9f - u * 0.4f, 170, s + 6) - 0.5f; a = a < 0 ? -a : a; b = b < 0 ? -b : b;
            float gap = Math.Min(a, b * 1.3f), top = 60 + broad * 26 + middle * 9;
            float land = Noise.Mix(27 + middle * 6, top, Noise.Smooth((gap - 0.035f) / 0.10f));
            h = Noise.Mix(h, Terrace(land + fine * 2, 10, 0.88f, 0.28f), rust);
        }
        if (white > 0)
        {
            float ridge = Noise.At(x, z, 190, s + 7) - 0.5f; ridge = ridge < 0 ? -ridge : ridge;
            float land = 32 + Noise.Smooth((1.04f - whiteQ) / 0.86f) * 128 + (0.25f - ridge) * 62 + middle * 16 + fine * 2.4f;
            // Two horns stand over the snowfield, clear of every place.
            float rough = (Noise.At(x, z, 62, s + 13) - 0.5f) * 0.55f + (middle - 0.5f) * 0.3f, h1 = Length((x - 1610) / 285, (z + 1930) / 295), h2 = Length((x - 1120) / 245, (z + 2130) / 225);
            float horn = Math.Max(0, 1 - h1 - rough * Noise.Smooth(h1 * 2.5f)), second = Math.Max(0, 1 - h2 - rough * Noise.Smooth(h2 * 2.5f));
            float horns = horn * (0.55f + horn * 0.45f) * 210 + second * (0.55f + second * 0.45f) * 140; land += horns;
            float sharp = Noise.Smooth((Noise.At(x, z, 160, s + 8) - 0.30f) / 0.22f);
            h = Noise.Mix(h, Math.Max(26, Terrace(land, 23, sharp * 0.94f, 0.10f) - Math.Max(0, land - horns - 150) * 0.4f), white);
        }
        if (sea > 0) h = Noise.Mix(h, 5 + middle * 6 + fine * 2, sea);
        // The calm clearing at the start.
        float r2 = (x * x + z * z) / (155f * 155f); if (r2 < 1.3f) h = Noise.Mix(h, 31, (1 - Noise.Smooth((r2 - 0.25f) / 1.0f)) * 0.9f);
        // Cliffs drop into open water on every side.
        float ex = x / 2960, ez = z / 2960; ex *= ex; ez *= ez;
        float edge = Noise.Smooth((ex * ex + ez * ez + warp * 0.55f + (fine - 0.5f) * 0.03f - 0.86f) / 0.10f); float rim = Noise.Smooth((Math.Max(ex, ez) - 0.955f) / 0.045f); if (rim > edge) edge = rim; if (edge > 0) h = Noise.Mix(h, 5 + middle * 4, edge);

        int sq = Square(x, z); float pad = 0; byte sand = 0;
        if (_sands[sq].Length > 0)
        {   // the bank winds because the land under it is asked for a little to one side
            float bx = x + (Noise.At(x, z, 75, s + 14) - 0.5f) * 40, bz = z + (Noise.At(x, z, 75, s + 15) - 0.5f) * 40, off = float.MaxValue, half = 0;
            foreach (int i in _sands[sq]) { float d2 = Near(Sands[i], bx, bz, out _); if (d2 < off) (off, half) = (d2, Sands[i].Ha); }
            if (off < SandReach * SandReach) { off = RootOf(off); half *= 0.85f + Noise.At(x, z, 40, s + 16) * 0.5f; h = Math.Max(h, Noise.Mix(20.2f + middle * 1.6f, 5, Noise.Smooth((off - half) / (SandReach - half)))); sand = (byte)(h < 23 ? 1 : 0); }
        }
        foreach (int i in _pads[sq])
        {
            ref readonly var p = ref Pads[i]; float dx = x - p.X, dz = z - p.Z, d2 = dx * dx + dz * dz; if (d2 >= p.Reach2) continue;
            float ragged = p.Isle ? (Noise.At(x, z, 34, s + 9) - 0.5f) * 0.5f : 0, w = 1 - Noise.Smooth((d2 - p.Flat2) / (p.Reach2 - p.Flat2) + (d2 > p.Flat2 ? ragged : 0));
            h = Noise.Mix(h, p.Height, w); if (p.Isle) h += 4 * w * (1 - w) * (Noise.At(x, z, 60, s + 12) * 24 - 1);
            if (p.Basin > 0) h = Math.Min(h, Noise.Mix(BasinFloor, Math.Max(h, p.Height), Noise.Smooth((Length(dx, dz) - p.Basin) / BasinSlope))); if (p.Basin > 0 && dx * dx + dz * dz < (p.Basin + BasinSlope) * (p.Basin + BasinSlope)) sand = 3;
            if (w > pad) pad = w; if (w > 0.75f && dx * dx + dz * dz > (p.Basin + BasinSlope) * (p.Basin + BasinSlope)) sand = 0; if (p.Isle && w > 0.03f && w + ragged * 0.5f < 0.88f && sand == 0) sand = 2;
        }
        float near = RiverReach * RiverReach;
        foreach (int i in _rivers[sq]) near = Math.Min(near, Near(Rivers[i], x, z, out _));
        if (near < RiverReach * RiverReach)
        {
            float half = 3 + Noise.At(x, z, 90, s + 10) * 9, w = Noise.Smooth((near - half * half) / (RiverReach * RiverReach * 0.7f)); h = Math.Min(h, Noise.Mix(14, Math.Max(h, 22), w));
        }
        return new(h, fern, rust, white, 0, pad, sand);
    }

    static float Near(in Segment s, float x, float z, out float t)
    {
        float px = x - s.Ax, pz = z - s.Az; t = (px * s.Dx + pz * s.Dz) * s.Inverse; t = t < 0 ? 0 : t > 1 ? 1 : t; px -= s.Dx * t; pz -= s.Dz * t; return px * px + pz * pz;
    }

    /// <summary>The finished land at one cube.</summary>
    internal Column At(int cubeX, int cubeZ) => _floors.Count == 0 ? Open(cubeX, cubeZ) : Floored(Open(cubeX, cubeZ), cubeX, cubeZ);
    Column Open(int cubeX, int cubeZ)
    {
        float x = cubeX + 0.5f, z = cubeZ + 0.5f; var c = Natural(x, z);
        // The nearest point of each road counts; where roads meet, their levels blend so that no step is left between them.
        const float Edge2 = RoadReach * RoadReach, Core2 = RoadHalf * RoadHalf * 1.3f;
        float near = Edge2, sum = 0, share = 0, best = Edge2, level = 0; int road = -1; var far = x >= FarLand.West && Far is not null ? Far.Near(x, z) : null; var nearby = far is null ? _roads[Square(x, z)] : []; int count = far?.Length ?? nearby.Length;
        for (int k = 0; k <= count; k++)
        {
            int now = k == count ? -2 : far is null ? Roads[nearby[k]].Road : far[k].Road;
            if (now != road)
            {
                if (best < Edge2) { float v = 1 - Noise.Smooth((best - Core2) / (Edge2 - Core2)); v /= (best + 6) * (best + 6); sum += level * v; share += v; near = Math.Min(near, best); }
                (road, best) = (now, Edge2); if (now < 0) break;
            }
            ref readonly var s = ref far is null ? ref Roads[nearby[k]] : ref far[k]; float d = Near(s, x, z, out float t); if (d < best) { best = d; level = s.Ha + s.Dh * t; }
        }
        if (share <= 0) return c;
        level = sum / share; float w = 1 - Noise.Smooth((near - Core2) / (Edge2 - Core2));
        return new(Noise.Mix(c.Height, level, w), c.Fern, c.Rust, c.White, near < RoadHalf * RoadHalf ? 1 : w * 0.99f, c.Pad, c.Sand);
    }

    /// <summary>The road from one place to a neighbour, as points in metres, about seven apart.</summary>
    public IReadOnlyList<System.Numerics.Vector2> Way(ContentId from, ContentId to)
    {
        var at = Plan.Locations; int road = -1; bool back = false; for (int i = 0; i < Plan.Roads.Count; i++) { var (a, b) = Plan.Roads[i]; if (at[a].Id == from && at[b].Id == to) (road, back) = (i, false); if (at[b].Id == from && at[a].Id == to) (road, back) = (i, true); }
        if (road < 0) throw new ArgumentException($"no road joins {from} and {to}");
        var way = new List<System.Numerics.Vector2>(); foreach (var s in Roads) if (s.Road == road) { if (way.Count == 0) way.Add(new(s.Ax / 2, s.Az / 2)); way.Add(new((s.Ax + s.Dx) / 2, (s.Az + s.Dz) / 2)); }
        if (back) way.Reverse(); return way;
    }

    internal bool ClearOfRoads(float x, float z, float gap)
    { foreach (var s in Roads) if (Near(s, x, z, out _) < gap * gap) return false; return true; }
    /// <summary>Ground cube at the middle of a place.</summary>
    public int PlaceCube(int location) => Noise.Floor(At((int)Pads[location].X, (int)Pads[location].Z).Height);

    /// <summary>Points along every road, a cube apart or closer, for checking that all of them can be walked.</summary>
    public IEnumerable<(int Road, int X, int Z)> RoadCubes() => CubesOf(Roads);
    internal static IEnumerable<(int Road, int X, int Z)> CubesOf(Segment[] all)
    {
        for (int i = 0; i < all.Length; i++)
        {
            var s = all[i]; int n = (int)(Length(s.Dx, s.Dz) * 1.5f) + 1;
            for (int k = 0; k <= n; k++) yield return (i, Noise.Floor(s.Ax + s.Dx * k / n), Noise.Floor(s.Az + s.Dz * k / n));
        }
    }
}
