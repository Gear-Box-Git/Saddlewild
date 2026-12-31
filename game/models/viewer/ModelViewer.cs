using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Saddlewild.Game.Models.Viewer;

/// <summary>Draws models and clips to a picture, for checking art without playing. See tools/models/README.md.
/// Each row after "--" is subject:clip:frames[:turn]. A subject is a class (warden, fletcher, stormhand, slipknife),
/// a mount such as emberjack, emberjack/2 or emberjack/2/war/copper/first, a short name below, any model id such as enemy.snapper, or a class riding: warden@emberjack.
/// Several subjects with commas between them stand side by side, one to a frame.
/// With only "test" after "--" it checks every model and clip instead.</summary>
public sealed partial class ModelViewer : Node3D
{
    int _frame;
    string _out = "user://models.png";

    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        if (args is ["test"]) 
        {
            SetProcess(false);
            try { SelfTest(); }
            catch (Exception e) { GD.PrintErr(e); GD.Print("MODELS FAILED"); GetTree().Quit(1); }
            return;
        }
        _out = args.Length > 0 ? args[0] : _out;
        var rows = args.Skip(1).DefaultIfEmpty("warden:idle:4").Select(a => a.Split(':')).ToArray();
        var size = GetViewport().GetVisibleRect().Size;
        int most = rows.Max(r => int.Parse(r[2]));
        bool big = rows.Any(r => r[0].Contains("ember") || r[0].Contains("hush") || r[0].Contains("wild") || r[0].Contains("stag") || r[0].Contains("knight") || r[0].Contains("cragram") || r[0] == "enemy.snow_ogre" || r[0].Contains("pondback"));
        float cell = big ? 4.2f : 2.7f, high = big ? 3.4f : 2.6f; if (rows.Any(r => r[0] == "mother" || r[0].Contains("bully"))) (cell, high) = (6.6f, 4.6f); if (rows.Any(r => r[0] == "enemy.pale_antler")) (cell, high) = (6.8f, 6.2f);
        var tilt = Basis.FromEuler(new Vector3(-.3f, 0, 0));
        for (int r = 0; r < rows.Length; r++)
        {
            int n = int.Parse(rows[r][2]);
            float turn = rows[r].Length > 3 ? float.Parse(rows[r][3]) : 215;
            for (int i = 0; i < n; i++)
            {
                var spot = new Node3D { Position = tilt * new Vector3((i - (n - 1) / 2f) * cell, (rows.Length - 1) / 2f * high - r * high - high * .36f, 0) };
                AddChild(spot);
                var stand = new Node3D { RotationDegrees = new(0, turn, 0) };
                spot.AddChild(stand);
                stand.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = cell * .38f, BottomRadius = cell * .38f, Height = .04f, Material = new StandardMaterial3D { AlbedoColor = new("93a94a"), Roughness = 1 } }, Position = new(0, -.02f, 0) });
                var who = rows[r][0].Split(','); Subject(stand, who[i % who.Length], rows[r][1], n == 1 || who.Length > 1 ? 0 : i / (float)(n - 1));
            }
        }
        AddChild(new DirectionalLight3D { RotationDegrees = new(-42, -35, 0), LightEnergy = 1.35f, LightColor = new(1f, .94f, .82f) });
        AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new("9fc6dc"), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new("bcd2e8"), AmbientLightEnergy = .75f } });
        float tall = Math.Max(rows.Length * high, most * cell * size.Y / size.X);
        var cam = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = tall, Transform = new(tilt, tilt * new Vector3(0, 0, 30)), Far = 80 };
        AddChild(cam);
        cam.MakeCurrent();
    }

    /// <summary>Loads every model, plays every clip, and checks the promises the game relies on. Works without graphics.</summary>
    void SelfTest()
    {
        var bad = new List<string>();
        int clips = 0;
        foreach (var file in DirAccess.GetFilesAt("res://models").Where(f => f.EndsWith(".json", StringComparison.Ordinal) && !f.EndsWith(".anim.json", StringComparison.Ordinal)))
        {
            var m = BoxModel.Create(file[..^5]);
            m.AutoAdvance = false;
            AddChild(m);
            if (m.Animator is not { } a) continue;
            foreach (var name in a.Clips)
            {
                clips++;
                var (windup, active, _) = a.Timing(name);
                float clock = 0, hit = -1, lowest = 9, highest = -9;
                void Heard(string cue) { if (cue == "hit" && hit < 0) hit = clock; }
                void Stepped(Vector3 at) { lowest = Math.Min(lowest, at.Y); highest = Math.Max(highest, at.Y); }
                a.Cue += Heard;
                a.Footfall += Stepped;
                bool phased = windup > 0 && active > 0;
                if (phased) a.PlayAction(name, .8f, .2f, .5f); else a.SetLocomotion(name, 5);
                for (int i = 0; i < 120; i++) { clock += 1 / 60f; a.Advance(1 / 60f); }
                a.Cue -= Heard;
                a.Footfall -= Stepped;
                if (phased && hit >= 0 && hit is < .75f or > 1.05f) bad.Add($"{file} {name}: hit at {hit:0.00}s, wanted 0.80 to 1.00");
                if (phased && a.Action is not null) bad.Add($"{file} {name}: still playing after its time");
                if (highest > -9 && (lowest < -.1f || highest > .15f)) bad.Add($"{file} {name}: footfall at {lowest:0.00} to {highest:0.00} m");
                a.StopAction();
                a.SetLocomotion("idle", 0, 0);
                for (int i = 0; i < 20; i++) a.Advance(1 / 60f);
            }
        }
        foreach (var look in Sim.Content.ContentDb.Load().All<Sim.Quests.LookDef>())
            foreach (var (name, colour) in look.Colours ?? new Dictionary<string, string>())
                if (!Color.HtmlIsValid(colour) || !ModelData.Load(look.Model).Palette.Any(p => p.Name == name)) bad.Add($"{look.Id}: no colour '{name}' on {look.Model}, or '{colour}' is not one");
        var hero = Hero("warden");
        AddChild(hero);
        hero.AutoAdvance = false;
        hero.Animator!.SetLocomotion("run", 6);
        hero.Animator.Advance(.1f);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 600; i++) hero.Animator.Advance(1 / 60f);
        long made = GC.GetAllocatedBytesForCurrentThread() - before;
        if (made > 0) bad.Add($"animation made {made} bytes of garbage in 600 frames");
        foreach (var b in bad) GD.PrintErr(b);
        GD.Print(bad.Count == 0 ? $"MODELS OK: {clips} clips" : $"MODELS FAILED: {bad.Count}");
        GetTree().Quit(bad.Count == 0 ? 0 : 1);
    }

    static void Subject(Node3D stand, string what, string clip, float at)
    {
        if (what.StartsWith("weapon.", StringComparison.Ordinal) || what.StartsWith("forage.", StringComparison.Ordinal))
        {
            var w = BoxModel.Create(what);
            w.Position = new(0, .85f, 0);
            stand.AddChild(w);
            if (w.Animator is { } bow && bow.Has(clip)) Show(w, clip, at);
            return;
        }
        var parts = what.Split('@');
        if (parts.Length == 2)
        {
            var mount = Beast(parts[1]);
            stand.AddChild(mount);
            // Riding pairs a mount gait with a rider clip: "run+ride_run", or "run+ride_run+mace_1".
            var c = clip.Split('+');
            Show(mount, c[0], at);
            var rider = Hero(parts[0]);
            mount.Socket("saddle").AddChild(rider);
            rider.Animator!.Mounted = true;
            Show(rider, c[1], c.Length > 2 ? 0 : at);
            if (c.Length > 2) Act(rider, c[2], at);
            return;
        }
        if (parts[0].Split('+') is [var who, var arm])          // "slipknife+sickle" holds that weapon instead of the usual one
        {
            var kind = Enum.Parse<Saddlewild.Sim.Combat.HeroClass>(who, true); var def = System.Linq.Enumerable.First(Saddlewild.Sim.Content.ContentDb.Load().All<Saddlewild.Sim.Items.ItemDef>(), d => d.Model == "weapon." + arm);
            var h = Ui.UiKit.Hero(kind, def); stand.AddChild(h); var c = clip.Split('+'); Show(h, c[0], at); if (c.Length > 1) Act(h, c[1], at); return;
        }
        var m = what is "warden" or "fletcher" or "stormhand" or "slipknife" ? Hero(what) : Beast(what);
        stand.AddChild(m);
        var both = clip.Split('+');
        Show(m, both[0], at);
        if (both.Length > 1) Act(m, both[1], at);
    }

    /// <summary>emberjack/2 is its third breed; emberjack/2/war/copper/first wears those pieces, with - for none; emberjack/2/wild has no saddle.</summary>
    static BoxModel Steed(string what)
    {
        var p = what.Split('/'); string Piece(int i, string slot) => p.Length > i && p[i] != "-" ? $"tack.{slot}.{p[i]}" : "";
        return Play.TackLooks.Build("mount." + p[0], p.Length > 2 && p[2] == "wild" ? null : new(Piece(2, "saddle"), Piece(3, "barding"), Piece(4, "bell")), p.Length > 1 ? int.Parse(p[1]) : 0);
    }

    static BoxModel Beast(string what) => what.Split('/')[0] is "emberjack" or "cragram" or "pondback" or "hushwing" ? Steed(what) : what switch
    {
        "snapper" => BoxModel.Create("enemy.snapper"),
        "spitter" or "bruiser" => BoxModel.Create("enemy.snapper_" + what),
        "mother" => BoxModel.Create("enemy.mother_snapper"),
        "hare" or "boar" => BoxModel.Create("enemy.fraught_" + what),
        "bandit" => BoxModel.Create("enemy.reed_bandit"),
        _ => BoxModel.Create(what),
    };

    static BoxModel Hero(string cls)
    {
        var h = BoxModel.Create("hero." + cls);
        void Give(string id, string socket) => h.Attach(BoxModel.Create("weapon." + id), socket);
        if (cls == "warden") { Give("mace", "hand_r"); Give("shield", "shield"); }
        if (cls == "fletcher") Give("bow", "hand_l");
        if (cls == "stormhand") Give("staff", "hand_r");
        if (cls == "slipknife") { Give("twinblade", "hand_r"); Give("twinblade", "hand_l"); }
        return h;
    }

    static void Show(BoxModel m, string clip, float at)
    {
        m.AutoAdvance = false;
        if (m.Animator is not { } a) return;      // a thing that stands still
        if (clip.StartsWith("ride", StringComparison.Ordinal) || clip is "climb" or "cling" or "slide" or "idle" or "walk" or "trot" or "run" or "charge" or "back" or "strafe_l" or "strafe_r" or "fall" or "sit" or "rest" or "eat" or "glide" or "swim" or "swim_fast" or "tread" or "dive" or "drift" or "shell" or "shell_swim")
        {
            a.SetLocomotion(clip, 0, 0);
            a.Seek(at);
        }
        else Act(m, clip, at);
    }

    static void Act(BoxModel m, string clip, float at)
    {
        m.AutoAdvance = false;
        foreach (var p in m.Props) p.AutoAdvance = false;
        var a = m.Animator!;
        a.PlayAction(clip, fade: 0);
        a.SeekAction(at);
        foreach (var p in m.Props) if (p.Animator is { } pa && pa.Has(clip)) pa.SeekAction(at);
    }

    public override void _Process(double delta)
    {
        if (++_frame < 4) return;
        GetViewport().GetTexture().GetImage().SavePng(_out);
        GetTree().Quit();
    }
}
