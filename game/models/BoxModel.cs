using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

namespace Saddlewild.Game.Models;

/// <summary>A character, creature or weapon built from the box data in this folder. Characters draw as one skinned mesh,
/// shared by every copy with the same colours. Faces -Z with its feet at the origin.</summary>
public sealed partial class BoxModel : Node3D
{
    static readonly Dictionary<string, ModelData> Loaded = [];
    static readonly Dictionary<string, ArrayMesh> Meshes = [];
    static ShaderMaterial? _material;

    readonly Dictionary<string, Node3D> _sockets = [];
    readonly List<BoxModel> _props = [];
    MeshInstance3D _mesh = null!;
    MeshInstance3D? _cubes;

    public ModelData Data { get; private set; } = null!;
    /// <summary>Null for anything with a single bone, such as a mace.</summary>
    public Skeleton3D? Skeleton { get; private set; }
    /// <summary>Null when the model has no animation file.</summary>
    public BoxAnimator? Animator { get; private set; }
    /// <summary>Set false to drive <see cref="BoxAnimator.Advance"/> yourself.</summary>
    public bool AutoAdvance { get; set; } = true;

    /// <summary>The colours this model shows most of, for bits that fly off it. Each comes as often as it is seen.</summary>
    public Color[] Chips => Data.Chips;

    static ModelData Of(string id) { if (!Loaded.TryGetValue(id, out var data)) Loaded[id] = data = ModelData.Load(id); return data; }
    /// <summary>The box groups a model has, any of which can be left out.</summary>
    public static IReadOnlyList<string> GroupsOf(string id) => Of(id).Groups;

    /// <param name="id">File name without .json, such as "hero.warden" or "mount.emberjack".</param>
    /// <param name="colours">Replaces palette colours by name: a breed's coat, a hero's skin.</param>
    /// <param name="hide">Box groups to leave out, such as "tack" on a wild mount.</param>
    public static BoxModel Create(string id, IReadOnlyDictionary<string, Color>? colours = null, params string[] hide)
    {
        var data = Of(id);
        var model = new BoxModel { Data = data, Name = id.Replace('.', '_'), _colours = colours };
        var mesh = MeshOf(data, colours, hide);
        model._mesh = new MeshInstance3D { Mesh = mesh, MaterialOverride = Material };
        if (data.Bones.Length == 1) { model.AddChild(model._mesh); return model; }

        var skeleton = model.Skeleton = new Skeleton3D();
        var skin = new Skin();
        for (int i = 0; i < data.Bones.Length; i++)
        {
            var b = data.Bones[i];
            skeleton.AddBone(b.Name);
            if (b.Parent >= 0) skeleton.SetBoneParent(i, b.Parent);
            var at = b.Parent >= 0 ? b.Pivot - data.Bones[b.Parent].Pivot : b.Pivot;
            skeleton.SetBoneRest(i, new Transform3D(Basis.Identity, at));
            skeleton.SetBonePosePosition(i, at);
            skeleton.SetBonePoseScale(i, b.Scale);
            skin.AddBind(i, new Transform3D(Basis.Identity, -b.Pivot));
        }
        model.AddChild(skeleton);
        skeleton.AddChild(model._mesh);
        model._mesh.Skin = skin;
        model._mesh.Skeleton = new NodePath("..");
        // Animation can reach past the resting box, and culling must not blink a leaping mount away.
        var box = mesh.GetAabb();
        model._mesh.CustomAabb = box.Grow(box.GetLongestAxisSize() * .6f);
        if (AnimData.Load(data.Rig) is { } anim) model.Animator = new BoxAnimator(model, anim);
        return model;
    }

    /// <summary>Changes the colours and hidden groups of a model that is already in use. Its pose, and whoever rides it, stay as they are.</summary>
    public void Redress(IReadOnlyDictionary<string, Color>? colours, params string[] hide) { _colours = colours; Hide(hide); }

    /// <summary>A node that follows a named point: hand_r, hand_l, shield, back, crown; saddle, mouth; tip, trail_a, trail_b.</summary>
    public Node3D Socket(string name)
    {
        if (_sockets.TryGetValue(name, out var node)) return node;
        if (!Data.Sockets.TryGetValue(name, out var s)) throw new KeyNotFoundException($"{Data.Id} has no socket '{name}'");
        node = new Node3D { Name = name, Transform = new Transform3D(Basis.FromEuler(s.Rotation), s.At - Data.Bones[s.Bone].Pivot) };
        if (Skeleton is null) AddChild(node);
        else
        {
            var follow = new BoneAttachment3D { Name = "on_" + name, BoneName = Data.Bones[s.Bone].Name };
            Skeleton.AddChild(follow);
            follow.AddChild(node);
        }
        return _sockets[name] = node;
    }

    /// <summary>Puts a weapon in a socket. A prop with its own clips, such as the bow, plays along with the holder's actions.</summary>
    public BoxModel Attach(BoxModel prop, string socket)
    {
        prop.GetParent()?.RemoveChild(prop);
        Socket(socket).AddChild(prop);
        if (!_props.Contains(prop)) _props.Add(prop);
        return prop;
    }

