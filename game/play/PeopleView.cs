using System.Collections.Generic;
using Godot;
using Saddlewild.Game.Models;
using Saddlewild.Game.Ui;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Quests;

namespace Saddlewild.Game.Play;

/// <summary>Draws the people of the Reach where this player's story puts them, with a name and a mark when they have something new to say.</summary>
public sealed partial class PeopleView : Node3D
{
    const float Seen = 140;
    public SimWorld World = null!; public Hero Hero = null!;
    sealed class Person { public required NpcDef Def; public BoxModel? Model; public Label3D? Name, Mark; public float Yaw; }
    readonly List<Person> _people = []; float _time, _look;

    // Stand-ins made from the hero models until the town has its own.
    static (string Model, float Size, Dictionary<string, Color> Colours) Outfit(string look) => look switch
    {
        "stablehand" => ("hero.fletcher", 1.04f, new() { ["cloth"] = new("c98a3a"), ["cloth_dark"] = new("9c6527"), ["hair"] = new("8d8a86"), ["skin"] = new("a86f48"), ["skin_shade"] = new("925d3a"), ["trim"] = new("5b3319") }),
        "apprentice" => ("hero.slipknife", .86f, new() { ["cloth"] = new("3f8f96"), ["cloth_dark"] = new("2c6b72"), ["hair"] = new("d9a94f"), ["hair_light"] = new("ecc676"), ["trim"] = new("f2ead2") }),
        "smith" => ("hero.warden", 1.1f, new() { ["cloth"] = new("8a3f2c"), ["cloth_dark"] = new("642c1f"), ["trim"] = new("d9b36a"), ["steel"] = new("7a5538"), ["steel_dark"] = new("5e4029"), ["steel_light"] = new("94694a"), ["skin"] = new("7a4a33"), ["skin_shade"] = new("683d29") }),
        "reeve" => ("hero.slipknife", 1.05f, new() { ["cloth"] = new("4a4f6b"), ["cloth_dark"] = new("363a52"), ["hair"] = new("d8d4cc"), ["hair_light"] = new("ece9e2"), ["trim"] = new("b9a15a") }),
        "rider" => ("hero.fletcher", .96f, new() { ["cloth"] = new("6d7f3a"), ["cloth_dark"] = new("515f2a"), ["hair"] = new("e6e2da"), ["trim"] = new("a8432f") }),
        "miller" => ("hero.slipknife", 1.02f, new() { ["cloth"] = new("efe6d2"), ["cloth_dark"] = new("cfc3a8"), ["hair"] = new("6b3d22"), ["hair_light"] = new("86502f"), ["trim"] = new("b5563a") }),
        _ => ("hero.warden", 1, []),
    };

    public override void _Ready() { foreach (var n in World.Context.Content.All<NpcDef>()) _people.Add(new() { Def = n, Yaw = n.Facing(World.Context.Content) }); }

    /// <summary>True if talking to them now would move a quest on or offer one.</summary>
    bool HasNews(NpcDef n)
    {
        foreach (var t in World.Context.Content.All<TalkDef>()) if (t.Npc == n.Id)
            foreach (var node in t.Nodes) if (node.Open && When.All(node.When, Hero.Facts))
            {
                foreach (string f in node.Facts ?? []) if (!Hero.Facts.Has(f)) return true;
                foreach (var c in node.Choices ?? []) foreach (var to in t.Nodes) if (to.Name == c.Go && to.Starts is { } q && !Hero.Facts.Has(Facts.Started(q))) return true;
                return node.Starts is { } s && !Hero.Facts.Has(Facts.Started(s));
            }
        return false;
    }

    public void Refresh(float delta)
    {
        _time += delta; bool check = (_look -= delta) <= 0; if (check) _look = .25f; var me = Conv.View(Hero.Feet);
        foreach (var p in _people)
        {
            if (check)
            {
                var at = Conv.View(TalkSystem.PlaceOf(World.Context, p.Def)); bool here = at.DistanceTo(me) < Seen && When.All(p.Def.When, Hero.Facts);
                if (here && p.Model is null) Make(p); if (p.Model is null) continue;
                p.Model.Visible = p.Name!.Visible = p.Mark!.Visible = here; p.Model.Position = at; p.Name.Position = at + Vector3.Up * 2.15f; p.Name.Visible &= at.DistanceTo(me) < 14; p.Mark.Visible &= HasNews(p.Def);
            }
            if (p.Model is not { Visible: true } m) continue;
            var to = me - m.Position; float want = to.Length() < 6 ? Mathf.Atan2(-to.X, -to.Z) : p.Def.Facing(World.Context.Content); p.Yaw = Mathf.LerpAngle(p.Yaw, want, 1 - Mathf.Exp(-6 * delta)); m.Rotation = new(0, p.Yaw, 0);
            p.Mark!.Position = m.Position + Vector3.Up * (2.75f + .1f * Mathf.Sin(_time * 3));
        }
    }

    void Make(Person p)
    {
        var (model, size, colours) = Outfit(p.Def.Look); AddChild(p.Model = BoxModel.Create(model, colours)); p.Model.Scale = Vector3.One * size;
        Label3D Tag(string s, int px, string c) { var l = new Label3D { Text = s, Font = Hud.Weight(650), FontSize = px, PixelSize = .005f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = new(c), OutlineModulate = new("2a2350"), OutlineSize = 14 }; AddChild(l); return l; }
        p.Name = Tag(Words.Of(World.Context.Content, p.Def.NameKey), 52, "ffffff"); p.Mark = Tag("!", 130, "ffce4a");
    }
    public void Speak(string npc) { foreach (var p in _people) if (p.Def.Id.Value == npc) p.Model?.Animator?.PlayAction("interact"); }
}
