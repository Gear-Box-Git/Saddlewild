using System;
using System.Globalization;
using Godot;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.World;

namespace Saddlewild.Game.World;

/// <summary>Pictures of the land without play. "-- --view folder [seed] name:x,z,up,yaw,pitch ..." saves one picture for each view; positions in metres, up is above the ground or the water, angles in degrees; one more number at the end measures up from the sea bed.
/// "-- --ride [seed]" flies 2 km in a straight line at 52 m/s, four times an Emberjack's pace, and reports how long the main thread took for land each frame.</summary>
public sealed partial class Tour : Node3D
{
    TerrainView _land = null!; WeatherView _weather = null!; SkyView _sky = null!; readonly ReachGenerator _reach = new(); uint _seed = FirstField.Seed; string[] _views = []; string _folder = ""; int _view = -1, _wait, _frames; Camera3D _camera = null!; bool _ride; float _along; readonly System.Collections.Generic.List<double> _cost = [];

    public override void _Ready()
    {
        var a = OS.GetCmdlineUserArgs(); _ride = a[0] == "--ride"; int k = _ride ? 1 : 2; if (!_ride) _folder = a[1];
        if (a.Length > k && uint.TryParse(a[k], NumberStyles.None, CultureInfo.InvariantCulture, out uint s)) { _seed = s; k++; }
        _views = Array.FindAll(a[k..], v => v.Contains(':')); AddChild(_sky = new()); _sky.Start(_seed, ReachGenerator.WaterCube * SimConst.CubeSize + .35f); AddChild(_land = new()); _land.Start(_reach, _seed); AddChild(_weather = new()); _weather.Start(new VoxelWorld(_reach, _seed, ReachGenerator.WaterCube * SimConst.CubeSize + .35f));
        AddChild(_camera = new() { Near = .1f, Far = 2600, Fov = 62 }); _camera.MakeCurrent(); if (!_ride) Next();
    }

    void Next()
    {
        if (++_view >= _views.Length) { GetTree().Quit(); return; }
        var p = Array.ConvertAll(_views[_view].Split(':')[1].Split(','), v => float.Parse(v, CultureInfo.InvariantCulture)); float ground = (_reach.SurfaceCube(_seed, Mathf.FloorToInt(p[0] * 2), Mathf.FloorToInt(p[1] * 2)) + 1) * .5f;
        _camera.Position = new(p[0], Mathf.Max(ground, 10.4f) + p[2], p[1]); _camera.RotationDegrees = new(p[4], p[3], 0); _wait = 0;
        float water = ReachGenerator.WaterCube * SimConst.CubeSize + .35f; if (p.Length > 5) _camera.Position = _camera.Position with { Y = ground + p[2] }; bool under = _camera.Position.Y < water; _sky.SetUnder(under); _land.UnderWater(under ? water : -1000);
        for (int i = 0; i < 80; i++) _sky.Follow(_camera.Position, 0);
    }

    public override void _Process(double delta)
    {
        if (_ride) { Ride(); return; }
        _land.Follow(_camera.Position); RenderingServer.RenderLoopEnabled = _land.Pending == 0; if (_land.Pending > 0) return;
        if (SkyView.Forced is { } sky) _weather.Follow(_camera.Position, Weather.Of(sky.Kind), _reach.RegionAt(_seed, _camera.Position.X, _camera.Position.Z) == Sim.Content.Region.Fernreach ? 1 : 0, _sky.Night, (float)delta);
        if (++_wait == 3) Save();
    }

    async void Save()
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SaveJpg($"{_folder}/{_views[_view].Split(':')[0]}.jpg", .92f);
        GD.Print($"{_views[_view]} draws {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} triangles {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)}"); Next();
    }

    void Ride()
    {
        if (_frames == 0) { _land.Follow(new(-1000, 0, 0)); if (_land.Pending > 0) return; Engine.MaxFps = 60; }
        _frames++; _along += 52f / 60; var at = new Vector3(-1000 + _along, 0, 0); long from = System.Diagnostics.Stopwatch.GetTimestamp(); _land.Follow(at); _sky.Follow(at, 1 / 60f);
        _cost.Add(System.Diagnostics.Stopwatch.GetElapsedTime(from).TotalMilliseconds); _most = Math.Max(_most, _land.Pending);
        if (_along < 2000) return;
        _cost.Sort(); GD.Print(FormattableString.Invariant($"RIDE {_along:0} m, land on the main thread: median {_cost[_cost.Count / 2]:0.00} ms, 99% {_cost[(int)(_cost.Count * .99)]:0.00} ms, worst {_cost[^1]:0.00} ms; most tiles waiting {_most}")); GetTree().Quit();
    }
    int _most;
}