    public void Detach(BoxModel prop) { prop.GetParent()?.RemoveChild(prop); _props.Remove(prop); }
    internal IReadOnlyList<BoxModel> Props => _props;

    /// <summary>Hand-placed weapon cubes. A cell (x, y, z) fills the space from that corner to the next, in the weapon's own grid.</summary>
    public void SetCubes(IEnumerable<(Vector3I Cell, Color Colour)> cubes)
    {
        if (!Data.Grid) throw new InvalidOperationException($"{Data.Id} does not take cubes");
        var b = new MeshBuilder();
        foreach (var (cell, colour) in cubes) b.Box(new Vector3(cell.X, cell.Y, cell.Z) * Data.Unit, Vector3.One * Data.Unit, colour, false, Data.Unit, -1);
        if (_cubes is null) AddChild(_cubes = new MeshInstance3D { MaterialOverride = Material });
        _cubes.Mesh = b.Empty ? null : b.Build();
    }

    /// <summary>White hit blink, 0 to 1. Also reaches whatever the model is holding.</summary>
    public void SetFlash(float amount)
    {
        _mesh.SetInstanceShaderParameter("flash", amount);
        _cubes?.SetInstanceShaderParameter("flash", amount);
        foreach (var p in _props) p.SetFlash(amount);
    }

    public override void _Process(double delta) { if (AutoAdvance) Animator?.Advance((float)delta); }

    /// <summary>0 is solid, 1 is gone. Only a model that is fading pays for it.</summary>
    public void SetFade(float amount)
    {
        if (amount == _fade) return;
        _fade = amount; foreach (var m in (ReadOnlySpan<MeshInstance3D?>)[_mesh, _cubes]) if (m is not null) { m.MaterialOverride = amount > 0 ? Faded : Material; if (amount > 0) m.SetInstanceShaderParameter("fade", amount); }
        foreach (var p in _props) p.SetFade(amount);
    }
    float _fade;
    static ShaderMaterial? _faded;
    static ShaderMaterial Faded => _faded ??= new ShaderMaterial { Shader = new Shader { Code = Material.Shader.Code.Replace("shader_type spatial;", "shader_type spatial;\n#define FADED", StringComparison.Ordinal) } };
    static ShaderMaterial Material => _material ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://models/box_model.gdshader") };

    static ArrayMesh MeshOf(ModelData data, IReadOnlyDictionary<string, Color>? colours, string[] hide)
    {
        var key = data.Id + "|" + string.Join(",", hide.Order()) + "|" +
            (colours is null ? "" : string.Join(",", colours.OrderBy(c => c.Key).Select(c => c.Key + c.Value.ToHtml())));
        if (!Meshes.TryGetValue(key, out var mesh)) Meshes[key] = mesh = BuildMesh(data, colours, hide);
        return mesh;
    }
    IReadOnlyDictionary<string, Color>? _colours;
    /// <summary>Leaves out these box groups from now on, and shows all others. Names the model does not have are ignored.</summary>
    public void Hide(params string[] groups) => _mesh.Mesh = MeshOf(Data, _colours, groups);

    static ArrayMesh BuildMesh(ModelData d, IReadOnlyDictionary<string, Color>? colours, string[] hide)
    {
        var b = new MeshBuilder();
        foreach (var x in d.Boxes)
        {
            if (Array.IndexOf(hide, d.Groups[x.Group]) >= 0) continue;
            var p = d.Palette[x.Colour];
            var c = colours is not null && colours.TryGetValue(p.Name, out var over) ? over : p.Colour;
            b.Box(x.At, x.Size, c, p.Glow, d.Grid ? d.Unit : d.Unit * 2, d.Bones.Length > 1 ? x.Bone : -1);
        }
        return b.Build();
    }

    sealed class MeshBuilder
    {
        readonly List<Vector3> _v = [], _n = [];
        readonly List<Color> _c = [];
        readonly List<float> _rest = [], _w = [];
        readonly List<int> _i = [], _b = [];
        public bool Empty => _v.Count == 0;

        public void Box(Vector3 at, Vector3 size, Color colour, bool glow, float cell, int bone)
        {
            colour.A = glow ? 0 : 1;
            for (int axis = 0; axis < 3; axis++)
                for (int side = -1; side <= 1; side += 2)
                {
                    var n = Vector3.Zero; n[axis] = side;
                    int u = (axis + 1) % 3, w = (axis + 2) % 3, first = _v.Count;
                    for (int k = 0; k < 4; k++)
                    {
                        var p = at;
                        if (side > 0) p[axis] += size[axis];
                        if (k is 1 or 2) p[u] += size[u];
                        if (k is 2 or 3) p[w] += size[w];
                        _v.Add(p); _n.Add(n); _c.Add(colour);
                        var r = p - n * cell * .02f;       // nudged inside, so the tint pattern never sits on an edge
                        _rest.Add(r.X); _rest.Add(r.Y); _rest.Add(r.Z); _rest.Add(cell);
                        if (bone >= 0) { _b.Add(bone); _b.Add(0); _b.Add(0); _b.Add(0); _w.Add(1); _w.Add(0); _w.Add(0); _w.Add(0); }
                    }
                    // Godot's front faces wind clockwise.
                    ReadOnlySpan<int> order = side > 0 ? [0, 2, 1, 0, 3, 2] : [0, 1, 2, 0, 2, 3];
                    foreach (var o in order) _i.Add(first + o);
                }
        }

