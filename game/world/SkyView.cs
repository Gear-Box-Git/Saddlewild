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

    /// <summary>The light and haze over everything. SeaView changes it while the camera is under water.</summary>
    public Godot.Environment Air { get; private set; } = null!;
    public ShaderMaterial Water => (ShaderMaterial)_water.MaterialOverride;

    public void Start(uint seed, float waterLevel)
    {
        _waterLevel = waterLevel;
        AddChild(_sun = new DirectionalLight3D
        {
            RotationDegrees = new(-36, -52, 0), LightColor = new(1f, .93f, .78f), LightEnergy = 1.42f, ShadowEnabled = true, ShadowBlur = 1.2f, ShadowBias = .04f, ShadowNormalBias = 1.2f,
            DirectionalShadowMaxDistance = 130, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits, DirectionalShadowSplit1 = .08f, DirectionalShadowSplit2 = .2f, DirectionalShadowSplit3 = .45f, DirectionalShadowBlendSplits = true, LightAngularDistance = .6f,
        });
        AddChild(new WorldEnvironment
        {
            Environment = Air = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = new ShaderMaterial { Shader = GD.Load<Shader>("res://world/sky.gdshader") }, RadianceSize = Sky.RadianceSizeEnum.Size64 },
                AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new("a9c4e6"), AmbientLightEnergy = .52f, ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled,
                TonemapMode = Godot.Environment.ToneMapper.Linear,
                SsaoEnabled = true, SsaoRadius = .9f, SsaoIntensity = 1.6f, SsaoLightAffect = .12f,
                GlowEnabled = true, GlowIntensity = .35f, GlowBloom = 0, GlowHdrThreshold = 1.15f,
                FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Depth, FogLightColor = new("dbe3d2"), FogLightEnergy = 1, FogDepthBegin = 90, FogDepthEnd = 2300, FogDepthCurve = .85f, FogSkyAffect = 0, FogSunScatter = .08f,
            },
        });
        _water = new MeshInstance3D { Mesh = new PlaneMesh { Size = new(5000, 5000) }, MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://world/water.gdshader") }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(_water);
        MakeClouds(seed);
    }

    /// <summary>Whether the lens is below the surface. The haze closes in and turns teal, and the sun's light goes cool.</summary>
    public bool Under { get; private set; }
    public void SetUnder(bool on)
    {
        if (on == Under) return; Under = on;
        Air.FogLightColor = on ? new("2a8f9e") : new("dbe3d2"); Air.FogDepthBegin = on ? 1 : 90; Air.FogDepthEnd = on ? 62 : 2300; Air.FogDepthCurve = on ? .8f : .85f; Air.FogSkyAffect = on ? 1 : 0; Air.FogSunScatter = on ? 0 : .08f;
        Air.AmbientLightColor = on ? new("7fd6dc") : new("a9c4e6"); Air.AmbientLightEnergy = on ? .62f : .52f; _sun.LightColor = on ? new(.62f, .95f, .92f) : new(1f, .93f, .78f); _sun.LightEnergy = on ? 1 : 1.42f;
    }
    DirectionalLight3D _sun = null!;

    void MakeClouds(uint seed)
    {
        const int P = SimConst.ChunkCubes + 2, Shapes = 5, Each = 13;
        var r = new SimRandom(seed + 77); var cubes = new byte[P * P * P]; var mesher = new ChunkMesher(); _clouds = new MultiMeshInstance3D[Shapes];
        var white = new ShaderMaterial { Shader = GD.Load<Shader>("res://world/cloud.gdshader") };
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
            mesher.Build(cubes); var mesh = TerrainView.ToMesh(mesher); mesh.SurfaceSetMaterial(0, white);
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
        _drift += delta * 1.1f; _water.Position = new(Mathf.Round(at.X / 8) * 8, _waterLevel, Mathf.Round(at.Z / 8) * 8);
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
