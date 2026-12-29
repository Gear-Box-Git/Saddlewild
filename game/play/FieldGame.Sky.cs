using System;
using Godot;
using Saddlewild.Game.Audio;
using Saddlewild.Game.World;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.World;

namespace Saddlewild.Game.Play;

/// <summary>Turns the world's clock and weather into light, rain, sound and thunder round the player.</summary>
public sealed partial class FieldGame
{
    WeatherView _weather = null!; Weather _air; OmniLight3D _lantern = null!; SoundBank.LoopHandle? _rainLoop, _windLoop, _nightLoop; float _thunder = 6, _rumble = -1, _leafy, _skyWait; Region _skyRegion; bool _softFlashes;

    void StartSky()
    {
        AddChild(_weather = new()); _weather.Start(_world.Terrain); _rainLoop = _sound.StartLoop("amb.rain"); _windLoop = _sound.StartLoop("amb.wind"); _nightLoop = _sound.StartLoop("amb.night"); foreach (var l in new[] { _rainLoop, _windLoop, _nightLoop }) if (l is not null) l.Volume = 0;
        AddChild(_lantern = new() { LightColor = new("ffcf8a"), OmniRange = 11, OmniAttenuation = 1.1f, LightEnergy = 0, Visible = false }); DrawSky(Conv.View(_hero.Feet), 1000);
    }

    void DrawSky(Vector3 at, float delta)
    {
        double days = SkyView.Forced?.Days ?? _world.Context.Now;
        if ((_skyWait -= delta) <= 0) { _skyWait = .3f; _skyRegion = _world.Terrain.Generator is ReachGenerator r ? r.RegionAt(_world.Terrain.Seed, at.X, at.Z) : Region.MarrowFord; }
        // Crossing into another region's weather takes some seconds, like walking into rain.
        _air = Weather.Between(_air, SkyView.Forced is { } f ? Weather.Of(f.Kind) : _world.Sky.WeatherAt(days, _skyRegion), 1 - MathF.Exp(-.35f * delta)); _leafy = Mathf.MoveToward(_leafy, _skyRegion == Region.Fernreach ? 1 : 0, delta * .2f);
        _sky.Set(days, _air); _weather.Follow(_camera.GlobalPosition, _air, _leafy, _skyRegion is Region.MarrowFord or Region.Fernreach ? Mathf.Clamp(_sky.Night * 1.6f - .6f, 0, 1) : 0, MathF.Min(delta, .1f));
        // Every hero carries a little light of their own, so the ground ahead can always be read.
        _lantern.Position = at + Vector3.Up * 2.4f; _lantern.LightEnergy = .85f * _sky.Night; _lantern.Visible = _sky.Night > .03f;
        _weather.Visible = !_sky.Under;
        void Hear(SoundBank.LoopHandle? l, float v) { if (l is not null) l.Volume = _sky.Under ? 0 : v; }       // none of it reaches the sea bed
        Hear(_rainLoop, _air.Rain * .9f); Hear(_windLoop, Mathf.Clamp((_air.Wind - .45f) * 1.8f, 0, .9f)); Hear(_nightLoop, _sky.Night * (1 - MathF.Max(_air.Rain, _air.Snow)) * .9f); Hear(_meadow, .8f * (1 - _sky.Night) * (1 - .7f * MathF.Max(_air.Rain, MathF.Max(_air.Snow, _air.Dust))));
        if (_rumble > 0 && (_rumble -= delta) <= 0) _sound.Play("weather.thunder", .55f + GD.Randf() * .45f);
        if (_air.Thunder > .5f && (_thunder -= MathF.Min(delta, .1f)) <= 0) { _thunder = 9 + GD.Randf() * 13; _rumble = .6f + GD.Randf() * 2.2f; if (!_softFlashes) _sky.Lightning(.38f); }
    }
}
