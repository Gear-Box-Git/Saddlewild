using System.Buffers.Binary;
using System.Numerics;
using System.Text;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.Net;

/// <summary>A message that does not follow the format. The sender is dropped; it never reaches the rules.</summary>
public sealed class WireException(string what) : Exception(what);

/// <summary>Reused buffer for one message. Little-endian, small numbers take fewer bytes.</summary>
public sealed class WireWriter
{
    byte[] _b = new byte[1024];
    public int Length { get; private set; }
    public ReadOnlySpan<byte> Written => _b.AsSpan(0, Length);
    public void Clear() => Length = 0;
    /// <summary>Cuts back to an earlier length, to leave out something that did not fit.</summary>
    public void Rewind(int length) => Length = length;
    Span<byte> Take(int n)
    {
        if (Length + n > _b.Length) Array.Resize(ref _b, Math.Max(_b.Length * 2, Length + n));
        var s = _b.AsSpan(Length, n); Length += n; return s;
    }
    public void Patch(int at, byte v) => _b[at] = v;
    public void Raw(ReadOnlySpan<byte> v) => v.CopyTo(Take(v.Length));
    public void Uid(Guid v) => v.TryWriteBytes(Take(16));
    public void U8(byte v) => Take(1)[0] = v;
    public void I8(sbyte v) => U8((byte)v);
    public void Bool(bool v) => U8(v ? (byte)1 : (byte)0);
    public void U16(ushort v) => BinaryPrimitives.WriteUInt16LittleEndian(Take(2), v);
    public void I16(short v) => BinaryPrimitives.WriteInt16LittleEndian(Take(2), v);
    public void U32(uint v) => BinaryPrimitives.WriteUInt32LittleEndian(Take(4), v);
    public void U64(ulong v) => BinaryPrimitives.WriteUInt64LittleEndian(Take(8), v);
    public void F64(double v) => BinaryPrimitives.WriteDoubleLittleEndian(Take(8), v);
    public void F32(float v) => BinaryPrimitives.WriteSingleLittleEndian(Take(4), v);
    public void Var(ulong v) { while (v >= 128) { U8((byte)(v | 128)); v >>= 7; } U8((byte)v); }
    public void Signed(long v) => Var((ulong)(v << 1 ^ v >> 63));
    public void Id(EntityId v) => Var(v.Value);
    public void Exact(in Vector3 v) { F32(v.X); F32(v.Y); F32(v.Z); }
    /// <summary>To 4 mm, for places others are drawn at.</summary>
    public void Place(in Vector3 v) { P(v.X); P(v.Y); P(v.Z); }
    void P(float v) { int i = Math.Clamp((int)MathF.Round(v * 256), -8388607, 8388607); var s = Take(3); s[0] = (byte)i; s[1] = (byte)(i >> 8); s[2] = (byte)(i >> 16); }
    public void Speed(in Vector3 v) { V(v.X); V(v.Y); V(v.Z); }
    void V(float v) => I16((short)Math.Clamp(MathF.Round(v * 256), -32767, 32767));
    public void Yaw(float v) => U16(Wire.PackYaw(v));
    public void Text(string v, int most = 200)
    {
        var bytes = Encoding.UTF8.GetBytes(v.Length > most ? v[..most] : v); Var((ulong)bytes.Length); Raw(bytes);
    }
}

public static class Wire
{
    public static ushort PackYaw(float v) => (ushort)(int)MathF.Round(Actors.Angles.Wrap(float.IsFinite(v) ? v : 0) * (65536 / MathF.Tau));
    public static float OpenYaw(ushort v) => (short)v * (MathF.Tau / 65536);
}

/// <summary>Reads one message and refuses to run past its end.</summary>
public ref struct WireReader(ReadOnlySpan<byte> data)
{
    readonly ReadOnlySpan<byte> _d = data; int _at;
    public readonly int Left => _d.Length - _at;
    ReadOnlySpan<byte> Take(int n) { if (n < 0 || n > Left) throw new WireException("message too short"); var s = _d.Slice(_at, n); _at += n; return s; }
    public ReadOnlySpan<byte> Raw(int n) => Take(n);
    public Guid Uid() => new(Take(16));
    public byte U8() => Take(1)[0];
    public sbyte I8() => (sbyte)U8();
    public bool Bool() => U8() != 0;
    public ushort U16() => BinaryPrimitives.ReadUInt16LittleEndian(Take(2));
    public short I16() => BinaryPrimitives.ReadInt16LittleEndian(Take(2));
    public uint U32() => BinaryPrimitives.ReadUInt32LittleEndian(Take(4));
    public ulong U64() => BinaryPrimitives.ReadUInt64LittleEndian(Take(8));
    public double F64() { double v = BinaryPrimitives.ReadDoubleLittleEndian(Take(8)); return double.IsFinite(v) ? v : throw new WireException("not a number"); }
    public float F32() { float v = BinaryPrimitives.ReadSingleLittleEndian(Take(4)); return float.IsFinite(v) ? v : throw new WireException("not a number"); }
    public ulong Var()
    {
        ulong v = 0;
        for (int shift = 0; shift < 64; shift += 7) { byte b = U8(); v |= (ulong)(b & 127) << shift; if (b < 128) return v; }
        throw new WireException("number too long");
    }
    public int Int() { ulong v = Var(); return v <= int.MaxValue ? (int)v : throw new WireException("number too large"); }
    public int Count(int most) { int n = Int(); return n <= most ? n : throw new WireException("list too long"); }
    public long Signed() { ulong v = Var(); return (long)(v >> 1) ^ -(long)(v & 1); }
    public EntityId Id() { ulong v = Var(); return v <= uint.MaxValue ? new((uint)v) : throw new WireException("bad id"); }
    public Vector3 Exact() => new(F32(), F32(), F32());
    public Vector3 Place() => new(P(), P(), P());
    float P() { var s = Take(3); return ((s[0] | s[1] << 8 | s[2] << 16) << 8 >> 8) / 256f; }
    public Vector3 Speed() => new(I16() / 256f, I16() / 256f, I16() / 256f);
    public float Yaw() => Wire.OpenYaw(U16());
    public string Text(int most = 200) { int n = Count(most * 4); var s = Encoding.UTF8.GetString(Take(n)); return s.Length <= most ? s : throw new WireException("text too long"); }
}
