namespace Saddlewild.Sim.World;

/// <summary>Whole-number hashing and smooth noise. Only + - * / and integers, so every machine gets the same answer.</summary>
static class Noise
{
    public static uint Hash(int x, int z, uint salt)
    {
        unchecked
        {
            uint h = (uint)x * 374761393u + (uint)z * 668265263u + salt * 2246822519u;
            h = (h ^ (h >> 13)) * 1274126177u; h = (h ^ (h >> 16)) * 2654435761u;
            return h ^ (h >> 15);
        }
    }
    public static float Unit(int x, int z, uint salt) => (Hash(x, z, salt) >> 8) * (1f / (1 << 24));
    public static int Floor(float v) { int i = (int)v; return v < i ? i - 1 : i; }
    public static int FloorDiv(int a, int b) => a >= 0 ? a / b : -((-a + b - 1) / b);
    public static float Smooth(float t) { t = t < 0 ? 0 : t > 1 ? 1 : t; return t * t * (3 - 2 * t); }
    public static float Mix(float a, float b, float t) => a + (b - a) * t;

    /// <summary>Smooth noise from 0 to 1 with features about <paramref name="size"/> cubes across.</summary>
    public static float At(float x, float z, float size, uint salt)
    {
        x /= size; z /= size;
        int xi = Floor(x), zi = Floor(z);
        float fx = Smooth(x - xi), fz = Smooth(z - zi);
        float ab = Mix(Unit(xi, zi, salt), Unit(xi + 1, zi, salt), fx), cd = Mix(Unit(xi, zi + 1, salt), Unit(xi + 1, zi + 1, salt), fx);
        return Mix(ab, cd, fz);
    }
}
