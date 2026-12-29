using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
namespace Saddlewild.Sim.Net;

/// <summary>What a friend needs to find a world and be let in, packed into a line of text. Nothing is looked up anywhere: the addresses are in the code itself.</summary>
/// <param name="Places">Where the host may be reached: over the internet, on the home network, or both. IPv4 only.</param>
/// <param name="Key">Opens the world. Made anew each time a world is opened.</param>
public sealed record Invite(IReadOnlyList<IPEndPoint> Places, uint Key)
{
    /// <summary>No I, L, O or U, so that nothing is misread.</summary>
    const string Letters = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
    public const int MostPlaces = 2; const byte Form = 0x50;

    public static uint NewKey() => BinaryPrimitives.ReadUInt32LittleEndian(RandomNumberGenerator.GetBytes(4)) is var k and not 0 ? k : 1;

    public override string ToString()
    {
        if (Places.Count is < 1 or > MostPlaces || Places.Any(p => p.AddressFamily != AddressFamily.InterNetwork)) throw new ArgumentException("An invite holds one or two IPv4 addresses.");
        var b = new List<byte> { (byte)(Form | Places.Count) }; foreach (var p in Places) { b.AddRange(p.Address.GetAddressBytes()); b.Add((byte)(p.Port >> 8)); b.Add((byte)p.Port); }
        for (int i = 24; i >= 0; i -= 8) b.Add((byte)(Key >> i)); b.Add(Sum(b)); return Group(Pack(b));
    }

    /// <summary>Forgives case, spaces, dashes and look-alike letters. False for anything that is not a whole, unspoiled invite.</summary>
    public static bool TryRead(string text, out Invite? invite)
    {
        invite = null; if (text.Length > 200 || Unpack(text) is not { } b || b.Length < 12 || (b[0] & 0xF0) != Form || (b[0] & 15) is < 1 or > MostPlaces) return false;
        int n = b[0] & 15; if (b.Length != 6 + n * 6 || b[^1] != Sum(b.AsSpan(0, b.Length - 1).ToArray())) return false;
        var places = new List<IPEndPoint>(); for (int i = 0; i < n; i++) { int at = 1 + i * 6, port = b[at + 4] << 8 | b[at + 5]; if (port == 0) return false; places.Add(new(new IPAddress(b.AsSpan(at, 4)), port)); }
        invite = new(places, BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(1 + n * 6))); return invite.Key != 0;
    }

    /// <summary>The key alone, for a friend who types an address: "192.168.1.20 K7QM-2F".</summary>
    public static string KeyText(uint key) { var b = new byte[4]; BinaryPrimitives.WriteUInt32BigEndian(b, key); return Group(Pack(b)); }
    /// <summary>0 if it cannot be read.</summary>
    public static uint ReadKey(string text) => text.Length <= 40 && Unpack(text) is { Length: 4 } b ? BinaryPrimitives.ReadUInt32BigEndian(b) : 0;

    static byte Sum(IReadOnlyList<byte> b) => SHA256.HashData([.. b])[0];
    static string Group(string s) => string.Join('-', s.Chunk(4).Select(c => new string(c)));
    static string Pack(IReadOnlyList<byte> b)
    {
        var s = new StringBuilder(); int held = 0, bits = 0;
        foreach (byte x in b) { held = held << 8 | x; bits += 8; while (bits >= 5) { bits -= 5; s.Append(Letters[held >> bits & 31]); } held &= (1 << bits) - 1; }
        if (bits > 0) s.Append(Letters[held << 5 - bits & 31]); return s.ToString();
    }
    static byte[]? Unpack(string s)
    {
        var b = new List<byte>(); int held = 0, bits = 0;
        foreach (char raw in s)
        {
            if (raw == '-' || char.IsWhiteSpace(raw)) continue;
            char c = char.ToUpperInvariant(raw) switch { 'O' => '0', 'I' or 'L' => '1', var o => o }; int v = Letters.IndexOf(c); if (v < 0) return null;
            held = held << 5 | v; bits += 5; if (bits >= 8) { bits -= 8; b.Add((byte)(held >> bits)); held &= (1 << bits) - 1; }
        }
        return bits < 5 && held == 0 ? [.. b] : null;
    }
}
