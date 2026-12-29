using System.Collections.Generic;
using Godot;
using Saddlewild.Game.Audio;
using Saddlewild.Game.Models;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Items;

namespace Saddlewild.Game.Play;

/// <summary>Draws treasure chests as this player left them: closed until they have had their share.</summary>
public sealed partial class TreasureView : Node3D
{
    const float Seen = 110, Wide = 1.95f;
    static readonly Color[] Gold = [new("ffce4a"), new("fff1b8"), new("7cc4ff")], Wood = [new("8a5a30"), new("d9a441")];
    public SimWorld World = null!; public Hero Hero = null!; public SoundBank Sound = null!; public CubeEffects Cubes = null!;
    sealed class Chest { public required BoxModel Model; public required int Lid; public float Open, Speed; public bool Going; }
    readonly Dictionary<ContentId, Chest> _chests = []; float _look, _glint;

    public void Refresh(float delta)
    {
        if ((_look -= delta) <= 0)
        {
            _look = .3f; var me = Conv.View(Hero.Feet);
            foreach (var t in World.Treasure.All)
            {
                var c = World.Context.Content.Get<Saddlewild.Sim.World.LocationDef>(t.Place).Centre + t.Offset; bool near = new Vector2(c.X, c.Y).DistanceTo(new(me.X, me.Z)) < Seen;
                if (near && !_chests.ContainsKey(t.Id)) Put(t); else if (!near && _chests.Remove(t.Id, out var far)) far.Model.QueueFree();
            }
        }
        bool glint = (_glint -= delta) <= 0; if (glint) _glint = 1.6f;
        foreach (var c in _chests.Values)
        {
            if (c.Going)
            {   // thrown open, with one small bounce at the end
                c.Speed += 26 * delta; c.Open += c.Speed * delta; if (c.Open >= Wide) { c.Open = Wide; c.Speed *= -.3f; if (c.Speed > -.6f) c.Going = false; }
                Turn(c);
            }
            else if (glint && c.Open == 0) Cubes.Sparkle(c.Model.Position + Vector3.Up * .2f, 2, Gold);
        }
    }

    void Put(TreasureDef t)
    {
        bool had = Hero.Facts.Has(t.Fact); var m = BoxModel.Create("prop.chest", null, had ? ["glow"] : []); AddChild(m); m.Position = Conv.View(World.Treasure.PlaceOf(World.Context, t)); m.Rotation = new(0, t.Yaw, 0);
        var c = _chests[t.Id] = new() { Model = m, Lid = m.Skeleton!.FindBone("lid"), Open = had ? Wide : 0 }; Turn(c);
    }
    static void Turn(Chest c) => c.Model.Skeleton!.SetBonePoseRotation(c.Lid, new Quaternion(Vector3.Right, c.Open));

    public string? Prompt() => World.Treasure.Near(World.Context, Hero) is null ? null : "Open the chest";

    public void See(ISimEvent e)
    {
        if (e is not TreasureOpened o || o.Hero != Hero.Id) return;
        Hero.Facts.Hear("opened." + o.Treasure.Value, 1);              // in a joined game this may arrive before the fact does
        if (!_chests.TryGetValue(o.Treasure, out var c)) return;
        c.Going = true; c.Speed = 2; Sound.PlayAt("hit.block", c.Model.Position, .5f); Sound.Play("ui.quest", .8f);
        Cubes.Burst(c.Model.Position + Vector3.Up * .6f, Vector3.Up * 3, 26, 4, .13f, Gold); Cubes.Burst(c.Model.Position + Vector3.Up * .4f, Vector3.Up, 8, 3, .12f, Wood);
    }
}
