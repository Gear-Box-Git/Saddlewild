using System.Numerics; using System.Reflection;
using Saddlewild.Net; using Saddlewild.Sim.Actors; using Saddlewild.Sim.Combat; using Saddlewild.Sim.Content; using Saddlewild.Sim.Core; using Saddlewild.Sim.Net;
using Xunit;

public class WireTests
{
    static object Sample(Type t, ref int n)
    {
        n++; if (t.IsEnum) return Enum.GetValues(t).GetValue(n % Enum.GetValues(t).Length)!;
        if (t == typeof(uint)) return (uint)n; if (t == typeof(int)) return -n; if (t == typeof(long)) return (long)n << 33; if (t == typeof(byte)) return (byte)n; if (t == typeof(sbyte)) return (sbyte)(-n % 100); if (t == typeof(float)) return n * 1.25f; if (t == typeof(bool)) return true;
        if (t == typeof(string)) return "text é " + n; if (t == typeof(EntityId)) return new EntityId((uint)n); if (t == typeof(ContentId)) return new ContentId("id." + n); if (t == typeof(Vector3)) return new Vector3(n, -n, 0.1f); if (t == typeof(Guid)) return new Guid(n, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11);
        if (t.IsGenericType) { var a = Array.CreateInstance(t.GetGenericArguments()[0], 2); for (int i = 0; i < 2; i++) a.SetValue(Sample(t.GetGenericArguments()[0], ref n), i); return a; }
        var make = t.GetConstructors().OrderByDescending(c => c.GetParameters().Length).First(); var args = new List<object>(); foreach (var p in make.GetParameters()) args.Add(Sample(p.ParameterType, ref n)); return make.Invoke([.. args]);
    }

    [Fact] public void EveryEventSurvivesTheTrip()
    {
        int n = 0; Assert.NotEmpty(EventCodec.All);
        foreach (var t in EventCodec.All)
        {
            var e = Sample(t, ref n); var w = new WireWriter(); EventCodec.Write(w, e); var again = new WireWriter(); var r = new WireReader(w.Written); object back = e is ISimEvent ? EventCodec.Read(ref r) : EventCodec.ReadCommand(ref r);
            Assert.Equal(0, r.Left); Assert.Equal(t, back.GetType()); EventCodec.Write(again, back); Assert.Equal(w.Written.ToArray(), again.Written.ToArray());
        }
    }

    /// <summary>If this fails you have added something to Hero, Mount or Actor. Send it in ActorCodec, or say in OwnerFields why not.
    /// Left out, a joined player's own hero would jerk whenever it matters.</summary>
    [Fact] public void EverythingThatMovesAHeroReachesItsOwner()
    {
        var c = ContentDb.Load(); var codec = new ActorCodec(c); int n = 0; var kind = c.All<Saddlewild.Sim.Mounts.MountDef>()[0]; var ride = c.All<RideTuning>()[0];
        Hero a = new(), b = new(); Mount m = new() { Kind = kind, Tuning = ride }, k = new() { Kind = kind, Tuning = ride };
        FieldInfo[] Fields(Type t) => [.. t.GetFields(BindingFlags.Public | BindingFlags.Instance).Where(f => !OwnerFields.NotSent.ContainsKey(f.Name))];
        foreach (Actor o in new Actor[] { a, m })
            foreach (var f in Fields(o.GetType()))
            {
                if (f.FieldType == typeof(ActionRun)) o.Action = new() { Def = c.All<ActionDef>()[2], Time = 0.3f, Struck = 2, StartTick = 77, Released = true };
                else if (f.FieldType == typeof(float[])) { var v = (float[])f.GetValue(o)!; for (int i = 0; i < v.Length; i++) v[i] = ++n; }
                else if (f.Name == "Skills") { a.Skills = new(c, default, new Dictionary<string, int> { ["skill.quake"] = 4, ["riding.saddle_strike"] = 2 }); b.Skills = new(c, default); }
                else if (f.Name == "Meal") a.Meal = c.Get<Saddlewild.Sim.Items.ItemDef>(new("meal.riders_supper"));
                else if (f.FieldType == typeof(Saddlewild.Sim.Mounts.MountGear)) f.SetValue(o, new Saddlewild.Sim.Mounts.MountGear(.071f, .1f, .33f, .4f, 1.2f, .5f, .009f).Rounded());
                else if (f.FieldType == typeof(int)) f.SetValue(o, f.Name == "Combo" ? 2 : ++n);
                else f.SetValue(o, Sample(f.FieldType, ref n));
            }
        a.Riding = m; m.Rider = a; var w = new WireWriter(); codec.WriteOwner(w, a, m); var r = new WireReader(w.Written); codec.ReadOwner(ref r, b, k, out _); Assert.Equal(0, r.Left); Assert.Same(k, b.Riding); Assert.Same(b, k.Rider);
        foreach (var (x, y) in new (Actor, Actor)[] { (a, b), (m, k) }) foreach (var f in Fields(x.GetType())) Assert.True(Same(f.GetValue(x), f.GetValue(y)), $"{x.GetType().Name}.{f.Name} is not sent to its owner");
        Assert.True(w.Length < 420, $"{w.Length} bytes");
        static bool Same(object? x, object? y) => x is Saddlewild.Sim.Progression.SkillBook s && y is Saddlewild.Sim.Progression.SkillBook t ? s.Spent == 6 && s.Ranks.Count == t.Ranks.Count && !s.Ranks.Except(t.Ranks).Any() : x is float[] p && y is float[] q ? p.SequenceEqual(q) : Equals(x, y);
    }

