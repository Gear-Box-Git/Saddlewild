using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Saddlewild.Game.Ui;
using Saddlewild.Sim.Content;
using Saddlewild.Sim.Core;
using Saddlewild.Sim.Net;
using Saddlewild.Sim.Quests;
using Saddlewild.Sim.Save;

namespace Saddlewild.Game.Play;

/// <summary>The real game on top of the field: people, talks, quests and saving. "-- --field" starts the old practice field instead.</summary>
public sealed partial class FieldGame
{
    bool _story; Region _from = Region.MarrowFord; SaveStore? _store; Autosave? _autosave; DialoguePanel _talk = null!; QuestCard _card = null!; PeopleView _people = null!; string? _note; bool _toldTrouble; StoryBot? _reader;

    (SimWorld, Sim.Actors.Hero) BeginStory()
    {
        // A recording or a check must not touch, or depend on, anyone's saves.
        CharacterSave character; WorldSave world;
        if (_folder != "" && ContentDb.Load().All<QuestDef>().FirstOrDefault(q => q.Id.Value == $"quest.main.{From():00}") is { Region: not Region.MarrowFord } later) { _from = later.Region; return Later(later); }
        if (_folder != "" || Array.IndexOf(OS.GetCmdlineUserArgs(), "--screens") >= 0) (character, world) = (_folder == "" ? CharacterSave.Fresh("Rider", Online.Kind ?? default) with { Level = FirstField.HeroLevel } : Chapter(CharacterSave.Fresh("Rider", Online.Kind ?? default)), WorldSave.Fresh("The Reach", FirstField.Seed));
        else { _store = Saves(); (character, world) = Story.Continue(_store, out _note, Online.Kind); _autosave = new(_store, character, world); }
        (Online.Character, Online.Home) = (character, world.Id); return Story.Create(character, world);
    }

    /// <summary>"--chapter 4" starts a recording at the fourth main quest, at a level that suits it.</summary>
    static int From() { var a = OS.GetCmdlineUserArgs(); int i = Array.IndexOf(a, "--chapter"); return i < 0 ? 0 : int.Parse(a[i + 1], System.Globalization.CultureInfo.InvariantCulture); }
    /// <summary>A chapter beyond Marrow Ford opens at that region's first campfire, with its own earlier quests done.</summary>
    static (SimWorld, Sim.Actors.Hero) Later(QuestDef from)
    {
        var (w, h) = Sim.Balance.Journey.Arrive(Online.Kind ?? default, from.Region);
        foreach (var q in w.Context.Content.All<QuestDef>()) if (q.Main && q.Region == from.Region && string.CompareOrdinal(q.Id.Value, from.Id.Value) < 0) { h.Facts.Add(Facts.Started(q.Id), 1); h.Facts.Add(Facts.Done(q.Id), 1); }
        return (w, h);
    }
    static CharacterSave Chapter(CharacterSave c)
    {
        var a = OS.GetCmdlineUserArgs(); int i = Array.IndexOf(a, "--chapter"); if (i < 0) return c;
        int n = int.Parse(a[i + 1], System.Globalization.CultureInfo.InvariantCulture); var facts = new Dictionary<string, int>();
        for (int q = 1; q < n; q++) { var id = new ContentId($"quest.main.{q:00}"); facts[Facts.Started(id)] = facts[Facts.Done(id)] = 1; }
        return c with { Level = n + 3, Facts = facts };
    }

    void OpenStory(CanvasLayer layer)
    {
        var content = _world.Context.Content;
        AddChild(_people = new() { World = _world, Hero = _hero }); layer.AddChild(_card = new() { Hero = _hero, Content = content, Camera = _camera }); layer.AddChild(_talk = new() { Hero = _hero, Content = content });
        layer.MoveChild(_menu, -1); Options.Announce();
        _talk.Answered += (node, choice) => { if (_with is { } n) _session.Do(new AnswerTalk(n.Id, node, choice)); };
        if (_note is not null) _hud.Banner("Save restored", _note);
    }

