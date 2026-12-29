using System;
using Godot;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.World;

namespace Saddlewild.Game.World;

/// <summary>Late-summer light, the sky, blocky clouds and the water surface.</summary>
public sealed partial class SkyView : Node3D
{
    const float CloudCube = 7.5f, CloudSpan = 1700;
    MultiMeshInstance3D[] _clouds = []; MeshInstance3D _water = null!; float _drift; float _waterLevel;

    DirectionalLight3D _light = null!; Godot.Environment _air = null!; ShaderMaterial _sky = null!, _cloud = null!; double _shownDays = -1; Weather _shown; float _flash; bool _wasMoon;
    /// <summary>Extra light at night, 0 to 1, for those who find it too dark.</summary>
    public float NightLight { get; set; }
    /// <summary>How thick mist, dust and rain haze may get, 0 to 1.</summary>
    public float Haze { get; set; } = 1;
    /// <summary>0 by day, 1 in the middle of the night.</summary>
    public float Night { get; private set; }

    public ShaderMaterial Water => (ShaderMaterial)_water.MaterialOverride;

    public void Start(uint seed, float waterLevel)
    {
        _waterLevel = waterLevel; _sky = new ShaderMaterial { Shader = GD.Load<Shader>("res://world/sky.gdshader") };
        AddChild(_light = new DirectionalLight3D
        {
            ShadowEnabled = true, ShadowBlur = 1.2f, ShadowBias = .04f, ShadowNormalBias = 1.2f,
            DirectionalShadowMaxDistance = 130, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits, DirectionalShadowSplit1 = .08f, DirectionalShadowSplit2 = .2f, DirectionalShadowSplit3 = .45f, DirectionalShadowBlendSplits = true, LightAngularDistance = .6f,
        });
        AddChild(new WorldEnvironment
        {
            Environment = _air = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = _sky, RadianceSize = Sky.RadianceSizeEnum.Size64 },
                AmbientLightSource = Godot.Environment.AmbientSource.Color, ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled,
                TonemapMode = Godot.Environment.ToneMapper.Linear,
                SsaoEnabled = true, SsaoRadius = .9f, SsaoIntensity = 1.6f, SsaoLightAffect = .12f,
                GlowEnabled = true, GlowIntensity = .35f, GlowBloom = 0, GlowHdrThreshold = 1.15f,
                FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Depth, FogLightEnergy = 1, FogDepthCurve = .85f, FogSkyAffect = 0, FogSunScatter = .08f,
            },
        });
        _cloud = new ShaderMaterial { Shader = GD.Load<Shader>("res://world/cloud.gdshader") };
        _water = new MeshInstance3D { Mesh = new PlaneMesh { Size = new(5000, 5000) }, MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://world/water.gdshader") }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(_water);
        MakeClouds(seed); Set(Forced?.Days ?? .35, Forced is { } f ? Weather.Of(f.Kind) : Weather.Of(WeatherKind.Clear));
    }

    /// <summary>"--sky 0.9 storm" holds one time of day and one weather, for pictures and checks.</summary>
    public static readonly (double Days, WeatherKind Kind)? Forced = ReadForced();
    static (double, WeatherKind)? ReadForced()
    {
        var a = OS.GetCmdlineUserArgs(); int i = Array.IndexOf(a, "--sky"); return i < 0 || a.Length < i + 3 ? null : (double.Parse(a[i + 1], System.Globalization.CultureInfo.InvariantCulture), Enum.Parse<WeatherKind>(a[i + 2], true));
    }

    static float Rise(float from, float to, float x) { x = Mathf.Clamp((x - from) / (to - from), 0, 1); return x * x * (3 - 2 * x); }
    static readonly Color Orange = new("ffa45e");

    /// <summary>Colours and light for a time, in days, and the weather. Cheap to call often: nothing changes until it could be seen.</summary>
    public void Set(double days, in Weather w)
    {
        if (Math.Abs(days - _shownDays) < .2 / WorldSky.DaySeconds && Same(w, _shown)) return; _shownDays = days; _shown = w;
        float d = WorldSky.PartOfDay(days), noon = MathF.Abs(d - .5f), day = 1 - Rise(.315f, .385f, noon), low = MathF.Exp(-MathF.Pow((noon - .34f) / .035f, 2)), over = Rise(.35f, 1, w.Cloud), thunder = w.Thunder, haze = MathF.Max(MathF.Max(w.Mist, w.Dust * .8f), w.Rain * .35f) * Haze; Night = 1 - day; bool moon = noon > .365f;
        Color By(string night, string light, string edge, string dull) => new Color(night).Lerp(new Color(light), day).Lerp(new Color(edge), low * (1 - over * .8f)).Lerp((new Color(dull) * (.24f + .76f * day) * (1 - .3f * thunder)) with { A = 1 }, over * .9f);
        Color top = By("121536", "2b9bd8", "5a74b8", "8798a3"), middle = By("262a63", "a8ccdb", "e8a58a", "a9b6ba"), rim = By("474f92", "ffe9c0", "ffb866", "c6cbc4"), fog = By("2b3166", "dbe3d2", "e9b98c", "b4bfbd");
        var dust = (new Color("d99b62") * (.3f + .7f * day)) with { A = 1 }; middle = middle.Lerp(dust, w.Dust * .7f * Haze); rim = rim.Lerp(dust, w.Dust * .85f * Haze); fog = fog.Lerp(dust, w.Dust * .9f * Haze);
        _sky.SetShaderParameter("top", top.Lerp(fog, haze * .45f)); _sky.SetShaderParameter("middle", middle.Lerp(fog, haze * .7f)); _sky.SetShaderParameter("horizon", rim.Lerp(fog, haze)); _sky.SetShaderParameter("stars", Night * (1 - over) * (1 - haze)); _sky.SetShaderParameter("disc", (1 - over) * (1 - haze)); if (moon != _wasMoon) _sky.SetShaderParameter("moon", _wasMoon = moon);
        // One lamp serves as sun and moon. It changes sides while it is dark, so nobody sees it move.
        float t = moon ? Mathf.PosMod(d - .865f, 1) / .27f : (d - .135f) / .73f, arc = MathF.Sin(t * MathF.PI), strength = moon ? .5f * Rise(0, .1f, MathF.Min(t, 1 - t)) : 1.42f * Rise(0, .09f, MathF.Min(t, 1 - t));
        _light.RotationDegrees = new(-(11 + (moon ? 40 : 33) * arc), -52 + (t - .295f) * 130, 0); _light.LightEnergy = strength * (1 - .72f * over) * (1 - .5f * haze); _light.Visible = _light.LightEnergy > .01f; _light.LightColor = moon ? new("a9b8ff") : new Color(1f, .93f, .78f).Lerp(Orange, low * .75f);
        _air.AmbientLightColor = By("7f8ce0", "a9c4e6", "c4b2cf", "c0cad2"); _ambient = Mathf.Lerp(.42f + NightLight * .75f, .52f, day) + over * ((.3f - .1f * thunder) * day + .14f * Night) + .13f * (1 - Rise(0, .4f, strength)); _air.AmbientLightEnergy = _ambient + _flash;
        _air.FogLightColor = fog; _air.FogDepthBegin = Mathf.Lerp(90, 4, haze); _air.FogDepthEnd = 2300 * MathF.Pow(.075f, haze); _air.FogSkyAffect = haze * .85f; _air.FogSunScatter = moon ? 0 : .08f * (1 - over);
        var tint = new Color(.33f, .36f, .6f).Lerp(Colors.White, day).Lerp(new Color(1.02f, .86f, .78f), low * .8f) * (1 - (.32f + .2f * thunder) * over); _cloud.SetShaderParameter("tint", new Vector3(tint.R, tint.G, tint.B)); _cloud.SetShaderParameter("haze", By("2c3270", "ededde", "f3c49a", "b6bfbd").Lerp(middle.Lerp(fog, haze * .7f), haze)); _cloud.SetShaderParameter("veil", haze * .82f);
        Water.SetShaderParameter("daylight", .22f + .78f * day * (1 - .4f * over)); if (Under) Sink(day * (1 - .4f * over));
    }
    /// <summary>Whether the lens is below the surface. The haze closes in and turns teal, and the light goes cool, darker by night and in bad weather.</summary>
    public bool Under { get; private set; }
    public void SetUnder(bool on) { if (on == Under) return; Under = on; Again(); }
    void Sink(float day)
    {
        _air.FogLightColor = (new Color("2a8f9e") * (.22f + .78f * day)) with { A = 1 }; _air.FogDepthBegin = 1; _air.FogDepthEnd = 62; _air.FogSkyAffect = 1; _air.FogSunScatter = 0;
        _air.AmbientLightColor = new("7fd6dc"); _ambient += .1f; _air.AmbientLightEnergy = _ambient + _flash; _light.LightColor *= new Color(.62f, 1, 1); _light.LightEnergy *= .7f;
    }
    float _ambient;
    static bool Same(in Weather a, in Weather b) => MathF.Abs(a.Cloud - b.Cloud) + MathF.Abs(a.Mist - b.Mist) + MathF.Abs(a.Rain - b.Rain) + MathF.Abs(a.Dust - b.Dust) < .004f;
    /// <summary>Sets everything again, after an option has changed.</summary>
    public void Again() { double d = _shownDays; _shownDays = -1; Set(d, _shown); }
    /// <summary>Distant lightning: one soft pulse, never a flicker.</summary>
    public void Lightning(float strength) => _flash = MathF.Max(_flash, strength);

    void MakeClouds(uint seed)
    {
        const int P = SimConst.ChunkCubes + 2, Shapes = 5, Each = 13;
        var r = new SimRandom(seed + 77); var cubes = new byte[P * P * P]; var mesher = new ChunkMesher(); _clouds = new MultiMeshInstance3D[Shapes];
        for (int s = 0; s < Shapes; s++)
        {
            Array.Clear(cubes); int puffs = 4 + r.Range(0, 4);
            for (int k = 0; k < puffs; k++)
            {
                float cx = 8 + r.NextFloat() * 18, cz = 12 + r.NextFloat() * 10, rx = 4.5f + r.NextFloat() * 3.5f, ry = 3.4f + r.NextFloat() * 3.4f, rz = 3.5f + r.NextFloat() * 3, cy = 8 + r.NextFloat() * 1.5f;
                for (int y = 1; y <= 32; y++) for (int z = 1; z <= 32; z++) for (int x = 1; x <= 32; x++)
                {
                    float a = (x - cx) / rx, b = (y - cy) / (y < cy ? ry * .45f : ry), c = (z - cz) / rz;
                    if (a * a + b * b + c * c < 1) cubes[x + z * P + y * P * P] = 1;
                }
            }
            mesher.Build(cubes); var mesh = TerrainView.ToMesh(mesher); mesh.SurfaceSetMaterial(0, _cloud);
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = Each };
            for (int i = 0; i < Each; i++)
            {
                float size = CloudCube / SimConst.CubeSize * (.7f + r.NextFloat() * .6f);
                mm.SetInstanceTransform(i, new Transform3D(Basis.FromEuler(new(0, r.Range(0, 4) * Mathf.Pi / 2, 0)).Scaled(Vector3.One * size), new((r.NextFloat() - .5f) * CloudSpan * 2, 118 + r.NextFloat() * 90, (r.NextFloat() - .5f) * CloudSpan * 2)));
            }
            AddChild(_clouds[s] = new MultiMeshInstance3D { Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new(new(-9000, 0, -9000), new(18000, 700, 18000)) });
        }
    }

    public void Follow(Vector3 at, float delta)
    {
        if (_flash > 0) { _flash = MathF.Max(0, _flash - delta * 1.6f); _air.AmbientLightEnergy = _ambient + _flash; _air.BackgroundEnergyMultiplier = 1 + _flash * .8f; }
        _drift += delta * (.9f + _shown.Wind * 3); _water.Position = new(Mathf.Round(at.X / 8) * 8, _waterLevel, Mathf.Round(at.Z / 8) * 8);
        // Clouds hang in the world and drift east. One each frame is checked and, if it is far behind, moved round to the other side.
        foreach (var c in _clouds) c.Position = new(_drift, 0, 0);
        if (_clouds.Length == 0) return;
        var set = _clouds[_turn % _clouds.Length].Multimesh; int i = _turn / _clouds.Length % set.InstanceCount; _turn++;
        var t = set.GetInstanceTransform(i); float x = t.Origin.X + _drift - at.X, z = t.Origin.Z - at.Z;
        float nx = Mathf.PosMod(x + CloudSpan, CloudSpan * 2) - CloudSpan, nz = Mathf.PosMod(z + CloudSpan, CloudSpan * 2) - CloudSpan;
        if (nx != x || nz != z) { t.Origin += new Vector3(nx - x, 0, nz - z); if (Mathf.Abs(nx - x) > 1 || Mathf.Abs(nz - z) > 1) set.SetInstanceTransform(i, t); }
    }
    int _turn;
}
