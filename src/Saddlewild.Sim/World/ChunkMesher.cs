using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.World;

/// <summary>Turns a bordered chunk into merged rectangles. Reuse one per thread: after the first few chunks it allocates nothing.
/// Positions are in metres from the chunk corner. Faces wind clockwise seen from outside, as Godot expects.</summary>
public sealed class ChunkMesher
{
    const int N = SimConst.ChunkCubes, P = N + 2;
    static readonly int[] Stride = [1, P * P, P];
    readonly byte[] _mask = new byte[N * N];

    public float[] Positions = new float[4096 * 3];
    public sbyte[] Faces = new sbyte[4096];       // 0..5: -X +X -Y +Y -Z +Z
    public byte[] Kinds = new byte[4096];
    public int[] Indices = new int[8192];
    public int VertexCount { get; private set; }
    public int IndexCount { get; private set; }

    public void Build(ReadOnlySpan<byte> cubes)
    {
        VertexCount = IndexCount = 0;
        for (int d = 0; d < 3; d++)
            for (int side = 0; side < 2; side++)
            {
                int u = (d + 1) % 3, w = (d + 2) % 3, step = side == 1 ? Stride[d] : -Stride[d];
                for (int k = 0; k < N; k++)
                {
                    bool any = false;
                    for (int j = 0; j < N; j++)
                    {
                        int at = (k + 1) * Stride[d] + (j + 1) * Stride[w] + Stride[u];
                        for (int i = 0; i < N; i++, at += Stride[u])
                        {
                            byte b = cubes[at];
                            if (b != 0 && Hides(cubes[at + step], b)) b = 0;
                            _mask[i + j * N] = b; any |= b != 0;
                        }
                    }
                    if (any) Merge(d, u, w, k, side);
                }
            }
    }

    static bool Hides(byte neighbour, byte self) => Cubes.IsSolid(neighbour) || neighbour == self;

    void Merge(int d, int u, int w, int k, int side)
    {
        for (int j = 0; j < N; j++)
            for (int i = 0; i < N;)
            {
                byte b = _mask[i + j * N];
                if (b == 0) { i++; continue; }
                int width = 1; while (i + width < N && _mask[i + width + j * N] == b) width++;
                int tall = 1;
                while (j + tall < N && _mask.AsSpan(i + (j + tall) * N, width).IndexOfAnyExcept(b) < 0) tall++;
                for (int a = 0; a < tall; a++) _mask.AsSpan(i + (j + a) * N, width).Clear();
                Quad(d, u, w, k + side, i, j, width, tall, side, b);
                i += width;
            }
    }

    void Quad(int d, int u, int w, int plane, int i, int j, int width, int tall, int side, byte kind)
    {
        if (VertexCount + 4 > Kinds.Length)
        {
            Array.Resize(ref Positions, Positions.Length * 2); Array.Resize(ref Faces, Faces.Length * 2);
            Array.Resize(ref Kinds, Kinds.Length * 2);
        }
        if (IndexCount + 6 > Indices.Length) Array.Resize(ref Indices, Indices.Length * 2);
        int v = VertexCount;
        for (int c = 0; c < 4; c++)
        {
            int o = VertexCount * 3;
            Positions[o + d] = plane * SimConst.CubeSize;
            Positions[o + u] = (i + (c is 1 or 2 ? width : 0)) * SimConst.CubeSize;
            Positions[o + w] = (j + (c >= 2 ? tall : 0)) * SimConst.CubeSize;
            Faces[VertexCount] = (sbyte)(d * 2 + side); Kinds[VertexCount++] = kind;
        }
        int b = side == 0 ? 1 : 2, e = side == 0 ? 2 : 1;
        Indices[IndexCount++] = v; Indices[IndexCount++] = v + b; Indices[IndexCount++] = v + e;
        Indices[IndexCount++] = v; Indices[IndexCount++] = v + b + 1; Indices[IndexCount++] = v + e + 1;
    }
}