    void Quiet()
    {
        _with = null;
        if (!_talk.Open) return;
        _talk.Close(); _quiet = .25f; _input.Active = !_paused; if (!_paused) Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    /// <summary>During a talk the hero stands still, and for a moment after, so that the last click is not also a swing.</summary>
    float _quiet; NpcDef? _with;
    InputFrame Hold(in InputFrame input)
    {
        if (_quiet > 0) _quiet -= SimConst.Dt;
        return (_talk.Open || _quiet > 0) && _reader is null ? input with { Held = 0, Move = default } : input;
    }

    void Hear(ISimEvent e)
    {
        var content = _world.Context.Content;
        switch (e)
        {
            case TalkTurned t when t.Hero == _hero.Id:
                if (t.Node == "") { Quiet(); break; }
                if (TalkSystem.Find(content, t.Npc, t.Node) is not { } node) break; var n = _with = content.Get<NpcDef>(t.Npc); if (!_talk.Open) _lean = Lean(n);
                _input.Active = false; Input.MouseMode = Input.MouseModeEnum.Visible; _talk.Show(n, node); _people.Speak(n.Id.Value); _sound.Play("ui.accept"); break;
            case QuestStarted q when q.Hero == _hero.Id: _card.Glow(); _hud.Banner(Words.Of(content, content.Get<QuestDef>(q.Quest).NameKey), "New quest"); break;
            case QuestAdvanced q when q.Hero == _hero.Id: _card.Glow(); _sound.Play("ui.xp"); break;
            case QuestCompleted q when q.Hero == _hero.Id: _card.Glow(); _hud.Banner(Words.Of(content, content.Get<QuestDef>(q.Quest).NameKey), "Quest complete"); _sound.Play("ui.quest"); break;
            case Sim.Items.MealEnded m when m.Hero == _hero.Id: _hud.Refuse("your meal has worn off"); break;
            case PlaceFound p when p.Hero == _hero.Id: _hud.Banner(Words.Of(content, content.Get<Sim.World.LocationDef>(p.Location).NameKey), "Discovered"); break;
        }
    }

    void Follow(float delta)
    {
        if (_reader is not null && _folder != "" && _frame % 50 == 0) _talk.Press();
        _people.Refresh(delta); _card.Down = _taming.Card.Covers + _meter.Covers; _card.Refresh(delta); _hud.Visible = !_talk.Open && !_paused; _card.Visible = !_talk.Open;
        if (_store?.Problem is { } why && !_toldTrouble) { _toldTrouble = true; _hud.Banner("Could not save", why); } else if (_store?.Problem is null) _toldTrouble = false;
    }

    float _lean;
    float Towards(NpcDef n) { var to = Conv.View(TalkSystem.PlaceOf(_world.Context, n)) - Conv.View(_hero.Feet); return Mathf.Atan2(-to.X, -to.Z); }
    /// <summary>The first side with room for the camera, or the roomiest: people also work under low roofs.</summary>
    float Lean(NpcDef n)
    {
        float at = Towards(n), best = 1.15f, most = 0;
        foreach (float lean in (ReadOnlySpan<float>)[1.15f, -1.15f, 1.6f, -1.6f, .7f, -.7f]) { float room = _camera.Room(at + lean); if (room > most + .2f) (best, most) = (lean, room); if (room > 4.5f) break; }
        return best;
    }
    /// <summary>During a talk the view swings to one side, so the hero does not stand in front of whoever is speaking.</summary>
    float TalkTurn(float delta)
    {
        if (!_talk.Open || _with is not { } n) return 0;
        float want = Towards(n) + _lean; return Mathf.Wrap(_camera.Yaw - want, -Mathf.Pi, Mathf.Pi) * (1 - Mathf.Exp(-4 * delta));
    }

    string? Ask() => _talk.Open ? null : _world.Quests.Talk.Near(_world.Context, _hero) is { } n ? $"Talk to {Words.Of(_world.Context.Content, n.NameKey)}" : null;

    static SaveStore Saves() => new(ProjectSettings.GlobalizePath("user://saves"));
    /// <summary>Before joining a friend: takes your own character along, and opens the store they will come back to.</summary>
    void PackForJourney() { if (!_story || Online.Join is null) return; _store = Saves(); Online.Character ??= Story.Continue(_store, out _, Online.Kind).Item1; }
    /// <summary>After a visit: writes down what the friend's host sent back.</summary>
    void KeepGuest() { if (_session is NetClient && _store is not null && Online.Character is { } c) { _store.Put(c); _store.Flush(); } }

    void LeaveStory() { if (_autosave is null) return; _autosave.Now(_hero); _store!.Flush(); }
}
