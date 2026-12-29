using System;
using System.Collections.Generic;
using Godot;
using Saddlewild.Game.Audio;
using Saddlewild.Game.Models;
using Saddlewild.Game.Ui;
using Saddlewild.Sim.Actors;
using Saddlewild.Sim.Combat;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Mounts;

namespace Saddlewild.Game.Play;

/// <summary>Everything seen and heard of taming: bushes, snares, food held out, the trust card, and how mounts say they need a rest.</summary>
public sealed partial class TamingView : Node3D
{
    const float Seen = 130;
    static readonly Color[] Leaf = [new("4f9a3c"), new("38762f"), new("ff6a2b")], Wood = [new("7a4a28"), new("e3cf9a"), new("c79a63")], Trusting = [new("8fe39a"), new("d8ffd0"), new("ffce4a")];
    public SimContext World = null!; public Hero Hero = null!; public Hud Hud = null!; public TrustCard Card = null!; public SoundBank Sound = null!; public CubeEffects Cubes = null!; public Dictionary<EntityId, ActorView> Views = null!;
    readonly Dictionary<EntityId, BoxModel> _bushes = [], _snares = [], _food = []; readonly Dictionary<EntityId, float> _trust = []; readonly List<EntityId> _gone = []; readonly HashSet<EntityId> _feeding = [];

    public void Refresh(float delta)
    {
        _feeding.Clear();
        foreach (var a in World.Actors)
        {
            if (a is Forage f && (f.Feet - Hero.Feet).Length() < Seen && !_bushes.ContainsKey(f.Id)) _bushes[f.Id] = Put(f.Def.Value, f);
            if (a is not Mount { Wild: { } w } m || !Views.TryGetValue(m.Id, out var v)) continue;
            if (m.State == MountState.Trapped && !_snares.ContainsKey(m.Id)) _snares[m.Id] = Put("prop.snare", m);
            if (w.Suitor is { } s && TrustCard.FeedsFrom(m, s)) { _feeding.Add(s.Id); Hold(s, m); }
            float before = _trust.GetValueOrDefault(m.Id); _trust[m.Id] = w.Trust; if (before < 2.55f && w.Trust is >= 2.55f and < 2.9f) { Sound.PlayAt(ActorView.Call(v.Actor, "charge"), v.Feet, .5f); Cubes.Puff(v.Feet, Vector3.Zero, 8); }     // the rush that tests them
        }
        Clear(_bushes, id => World.Find(id) is not { } b || (b.Feet - Hero.Feet).Length() > Seen + 10); Clear(_snares, id => World.Find(id) is not Mount { State: MountState.Trapped }); Clear(_food, id => !_feeding.Contains(id));
        Card.Refresh(delta);
    }
    BoxModel Put(string model, Actor at) { var b = BoxModel.Create(model); AddChild(b); b.Position = Conv.View(at.Feet); b.Rotation = new(0, at.Yaw, 0); return b; }
    void Clear(Dictionary<EntityId, BoxModel> all, Predicate<EntityId> over)
    {
        _gone.Clear(); foreach (var id in all.Keys) if (over(id)) _gone.Add(id);
        foreach (var id in _gone) { var held = Views.TryGetValue(id, out var v) && v.Actor is Hero; if (IsInstanceValid(all[id])) { if (held) v!.Model.Detach(all[id]); all[id].QueueFree(); } all.Remove(id); if (held) { v!.Offering = false; Hands(v, true); } }
    }
    /// <summary>The weapon is put away while food is held out.</summary>
    void Hold(Hero h, Mount m)
    {
        if (_food.ContainsKey(h.Id) || !Views.TryGetValue(h.Id, out var v)) return;
        Hands(v, false); v.Offering = true; _food[h.Id] = v.Model.Attach(BoxModel.Create(m.Kind.Food.Value), "hand_r");
    }
    static void Hands(ActorView v, bool armed) { foreach (var c in v.Model.Socket("hand_r").GetChildren()) if (c is BoxModel { Data.Id: var id } b && id.StartsWith("weapon.", StringComparison.Ordinal)) b.Visible = armed; }

    /// <summary>While food is held out, the camera drifts to one side so that the hero does not hide the animal. Gives the yaw to drift to.</summary>
    public float? Beside()
    {
        if (Card.About is not { } m || !TrustCard.FeedsFrom(m, Hero)) return null;
        return Angles.Of(m.Feet - Hero.Feet) + .85f;          // from the right, where the hand with the food is
    }

    /// <summary>The one thing Interact would do here, if anything.</summary>
    public string? Prompt()
    {
        foreach (var a in World.Actors) if (a is Forage f && (f.Feet - Hero.Feet).Length() < TamingSystem.Reach) return TrustCard.Words(World, f.Def.Value + ".pick");
        if (Card.About is not { Wild: { } w } m || Hero.Riding is not null) return null; float gap = (m.Feet - Hero.Feet).Length();
        if (m.State == MountState.Trapped) return gap < TamingSystem.Reach + .5f && !TrustCard.Guarded(World, m) ? "Open the snare" : null;
        return gap < TamingSystem.OfferRange && MountFood.Any(Hero, m) && w.Mood is WildMood.Grazing or WildMood.Watching && gap < TamingSystem.OfferRange ? $"Offer {TrustCard.FoodName(World, m)}" : null;
    }

