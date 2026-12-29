using System.Numerics;
using System.Reflection;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Net;

/// <summary>Sends any <see cref="ISimEvent"/> or <see cref="IHeroCommand"/> record by its constructor, so new events work over the network without extra code.
/// Fields may be numbers, text, ids, vectors, enums, lists, or records made of those; a test tries every event type.</summary>
public static class EventCodec
{
    sealed record Shape(Type Type, ConstructorInfo Make, Part[] Parts);
    sealed record Part(Type Type, PropertyInfo Get);
    static readonly Dictionary<Type, Shape> Shapes = [];
    static readonly Type[] Types = typeof(ISimEvent).Assembly.GetTypes().Where(t => t is { IsAbstract: false, IsInterface: false } && (typeof(ISimEvent).IsAssignableFrom(t) || typeof(IHeroCommand).IsAssignableFrom(t))).OrderBy(t => t.FullName, StringComparer.Ordinal).ToArray();
    static readonly Dictionary<Type, int> Index = Types.Select((t, i) => (t, i)).ToDictionary(p => p.t, p => p.i);
    /// <summary>Every event and command.</summary>
    public static IReadOnlyList<Type> All => Types;

    /// <summary>Describes every event and command, so two builds that differ refuse each other rather than misread messages.</summary>
    public static string Signature => string.Join(';', Types.Select(t => t.FullName + "(" + string.Join(',', Of(t).Parts.Select(p => p.Type + " " + p.Get.Name)) + ")"));

    static Shape Of(Type t)
    {
        lock (Shapes)
        {
            if (Shapes.TryGetValue(t, out var s)) return s;
            var make = t.GetConstructors().OrderByDescending(c => c.GetParameters().Length).First();
            var parts = make.GetParameters().Select(p => new Part(p.ParameterType, t.GetProperty(p.Name!) ?? throw new NotSupportedException($"{t.Name}.{p.Name} has no matching property"))).ToArray();
            return Shapes[t] = new(t, make, parts);
        }
    }

    /// <summary>The actor an event is about: its first id.</summary>
    public static EntityId Subject(ISimEvent e)
    {
        if (e is Combat.DamageDealt d) return d.Hit.Target;
        foreach (var p in Of(e.GetType()).Parts) if (p.Type == typeof(EntityId)) return (EntityId)p.Get.GetValue(e)!;
        return EntityId.None;
    }

    public static void Write(WireWriter w, object e) { w.Var((ulong)Index[e.GetType()]); Fields(w, Of(e.GetType()), e); }
    static T Read<T>(ref WireReader r) where T : class
    {
        var t = Types[r.Count(Types.Length - 1)]; if (!typeof(T).IsAssignableFrom(t)) throw new WireException($"{t.Name} is out of place");
        try { return (T)Fields(ref r, Of(t)); } catch (TargetInvocationException e) { throw new WireException($"{t.Name}: {e.InnerException?.Message}"); }
    }
    public static ISimEvent Read(ref WireReader r) => Read<ISimEvent>(ref r);
    public static IHeroCommand ReadCommand(ref WireReader r) => Read<IHeroCommand>(ref r);

    static void Fields(WireWriter w, Shape s, object o) { foreach (var p in s.Parts) Value(w, p.Type, p.Get.GetValue(o)!); }
    static object Fields(ref WireReader r, Shape s) { var a = new object[s.Parts.Length]; for (int i = 0; i < a.Length; i++) a[i] = Value(ref r, s.Parts[i].Type); return s.Make.Invoke(a); }

    static Type? ListOf(Type t) => t.IsGenericType && t.GetGenericTypeDefinition() == typeof(IReadOnlyList<>) ? t.GetGenericArguments()[0] : null;

    static void Value(WireWriter w, Type t, object v)
    {
        if (t.IsEnum) { w.Signed(Convert.ToInt64(v)); return; }
        if (ListOf(t) is { } item) { var list = (System.Collections.IList)v; w.Var((ulong)list.Count); foreach (var o in list) Value(w, item, o!); return; }
        switch (v)
        {
            case uint x: w.Var(x); break; case int x: w.Signed(x); break; case long x: w.Signed(x); break; case byte x: w.U8(x); break; case sbyte x: w.I8(x); break;
            case float x: w.F32(x); break; case bool x: w.Bool(x); break; case string x: w.Text(x); break;
            case EntityId x: w.Id(x); break; case ContentId x: w.Text(x.Value); break; case Vector3 x: w.Exact(x); break;
            case Guid x: { Span<byte> b = stackalloc byte[16]; x.TryWriteBytes(b); w.Raw(b); break; }
            default: if (t.Namespace?.StartsWith("Saddlewild", StringComparison.Ordinal) != true) throw new NotSupportedException($"Events cannot carry {t}"); Fields(w, Of(t), v); break;
        }
    }
    static object Value(ref WireReader r, Type t)
    {
        if (t.IsEnum) return Enum.ToObject(t, r.Signed());
        if (ListOf(t) is { } item) { int n = r.Count(256); var a = Array.CreateInstance(item, n); for (int i = 0; i < n; i++) a.SetValue(Value(ref r, item), i); return a; }
        if (t == typeof(uint)) { ulong v = r.Var(); return v <= uint.MaxValue ? (uint)v : throw new WireException("number too large"); }
        if (t == typeof(int)) return checked((int)Math.Clamp(r.Signed(), int.MinValue, int.MaxValue));
        if (t == typeof(long)) return r.Signed();
        if (t == typeof(byte)) return r.U8();
        if (t == typeof(sbyte)) return r.I8();
        if (t == typeof(float)) return r.F32();
        if (t == typeof(bool)) return r.Bool();
        if (t == typeof(string)) return r.Text();
        if (t == typeof(EntityId)) return r.Id();
        if (t == typeof(ContentId)) return new ContentId(r.Text());
        if (t == typeof(Vector3)) return r.Exact();
        if (t == typeof(Guid)) { Span<byte> b = stackalloc byte[16]; for (int i = 0; i < 16; i++) b[i] = r.U8(); return new Guid(b); }
        return Fields(ref r, Of(t));
    }
}
