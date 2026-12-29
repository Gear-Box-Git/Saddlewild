using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
namespace Saddlewild.Sim.World;

public enum WeatherKind : byte { Clear, Cloudy, Rain, Storm, Mist, Snow, Dust }

/// <summary>How often each kind of weather comes to a region, as shares of any size.</summary>
public sealed record ClimateDef(ContentId Id, Region Region, IReadOnlyDictionary<WeatherKind, float> Chances) : IContentDef;

/// <summary>What is in the air, each from 0 to 1.</summary>
public readonly record struct Weather(float Cloud, float Rain, float Snow, float Mist, float Dust, float Wind, float Thunder)
{
    public static Weather Of(WeatherKind k) => k switch
    {
        WeatherKind.Cloudy => new(0.6f, 0, 0, 0, 0, 0.35f, 0), WeatherKind.Rain => new(0.85f, 0.6f, 0, 0.25f, 0, 0.4f, 0), WeatherKind.Storm => new(1, 1, 0, 0.3f, 0, 0.9f, 1),
        WeatherKind.Mist => new(0.5f, 0, 0, 1, 0, 0.05f, 0), WeatherKind.Snow => new(0.75f, 0, 1, 0.35f, 0, 0.4f, 0), WeatherKind.Dust => new(0.3f, 0, 0, 0.3f, 1, 1, 0), _ => new(0.1f, 0, 0, 0, 0, 0.15f, 0),
    };
    public static Weather Between(in Weather a, in Weather b, float t)
    {
        static float Mix(float a, float b, float t) => a + (b - a) * t;
        return new(Mix(a.Cloud, b.Cloud, t), Mix(a.Rain, b.Rain, t), Mix(a.Snow, b.Snow, t), Mix(a.Mist, b.Mist, t), Mix(a.Dust, b.Dust, t), Mix(a.Wind, b.Wind, t), Mix(a.Thunder, b.Thunder, t));
    }
}

/// <summary>The time of day and the weather. Both follow from the seed and the clock alone, so every machine in a shared world agrees and nothing is sent but the start.
/// Time is counted in days: 3.5 is noon of the fourth day.</summary>
public sealed class WorldSky(uint seed, IContentDb content)
{
    public const float DaySeconds = 24 * 60, ChangeSeconds = 40; public const int SpellsADay = 6;
    /// <summary>Night runs from Dusk through midnight to Dawn: 6.7 of the 24 minutes.</summary>
    public const float Dawn = 0.14f, Dusk = 0.86f;
    /// <summary>A new world has fair weather in the home meadow for this many spells, so that the first quarter of an hour is bright.</summary>
    public const int FairSpells = 5;

    /// <summary>The time when the world's first tick ran. Comes from the save, or from the host.</summary>
    public double Start { get; set; } = 0.35;
    public double At(uint tick) => Start + tick / (double)(SimConst.TicksPerSecond * DaySeconds);
    /// <summary>Part of the day, 0 to 1: 0 is midnight and 0.5 noon.</summary>
    public static float PartOfDay(double days) => (float)(days - Math.Floor(days));
    public static bool IsNight(double days) => PartOfDay(days) is < Dawn or > Dusk;

    readonly ClimateDef?[] _climates = [.. Enum.GetValues<Region>().Select(r => content.All<ClimateDef>().FirstOrDefault(c => c.Region == r))];

    public WeatherKind KindAt(double days, Region region) => Spell((long)Math.Floor(days * SpellsADay), region);
    WeatherKind Spell(long spell, Region region)
    {
        if (_climates[(int)region] is not { } climate || region == Region.MarrowFord && spell < FairSpells) return WeatherKind.Clear;
        float all = 0; foreach (var (_, share) in climate.Chances) all += share;
        float roll = new SimRandom(seed * 0x9E3779B97F4A7C15UL ^ (ulong)spell * 0xBF58476D1CE4E5B9UL ^ ((ulong)region + 1) << 40).NextFloat() * all;
        for (var k = WeatherKind.Clear; k <= WeatherKind.Dust; k++) if (climate.Chances.TryGetValue(k, out float share) && (roll -= share) < 0) return k;
        return WeatherKind.Clear;
    }

    /// <summary>One spell gives way to the next over its first 40 seconds.</summary>
    public Weather WeatherAt(double days, Region region)
    {
        double at = days * SpellsADay; long spell = (long)Math.Floor(at); float t = (float)((at - spell) * DaySeconds / SpellsADay / ChangeSeconds); var now = Weather.Of(Spell(spell, region));
        return t >= 1 ? now : Weather.Between(Weather.Of(Spell(spell - 1, region)), now, t * t * (3 - 2 * t));
    }
}
