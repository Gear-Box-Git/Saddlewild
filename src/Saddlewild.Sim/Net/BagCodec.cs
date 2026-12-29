using Saddlewild.Sim.Core;
using Saddlewild.Sim.Items;
namespace Saddlewild.Sim.Net;

/// <summary>A player's whole inventory, sent when it changes. The chest can be large, so it is left out while it stays the same.</summary>
static class BagCodec
{
    const int Most = 65535;

    public static void Write(WireWriter w, Inventory i, bool chest)
    {
        List(w, i.Bag); w.U8((byte)i.Equipped.Count); foreach (var (slot, uid) in i.Equipped) { w.Text(slot); Uid(w, uid); }
        w.Bool(chest); if (chest) List(w, i.Chest);
    }
    public static void Read(ref WireReader r, Inventory into)
    {
        var bag = List(ref r); int n = r.U8(); var worn = new List<KeyValuePair<string, Guid>>(); for (int i = 0; i < n; i++) worn.Add(new(r.Text(), Uid(ref r)));
        into.Load(bag, worn, r.Bool() ? List(ref r) : into.Chest);
    }

    public static void Look(WireWriter w, WeaponLook? look) { w.Text(look?.Weapon.Value ?? ""); if (look is not null) Cubes(w, look.Cubes); }
    public static WeaponLook? Look(ref WireReader r) { string id = r.Text(); return id == "" ? null : new(new(id), Cubes(ref r)); }

    static void List(WireWriter w, IReadOnlyList<ItemInstance> list)
    {
        w.Var((ulong)list.Count);
        foreach (var i in list)
        {
            Uid(w, i.Uid); w.Text(i.Def.Value); w.U8((byte)i.Level); w.U8((byte)i.Rarity); w.Var((ulong)i.Count); Cubes(w, i.Cubes);
            w.U8((byte)(i.Traits?.Count ?? 0)); foreach (var t in i.Traits ?? []) w.U8((byte)t);
        }
    }
    static List<ItemInstance> List(ref WireReader r)
    {
        int n = r.Count(Most); var list = new List<ItemInstance>();
        for (int i = 0; i < n; i++)
        {
            var uid = Uid(ref r); var def = new ContentId(r.Text()); int level = r.U8(); var rarity = One<Rarity>(ref r); int count = r.Int(); var cubes = Cubes(ref r);
            var traits = new ItemTrait[r.U8()]; for (int k = 0; k < traits.Length; k++) traits[k] = One<ItemTrait>(ref r); list.Add(new(uid, def, level, rarity, count, cubes, traits));
        }
        return list;
    }
    static void Cubes(WireWriter w, IReadOnlyList<WeaponCube> cubes) { w.U8((byte)cubes.Count); foreach (var c in cubes) { w.I8(c.X); w.I8(c.Y); w.I8(c.Z); w.U8((byte)c.Material); } }
    static WeaponCube[] Cubes(ref WireReader r)
    {
        int n = r.U8(); if (n > Progression.Formulas.MaxWeaponCubes) throw new WireException("too many cubes");
        var cubes = new WeaponCube[n]; for (int i = 0; i < n; i++) cubes[i] = new(r.I8(), r.I8(), r.I8(), One<CubeMaterial>(ref r)); return cubes;
    }
    static T One<T>(ref WireReader r) where T : struct, Enum { var v = (T)Enum.ToObject(typeof(T), r.U8()); return Enum.IsDefined(v) ? v : throw new WireException("unknown value"); }
    static void Uid(WireWriter w, Guid v) { Span<byte> b = stackalloc byte[16]; v.TryWriteBytes(b); w.Raw(b); }
    static Guid Uid(ref WireReader r) { Span<byte> b = stackalloc byte[16]; for (int i = 0; i < 16; i++) b[i] = r.U8(); return new(b); }
}