    [Fact] public void PlacesAndTurnsKeepTheirAccuracy()
    {
        var r = new SimRandom(4);
        for (int i = 0; i < 2000; i++)
        {
            var p = new Vector3(r.NextFloat() * 3000 - 1500, r.NextFloat() * 300 - 50, r.NextFloat() * 3000 - 1500); float yaw = r.NextFloat() * 20 - 10; var w = new WireWriter(); w.Place(p); w.Yaw(yaw); w.Signed(i - 1000); w.Var((ulong)i << 40);
            var d = new WireReader(w.Written); Assert.True(Vector3.Distance(p, d.Place()) < 0.005f); Assert.True(MathF.Abs(Angles.Wrap(d.Yaw() - yaw)) < 0.0002f); Assert.Equal(i - 1000, d.Signed()); Assert.Equal((ulong)i << 40, d.Var());
        }
    }
    [Theory, InlineData(1.2f, 0.7f), InlineData(-3, 0), InlineData(0.4f, -1), InlineData(2, 99)] public void WhereAnAttackWouldGoIsReadAsRounded(float yaw, float gap)
    {
        var to = SentInput.RoundFacing(new(yaw, gap)); var w = new WireWriter(); new SentInput(new InputFrame(9, Buttons.Attack, default, 0, 0) { Facing = to }, 3).Write(w); var r = new WireReader(w.Written);
        Assert.Equal(to, SentInput.Read(ref r, 9).Frame.Facing); Assert.Equal(0, r.Left); Assert.Equal(gap < 0, to.Gap < 0); Assert.True(to.Gap < 11);
    }
    [Fact] public void RoundedInputIsWhatTheHostReads()
    {
        var r = new SimRandom(9);
        for (int i = 0; i < 2000; i++)
        {
            var f = SentInput.Round(new(5, (Buttons)(r.NextULong() & 0x7FFF), new(r.NextFloat() * 2 - 1, r.NextFloat() * 2 - 1), r.NextFloat() * 9 - 4, r.NextFloat() - 0.5f)); var w = new WireWriter(); new SentInput(f, 7).Write(w); var d = new WireReader(w.Written);
            Assert.Equal(new SentInput(f, 7), SentInput.Read(ref d, 5));
        }
    }

    [Theory] [InlineData("10.0.0.5", "10.0.0.5", 28001)] [InlineData("10.0.0.5:900", "10.0.0.5", 900)] [InlineData("play.example.org", "play.example.org", 28001)] [InlineData(" localhost:77 ", "localhost", 77)] [InlineData("::1", "::1", 28001)] [InlineData("[::1]:77", "::1", 77)] [InlineData("[::1]", "::1", 28001)]
    public void AddressesAreRead(string text, string host, int port) => Assert.Equal((host, port), UdpTransport.Split(text));
    [Theory] [InlineData("host:0")] [InlineData("host:abc")] [InlineData(":80")] [InlineData("host:70000")]
    public void BadAddressesAreRefused(string text) => Assert.Throws<IOException>(() => UdpTransport.Split(text));
}
