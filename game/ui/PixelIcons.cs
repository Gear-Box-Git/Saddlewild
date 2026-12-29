using System.Collections.Generic;
using Godot;

namespace Saddlewild.Game.Ui;

/// <summary>Small pixel pictures, drawn here as text. A dot is empty; each letter is a colour.</summary>
public static class PixelIcons
{
    static readonly Dictionary<char, Color> Ink = new()
    {
        ['w'] = new("ffffff"), ['g'] = new("ffce4a"), ['b'] = new("5b7be6"), ['n'] = new("a8713f"), ['o'] = new("f47a54"), ['r'] = new("ff6b6b"), ['k'] = new("231c45"), ['t'] = new("80e5da"),
        ['s'] = new("b9b4c9"), ['d'] = new("6f6a86"), ['e'] = new("6cc04a"), ['f'] = new("3f8f3a"), ['y'] = new("fff0a0"), ['c'] = new("f3e4b8"), ['m'] = new("7a2f3e"), ['v'] = new("8f9be8"),
    };
    static readonly Dictionary<string, string[]> Art = new()
    {
        ["mace"] = ["..........g.g", "........wwww.", ".......gwssw.", "........wsswg", "........wwww.", ".......n.g...", "......nn.....", ".....nn......", "....nn.......", "...nn........", "..nn.........", ".gg..........", ".g..........."],
        ["brace"] = [".............", ".bbbbb.bbbbb.", ".bvvvvbvvvvb.", ".bvvggggvvvb.", ".bvvvggvvvvb.", ".bvggggggvvb.", ".bvvvggvvvvb.", ".bvvvggvvvb..", "..bvvggvvvb..", "..bvvvvvvb...", "...bbvvbb....", ".....bb......", "............."],
        ["whirl"] = ["....wwwww....", "..ww.....ww..", ".w.........w.", ".w...ggg.....", "w...g...g....", "w..g..n..g..w", "w..g.nnn.g..w", "w..g..n..g..w", "....g...g...w", ".....ggg...w.", ".w.........w.", "..ww.....ww..", "....wwwww...."],
        ["quake"] = [".....ggg.....", ".....ggg.....", ".....ggg.....", "...ggggggg...", "....ggggg....", ".....ggg.....", "......g......", ".w....g....w.", "..w.......w..", ".............", "wwwww.w.wwwww", "..ww..w..ww..", "............."],
        ["rally"] = ["......g......", ".....ggg.....", "....ggggg....", "....gyggg....", "...ggyggg....", "...gyggggg...", "...gyggggg...", "..ggyggggggg.", "..ggggggggg..", ".............", ".w...nn....w.", "w.w..nn...w.w", "............."],
        ["bow"] = ["......nnnn...", ".....n...sn..", "....n...s..n.", "...n...s....n", "...n..s......", "..n..s.......", ".wwwswwwwwwo.", "..n..s.......", "...n..s......", "...n...s....n", "....n...s..n.", ".....n...sn..", "......nnnn..."],
        ["staff"] = ["........ttt..", ".......twwvt.", ".......twvvt.", ".......tvvvt.", "......n.ttt..", ".....nn......", "....gn.......", "....nn.......", "...nn........", "..nn.........", "..n..........", ".nn..........", ".n..........."],
        ["blades"] = ["w...........w", "ww.........ww", ".sw.......ws.", "..sw.....ws..", "...sw...ws...", "....sw.ws....", ".....sws.....", "....ws.sw....", "..ggs...sgg..", "...gg...gg...", "..n.g...g.n..", ".nn.......nn.", "............."],
        ["backspring"] = ["....ee.......", "...eeee......", "...ecce......", "....cc...w...", "...eeee..ww..", "..e.ee.e.www.", "....ee....ww.", "...e..ee..w..", "..e.....e....", "..w..........", ".ww.wwwwwww..", "..w..........", "............."],
        ["pinning_shot"] = ["......o......", "......o......", "......w......", "......w......", "......w......", "......w......", "....w.w.w....", ".....www.....", "......w......", ".eee..w..eee.", "..eeeeweeee..", "....eeeee....", "............."],
        ["split_volley"] = ["w.....w.....w", "ww...www...ww", ".w....w....w.", "..w...w...w..", "..w...w...w..", "...w..w..w...", "...w..w..w...", "....w.w.w....", "....w.w.w....", ".....www.....", "......w......", ".....ooo.....", "............."],
        ["hawkeye"] = [".............", "....ggggg....", "..ggwwwwwgg..", ".gwwwkkkwwwg.", "gwwwkgggkwwwg", "gwwwkgkgkwwwg", "gwwwkgggkwwwg", ".gwwwkkkwwwg.", "..ggwwwwwgg..", "....ggggg....", "..g...g...g..", ".g....g....g.", "............."],
        ["thunderstep"] = [".......gg....", "......gg.....", ".....gg......", "....ggggg....", "......gg.....", ".....gg...v..", "....gg...vvv.", "....g.....v..", ".............", ".vv.vv.vv.ww.", "........wwwww", ".vv.vv.vv.ww.", "............."],
        ["arc"] = ["w............", "ww...........", ".ttt......w..", "...tt....www.", "....tt..tt.w.", ".....tttt....", "......t......", ".....tt......", "....tt..w....", "...tt..www...", "..tt.tttw....", "..www........", "...w........."],
        ["downburst"] = ["...ddddd.....", "..dssssdddd..", ".dssssssssdd.", ".ddddddddddd.", "...g...g.....", "..gg..gg..g..", "..ggg.ggg.gg.", "...g...g..g..", "..g...g..g...", ".............", "w..wwwwwww..w", ".ww.......ww.", "............."],
        ["mending_rain"] = ["....ssss.....", "..sswwwwss...", ".swwwwwwwws..", ".sssssssssss.", "..t...t...t..", "..t...t...t..", ".....e.......", "t...eee...t..", "t....e....t..", "...t...t.....", "...t...t.....", ".eeeeeeeeeee.", "............."],
        ["smoke_fold"] = [".............", "....sss......", "..ssddsss....", ".sddddddss...", ".sddkkkddds..", "..dkwkwkdds..", "..dkkkkkddss.", ".sdddkddddds.", ".sdddddddddd.", "..ssddddsss..", "....sss..ss..", ".............", "............."],
        ["slipcut"] = ["...........w.", "..........ww.", ".........ww..", "r.......ww...", ".rr....ww....", "...rr.ww.....", ".....ww......", "....ww.rr....", "...ww....rr..", "..gg.......r.", ".gg..........", "n.g..........", "............."],
        ["fan_of_knives"] = ["......w......", ".w....w....w.", "..w...w...w..", "...w..s..w...", "....s.g.s....", ".....g.g.....", "wwwsg.r.gswww", ".....g.g.....", "....s.g.s....", "...w..s..w...", "..w...w...w..", ".w....w....w.", "......w......"],
        ["finish"] = ["....wwwww....", "...wwwwwww...", "..wwwwwwwww..", "..wkkwwwkkw..", "..wkkwwwkkw..", "..wwwwkwwww..", "...wwwwwww...", "....w.w.w....", "r...........r", ".rr.......rr.", "...rrr.rrr...", ".....rrr.....", "............."],
        ["charge"] = ["......o......", ".....oo......", "....ooo..o...", "...ooooo.oo..", "...ooggooooo.", "..ooggggoooo.", "..oggyygggoo.", "..oggyyyggoo.", "..ogyywyygoo.", "...oyywwygo..", "...ooywwyo...", ".....oooo....", "............."],
        ["leap"] = ["....nnnn.....", "....nnnn.....", "....nnnn.....", "....nnnn.....", "....nnnnn....", "....nnnnnnn..", "...nnnnnnnnn.", "...ggggggggg.", ".............", ".w..ww..ww..w", "..w..w..w..w.", ".............", "............."],
        ["dodge"] = [".............", ".......ww....", ".......www...", "wwwwww.wwww..", ".......wwwww.", "..wwww.wwwwww", ".......wwwww.", "wwwwww.wwww..", ".......www...", ".......ww....", ".............", ".............", "............."],
        ["potion"] = [".....nnn.....", ".....nnn.....", "....wwwww....", ".....w.w.....", ".....w.w.....", "....ww.ww....", "...ww...ww...", "..wrrrrrrrw..", "..wryrrrrrw..", "..wrrrrrrrw..", "..wrrrrrrrw..", "...wwwwwww...", "............."],
        ["emberjack"] = ["..mm.....mm..", "..oo.....oo..", ".oooo...oooo.", ".ooooooooooo.", ".ooooooooooo.", ".okkooooookk.", ".okkooooookk.", ".ooooooooooo.", ".wwwwkkkwwww.", "..wwwwkwwww..", "..wwwwwwwww..", "...wwwwwww...", "............."],
        ["cragram"] = [".ccc.....ccc.", "cc.cc...cc.cc", "c...sssss...c", "cc.sssssss.cc", ".ccssssssscc.", "...skssskss..", "...skssskss..", "...sssssss...", "...nnnnnnn...", "...nnkkknn...", "....nnnnn....", ".....nnn.....", "............."],
        ["pondback"] = [".............", "....eeeee....", "...eefeeee...", "..eeeeefeee..", ".efeeeeeeeet.", ".eeeefeeefett", ".eeeeeeeeeett", "ccccccccccctt", ".ccccccccc...", "..tt....tt...", "..tt....tt...", ".............", "............."],
        ["hushwing"] = [".b.........b.", ".bb.......bb.", ".bbbbbbbbbbb.", ".bwwwbbbwwwb.", ".bwkwwbwwkwb.", ".bwwwwgwwwwb.", ".bbwwgggwwbb.", ".bbbbwgwbbbb.", "..bbwwwwwbb..", "..bbbwwwbbb..", "...bbbbbbb...", "....g...g....", "............."],
    };
    static readonly Dictionary<string, Texture2D> Made = [];
    public static Texture2D Get(string name)
    {
        if (Made.TryGetValue(name, out var t)) return t;
        var rows = Art[name]; var im = Image.CreateEmpty(13, 13, false, Image.Format.Rgba8);
        for (int y = 0; y < rows.Length; y++) for (int x = 0; x < rows[y].Length && x < 13; x++) if (rows[y][x] != '.') im.SetPixel(x, y, Ink[rows[y][x]]);
        return Made[name] = ImageTexture.CreateFromImage(im);
    }
}