        public ArrayMesh Build()
        {
            var a = new Godot.Collections.Array();
            a.Resize((int)Mesh.ArrayType.Max);
            a[(int)Mesh.ArrayType.Vertex] = _v.ToArray();
            a[(int)Mesh.ArrayType.Normal] = _n.ToArray();
            a[(int)Mesh.ArrayType.Color] = _c.ToArray();
            a[(int)Mesh.ArrayType.Custom0] = _rest.ToArray();
            a[(int)Mesh.ArrayType.Index] = _i.ToArray();
            if (_b.Count > 0) { a[(int)Mesh.ArrayType.Bones] = _b.ToArray(); a[(int)Mesh.ArrayType.Weights] = _w.ToArray(); }
            var m = new ArrayMesh();
            m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a, null, null,
                (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift));
            return m;
        }
    }
}

/// <summary>One model file, converted to metres and radians.</summary>
public sealed class ModelData
{
    public readonly record struct Bone(string Name, int Parent, Vector3 Pivot, Vector3 Scale);
    public readonly record struct BoxPart(int Bone, Vector3 At, Vector3 Size, int Colour, int Group);
    public readonly record struct Swatch(string Name, Color Colour, bool Glow);
    public readonly record struct SocketPoint(int Bone, Vector3 At, Vector3 Rotation);

    public required string Id { get; init; }
    public required string Rig { get; init; }
    public required float Unit { get; init; }
    public required bool Grid { get; init; }
    public required Bone[] Bones { get; init; }
    public required BoxPart[] Boxes { get; init; }
    public required Swatch[] Palette { get; init; }
    public required string[] Groups { get; init; }
    public required IReadOnlyDictionary<string, SocketPoint> Sockets { get; init; }
    public required string? Blink { get; init; }
    public required string[] Upper { get; init; }
    public required string[] Drag { get; init; }

    Color[]? _chips;
    /// <summary>Eight colours, shared out by how much of the model each one covers.</summary>
    public Color[] Chips => _chips ??= MakeChips();
    Color[] MakeChips()
    {
        var skin = new float[Palette.Length]; foreach (var b in Boxes) skin[b.Colour] += b.Size.X * b.Size.Y + b.Size.Y * b.Size.Z + b.Size.Z * b.Size.X;
        var chips = new Color[8];
        for (int i = 0; i < chips.Length; i++) { int most = Array.IndexOf(skin, skin.Max()); chips[i] = Palette[most].Colour; skin[most] *= .5f; }
        return chips;
    }

    public static ModelData Load(string id)
    {
        using var doc = JsonDocument.Parse(ReadText($"res://models/{id}.json") ?? throw new InvalidOperationException($"no model called '{id}'"));
        var r = doc.RootElement;
        if (r.GetProperty("format").GetInt32() != 1) throw new InvalidOperationException($"{id}: unknown model format");
        float unit = r.GetProperty("unit").GetSingle();
        string[] Names(string key) => [.. r.GetProperty(key).EnumerateArray().Select(x => x.GetString()!)];
        return new ModelData
        {
            Id = id, Rig = r.GetProperty("rig").GetString()!, Unit = unit, Grid = r.GetProperty("grid").GetBoolean(),
            Bones = [.. r.GetProperty("bones").EnumerateArray().Select(b => new Bone(b.GetProperty("name").GetString()!, b.GetProperty("parent").GetInt32(),
                Vec(b.GetProperty("pivot")) * unit, b.TryGetProperty("scale", out var s) ? Vec(s) : Vector3.One))],
            Boxes = [.. r.GetProperty("boxes").EnumerateArray().Select(b => new BoxPart(b[0].GetInt32(), Vec(b, 1) * unit, Vec(b, 4) * unit, b[7].GetInt32(), b[8].GetInt32()))],
            Palette = [.. r.GetProperty("palette").EnumerateArray().Select(p => new Swatch(p.GetProperty("name").GetString()!, new Color(p.GetProperty("colour").GetString()!), p.GetProperty("glow").GetBoolean()))],
            Groups = Names("groups"), Upper = Names("upper"), Drag = Names("drag"), Blink = r.GetProperty("blink").GetString(),
            Sockets = r.GetProperty("sockets").EnumerateObject().ToDictionary(s => s.Name, s => new SocketPoint(s.Value.GetProperty("bone").GetInt32(),
                Vec(s.Value.GetProperty("at")) * unit, Vec(s.Value.GetProperty("rot")) * (Mathf.Pi / 180))),
        };
    }

    internal static Vector3 Vec(JsonElement e, int from = 0) => new(e[from].GetSingle(), e[from + 1].GetSingle(), e[from + 2].GetSingle());
    internal static string? ReadText(string path) => FileAccess.FileExists(path) ? FileAccess.GetFileAsString(path) : null;
}
