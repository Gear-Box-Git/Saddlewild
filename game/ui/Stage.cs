using System;
using Godot;

namespace Saddlewild.Game.Ui;

/// <summary>A small lit scene inside a menu, for heroes, mounts and weapons. It has its own world, so nothing from the game shows in it.</summary>
public sealed partial class Stage : SubViewportContainer
{
    public SubViewport View { get; } = new() { OwnWorld3D = true, TransparentBg = true, Msaa3D = Viewport.Msaa.Msaa4X, HandleInputLocally = false, RenderTargetUpdateMode = SubViewport.UpdateMode.WhenVisible };
    public Camera3D Eye { get; } = new() { Fov = 30, Near = .1f, Far = 60 };
    public Stage()
    {
        Stretch = true; MouseFilter = MouseFilterEnum.Ignore; AddChild(View); View.AddChild(Eye);
        View.AddChild(new DirectionalLight3D { RotationDegrees = new(-46, 146, 0), LightEnergy = 1.5f, LightColor = new(1f, .94f, .82f), ShadowEnabled = true, DirectionalShadowMaxDistance = 24, ShadowBlur = .6f });
        View.AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new(0, 0, 0, 0), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new("b9b6e6"), AmbientLightEnergy = .62f, TonemapMode = Godot.Environment.ToneMapper.Linear } });
    }
    /// <param name="side">Moves the subject to the right by this many metres.</param>
    public void Look(Vector3 from, Vector3 at, float fov = 30, float side = 0) { Eye.Fov = fov; Eye.LookAtFromPosition(from, at); Eye.HOffset = -side; }

    /// <summary>A solid block with the slight tint per cube that the land has.</summary>
    public static MeshInstance3D Block(Vector3 size, Vector3 at, Color colour, float cube = .25f, float vary = .07f)
    {
        var im = Image.CreateEmpty(16, 16, false, Image.Format.Rgb8); uint r = 77; for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) { r = r * 1664525 + 1013904223; float t = 1 - vary + 2 * vary * ((r >> 16) & 255) / 255f; im.SetPixel(x, y, new(colour.R * t, colour.G * t, colour.B * t)); }
        var m = new StandardMaterial3D { AlbedoTexture = ImageTexture.CreateFromImage(im), TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest, Uv1Triplanar = true, Uv1WorldTriplanar = false, Uv1Scale = Vector3.One / (cube * 16), Roughness = 1, SpecularMode = BaseMaterial3D.SpecularModeEnum.Disabled };
        return new() { Mesh = new BoxMesh { Size = size, Material = m }, Position = at };
    }
    /// <summary>A piece of meadow to stand on, its top at height zero.</summary>
    public static Node3D Turf(float size) => new Node3D().With(Block(new(size, .22f, size), new(0, -.11f, 0), new("8fb83c")), Block(new(size, .5f, size), new(0, -.47f, 0), new("9c6b3d")));
}