    public void See(ISimEvent e)
    {
        switch (e)
        {
            case Foraged f: Sound.PlayAt("ui.loot", Conv.View(f.At)); Cubes.Burst(Conv.View(f.At), Vector3.Up * 2, 16, 4, .14f, Leaf); break;
            case MountFreed f when Views.TryGetValue(f.Mount, out var v): Sound.PlayAt("hit.block", v.Feet); Cubes.Burst(v.Feet + Vector3.Up * .8f, Vector3.Up * 2, 34, 6, .2f, Wood); v.Anim.PlayAction("happy"); break;
            case MountStartled s when Views.TryGetValue(s.Mount, out var v): v.Anim.PlayAction("alert"); Sound.PlayAt(ActorView.Call(v.Actor, "tired"), v.Feet); Cubes.Puff(v.Feet, Vector3.Zero, 8); if (s.Player == Hero.Id) Hud.Refuse(s.Why); break;
            case FoodOffered o when Views.TryGetValue(o.Mount, out var v): v.Anim.PlayAction("alert"); Sound.PlayAt(ActorView.Call(v.Actor, "idle"), v.Feet); break;
            case OfferEnded { Why: not "" } o when o.Player == Hero.Id: Hud.Refuse(o.Why); Sound.Play("ui.back", .7f); break;
            case TrustGained t when Views.TryGetValue(t.Mount, out var v): Sound.PlayAt(ActorView.Call(v.Actor, "happy"), v.Feet); Cubes.Sparkle(v.Feet, 18 + t.Parts * 8, Trusting); break;
            case MountTamed t when Views.TryGetValue(t.Player, out var v):
                Cubes.Ring(v.Feet, 3, 40, Trusting, .9f); if (t.Player != Hero.Id) break;
                bool now = Hero.Companion?.Record == t.Mount.Id || Hero.Stable.Count <= 1; Sound.Play("ui.quest"); Hud.Banner($"{TrustCard.Words(World, MountRules.BreedOf(World.Content, t.Mount.Kind, t.Mount.Breed).NameKey)} {t.Mount.Kind} tamed", now ? "It trusts you. Whistle, and climb on" : "It has joined your stable"); break;
            case MountRetreated r when Views.TryGetValue(r.Mount, out var v): Sound.PlayAt(ActorView.Call(v.Actor, "retreat"), v.Feet); if (r.Mount == Hero.Companion?.Id) Hud.Refuse("your mount needs a rest"); break;
            case MountRecovered r when Views.TryGetValue(r.Mount, out var v): Sound.PlayAt(ActorView.Call(v.Actor, "answer"), v.Feet); v.Anim.PlayAction("happy"); break;
            case MountSwapped s when Views.TryGetValue(s.To, out var v):
                Cubes.Ring(v.Feet, 1.4f, 26, Trusting, .9f); Cubes.Puff(v.Feet, Vector3.Zero, 14, .18f); Sound.PlayAt("mount.up", v.Feet, .8f); Sound.PlayAt(ActorView.Call(v.Actor, "answer"), v.Feet, .8f); if (s.Ridden && v.Actor is Mount { Rider: { } up } && Views.TryGetValue(up.Id, out var rider)) rider.SitOn(v); break;
            case MountFed f when Views.TryGetValue(f.Mount, out var v): v.Anim.PlayAction("happy"); Sound.PlayAt(ActorView.Call(v.Actor, "happy"), v.Feet); Cubes.Sparkle(v.Feet, 26, Trusting); break;
            case MountGrew g when g.Hero == Hero.Id && g.Level < Hero.Level && Views.TryGetValue(g.Mount, out var v): Cubes.Sparkle(v.Feet, 20, Trusting); break;
            case BondGrew b when b.Hero == Hero.Id && Views.TryGetValue(b.Mount, out var v):
                int own = MountCare.IndexOf(Hero, ((Mount)v.Actor).Record); if (own < 0) break;
                v.Anim.PlayAction("happy"); Sound.PlayAt(ActorView.Call(v.Actor, "happy"), v.Feet); Cubes.Ring(v.Feet, 2, 30, Trusting, .9f); Hud.Banner($"{MountCare.NameOf(Hero.Stable[own])} trusts you more", $"Heart {b.Hearts} of {MountCare.MostHearts}"); break;
            case MountWaits r when r.Mount == Hero.Companion?.Id: Hud.Refuse("your mount cannot reach you, and waits"); break;
            case DamageDealt d when Views.TryGetValue(d.Hit.Target, out var v) && v.Actor is Mount: v.Flash(); Sound.PlayAt(ActorView.Call(v.Actor, "hurt"), v.Feet); Cubes.Burst(Conv.View(d.At), Vector3.Zero, 6, 4, .13f, [new("ff6b6b"), new("ffffff")]); if (!v.Anim.Has("hurt")) break; v.Anim.PlayAction("hurt"); break;
        }
    }
}
