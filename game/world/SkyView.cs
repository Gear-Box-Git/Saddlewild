using System;
using Godot;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.World;

namespace Saddlewild.Game.World;

/// <summary>Late-summer light, the sky, blocky clouds and the water surface.</summary>
public sealed partial class SkyView : Node3D
{
    const float CloudCube = 4.6f, CloudSpan = 560;
    MultiMeshInstance3D[] _clouds = []; MeshInstance3D _water = null!; float _drift; float _waterLevel;

    public void Start(uint seed, float waterLevel)
    {
        _waterLevel = waterLevel;
        AddChild(new DirectionalLight3D
        {
            RotationDegrees = new(-36, -52, 0), LightColor = new(1f, .93f, .78f), LightEnergy = 1.42f, ShadowEnabled = true, ShadowBlur = 1.2f, ShadowBias = .04f, ShadowNormalBias = 1.2f,
            DirectionalShadowMaxDistance = 130, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits, DirectionalShadowSplit1 = .08f, DirectionalShadowSplit2 = .2f, DirectionalShadowSplit3 = .45f, DirectionalShadowBlendSplits = true, LightAngularDistance = .6f,
        });
        AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = new ShaderMaterial { Shader = GD.Load<Shader>("res://world/sky.gdshader") }, RadianceSize = Sky.RadianceSizeEnum.Size64 },
                AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new("a9c4e6"), AmbientLightEnergy = .52f, ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled,
                TonemapMode = Godot.Environment.ToneMapper.Linear,
                SsaoEnabled = true, SsaoRadius = .9f, SsaoIntensity = 1.6f, SsaoLightAffect = .12f,
                GlowEnabled = true, GlowIntensity = .35f, GlowBloom = 0, GlowHdrThreshold = 1.15f,
                FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Depth, FogLightColor = new("d9dfca"), FogLightEnergy = 1, FogDepthBegin = 70, FogDepthEnd = 224, FogDepthCurve = 1.6f, FogSkyAffect = 0, FogSunScatter = .08f,
            },
        });
        _water = new MeshInstance3D { Mesh = new PlaneMesh { Size = new(520, 520) }, MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://world/water.gdshader") }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(_water);
        MakeClouds(seed);
    }

    void MakeClouds(uint seed)
    {
        const int P = SimConst.ChunkCubes + 2, Shapes = 5, Each = 8;
        var r = new SimRandom(seed + 77); var cubes = new byte[P * P * P]; var mesher = new ChunkMesher(); _clouds = new MultiMeshInstance3D[Shapes];
        var white = new StandardMaterial3D { AlbedoColor = new(.97f, .98f, .97f), Roughness = 1, SpecularMode = BaseMaterial3D.SpecularModeEnum.Disabled, EmissionEnabled = true, Emission = new(.72f, .78f, .80f), EmissionEnergyMultiplier = .62f, DisableFog = true };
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
                mm.SetInstanceTransform(i, new Transform3D(Basis.FromEuler(new(0, r.Range(0, 4) * Mathf.Pi / 2, 0)).Scaled(Vector3.One * size), new((r.NextFloat() - .5f) * CloudSpan * 2, 78 + r.NextFloat() * 55, (r.NextFloat() - .5f) * CloudSpan * 2)));
            }
            AddChild(_clouds[s] = new MultiMeshInstance3D { Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new(new(-900, 0, -900), new(1800, 300, 1800)) });
        }
    }

    public void Follow(Vector3 at, float delta)
    {
        _drift += delta * 1.1f; _water.Position = new(Mathf.Round(at.X / 8) * 8, _waterLevel, Mathf.Round(at.Z / 8) * 8);
        foreach (var c in _clouds) c.Position = new(at.X * .8f + Mathf.PosMod(_drift, 400) - 200, 0, at.Z * .8f);
    }
}
