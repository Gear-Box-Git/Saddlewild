using System;
using System.Collections.Generic;
using Godot;

namespace Saddlewild.Game.Ui;

/// <summary>Small pixel pictures, drawn here as text. A dot is empty; each letter is a colour.</summary>
public static class PixelIcons
{
    static readonly Dictionary<char, Color> Ink = new()
    {
        ['w'] = new("ffffff"), ['g'] = new("ffce4a"), ['b'] = new("5b7be6"), ['n'] = new("a8713f"), ['o'] = new("f47a54"), ['r'] = new("ff6b6b"), ['k'] = new("231c45"), ['t'] = new("80e5da"),
        ['s'] = new("b9b4c9"), ['d'] = new("6f6a86"), ['e'] = new("6cc04a"), ['f'] = new("3f8f3a"), ['y'] = new("fff0a0"), ['c'] = new("f3e4b8"), ['m'] = new("7a2f3e"), ['v'] = new("8f9be8"), ['x'] = new("b9f3ff"), ['h'] = new("6fe0f2"), ['z'] = new("ffb98a"), ['q'] = new("8a5a30"),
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
        ["shell_wall"] = [".............", ".....eee.....", "...eeeeeee...", "..eetteteee..", ".eettteettee.", ".etteeeettee.", ".eeeettteeee.", ".etteettette.", "..tteeeeette.", "..eeettteee..", "...eetttee...", ".....eee.....", "............."],
        ["charge"] = ["......o......", ".....oo......", "....ooo..o...", "...ooooo.oo..", "...ooggooooo.", "..ooggggoooo.", "..oggyygggoo.", "..oggyyyggoo.", "..ogyywyygoo.", "...oyywwygo..", "...ooywwyo...", ".....oooo....", "............."],
        ["talon_drop"] = ["bb.........bb", "bbb.......bbb", ".bbb.....bbb.", "..bbb.b.bbb..", "...bbbbbbb...", "....bbbbb....", ".....bbb.....", "...gg.g.gg...", "..gg..g..gg..", "..g..gg...g..", "..w...w...w..", ".............", ".w..ww.ww..w."],
        ["leap"] = ["....nnnn.....", "....nnnn.....", "....nnnn.....", "....nnnn.....", "....nnnnn....", "....nnnnnnn..", "...nnnnnnnnn.", "...ggggggggg.", ".............", ".w..ww..ww..w", "..w..w..w..w.", ".............", "............."],
        ["dodge"] = [".............", ".......ww....", ".......www...", "wwwwww.wwww..", ".......wwwww.", "..wwww.wwwwww", ".......wwwww.", "wwwwww.wwww..", ".......www...", ".......ww....", ".............", ".............", "............."],
        ["tick"] = [".............", "...........e.", "..........eee", ".........eee.", "........eee..", ".e.....eee...", "eee...eee....", ".eee.eee.....", "..eeeee......", "...eee.......", "....e........", ".............", "............."],
        ["empty"] = [".............", ".sssssssssss.", ".s.........s.", ".s.........s.", ".s.........s.", ".s.........s.", ".s.........s.", ".s.........s.", ".s.........s.", ".s.........s.", ".s.........s.", ".sssssssssss.", "............."],
        ["medal"] = [".rr.......bb.", ".rrr.....bbb.", "..rrr...bbb..", "...rrr.bbb...", "....rrrbb....", "....ggggg....", "...ggyyygg...", "..ggyygyygg..", "..ggygggygg..", "..ggyygyygg..", "...ggyyygg...", "....ggggg....", "............."],
        ["bell"] = [".............", "......n......", ".....ggg.....", "....ggggg....", "...gyggggg...", "...gyggggg...", "...gyggggg...", "...gyggggg...", "..ggyggggggg.", "..ggggggggg..", ".............", "......n......", "............."],
        ["scroll"] = [".............", "..ccccccccc..", ".cccccccccnn.", "..cdddddcn...", "..cccccccc...", "..cddddccc...", "..cccccccc...", "..cdddddcc...", "..cccccccc...", "..cdddcccc...", ".nccccccccc..", ".nnccccccccc.", "............."],
        ["skysteel"] = [".............", ".............", "...xxxxxxx...", "..xxxxxxxxx..", "..xxxxxxxxx..", "..hhhhhhhhh..", "..hhhhhhhhh..", "..hhhhhhhhh..", "..hhhhhhhhh..", "..hhhhhhhhh..", "..ddddddddd..", "...ddddddd...", "............."],
        ["copper"] = [".............", ".............", "...zzzzzzz...", "..zzzzzzzzz..", "..zzzzzzzzz..", "..ooooooooo..", "..ooooooooo..", "..ooooooooo..", "..ooooooooo..", "..ooooooooo..", "..ddddddddd..", "...ddddddd...", "............."],
        ["oak"] = [".............", ".............", "...nnnnnnn...", "..nnnnnnnnn..", "..nnnnnnnnn..", "..qqqqqqqqq..", "..qqqqqqqqq..", "..qqqqqqqqq..", "..qqqqqqqqq..", "..qqqqqqqqq..", "..kkkkkkkkk..", "...kkkkkkk...", "............."],
        ["saddle_gold"] = [".............", ".............", "...yyyyyyy...", "..yyyyyyyyy..", "..yyyyyyyyy..", "..ggggggggg..", "..ggggggggg..", "..ggggggggg..", "..ggggggggg..", "..ggggggggg..", "..nnnnnnnnn..", "...nnnnnnn...", "............."],
        ["sword"] = ["...........ww", "..........wws", ".........wws.", "........wws..", ".......wws...", "......wws....", ".....wws.....", ".g..wws......", ".gggws.......", "..ggg........", ".nngggg......", "nnn...g......", "nn..........."],
        ["bow"] = ["...nnnn......", "......nnn....", ".s......nn...", "..s......nn..", "...s......n..", "....s.....nn.", ".gggggggggggw", "....s.....nn.", "...s......n..", "..s......nn..", ".s......nn...", "......nnn....", "...nnnn......"],
        ["staff"] = [".........tt..", "........tttt.", "........twwt.", "........tttt.", ".......n.tt..", "......nn.....", ".....nn......", "....nn.......", "...nn........", "..nn.........", ".nn..........", "nn...........", "............."],
        ["blades"] = ["w...........w", "ww.........ww", ".ww.......ww.", "..ww.....ww..", "...ww...ww...", "....ww.ww....", ".....www.....", "....ww.ww....", ".g.ww...ww.g.", "..gg.....gg..", "..ngg...ggn..", ".nn.......nn.", "nn.........nn"],
        ["shield"] = [".............", ".ggggggggggg.", ".gbbbbbbbbbg.", ".gbbbbgbbbbg.", ".gbbbgggbbbg.", ".gbbbgggbbbg.", ".gbbgggggbbg.", ".gbbbbbbbbbg.", "..gbbbgbbbg..", "..gbbbbbbbg..", "...ggbbbgg...", ".....ggg.....", "............."],
        ["quiver"] = [".w..w..w.....", "www.w.www....", ".w.www.w.....", ".n..w..n.....", ".gggggggg....", ".nnnnnnnn....", ".nnnnnnnn....", "..nngnnnn....", "..nnnnnnn....", "..nngnnnn....", "...nnnnn.....", "...ggggg.....", "............."],
        ["chime"] = [".............", ".nnnnnnnnnnn.", "..d..d..d..d.", "..t..t..t..t.", "..t..t..t..t.", "..t..t..t..t.", "..t..t..t..t.", "..t..t..t....", "..t..t.......", "..t..........", ".............", ".............", "............."],
        ["belt"] = [".............", ".............", ".............", ".nnnnnnnnnnn.", ".nnngggggnnn.", ".nnng...gnnn.", ".nnngggggnnn.", ".nnnnnnnnnnn.", "..ww..w..ww..", "..ww..w..ww..", "..w...w...w..", ".............", "............."],
        ["cap"] = [".............", ".............", "....nnnnn....", "...nnnnnnn...", "..nnnnnnnnn..", "..nnnnnnnnn..", "..ggggggggg..", "..nnnnnnnnnnn", "......nnnnnnn", ".............", ".............", ".............", "............."],
        ["hood"] = [".............", "....eeeee....", "...eeeeeee...", "..eeeeeeeee..", "..eefffffee..", "..efkkkkkfe..", "..efkkkkkfe..", "..efkkkkkfe..", "..eefkkkfee..", "..eeefffeee..", "...eeeeeee...", ".............", "............."],
        ["helm"] = ["......g......", ".....ggg.....", "....sssss....", "...sswssss...", "..sswssssss..", "..sssssssss..", "..ggggggggg..", "..skkksskks..", "..skkksskks..", "..sssssssss..", "..sss...sss..", ".............", "............."],
        ["coat"] = [".............", "..ooo...ooo..", ".ooooogooooo.", ".oooooooooom.", ".o.ooogooo.o.", ".o.ooooooo.o.", ".o.ooogooo.o.", ".o.ooooooo.o.", "...ggggggg...", "...ooogooo...", "...ooo.ooo...", "...oo...oo...", "............."],
        ["vest"] = [".............", "...cc...cc...", "..cccc.cccc..", "..ccccccccc..", "..cncncncnc..", "..ccccccccc..", "..ncncncncn..", "..ccccccccc..", "..cncncncnc..", "..ccccccccc..", "...ccccccc...", ".............", "............."],
        ["mail"] = [".............", "..sss...sss..", ".sssssssssss.", ".sdsdsdsdsds.", ".s.dsdsdsd.s.", ".s.sdsdsds.s.", "...dsdsdsd...", "...sdsdsds...", "...ggggggg...", "...dsdsdsd...", "...sdsdsds...", ".............", "............."],
        ["clover"] = [".............", "....ee.ee....", "...eeeeeee...", "...eefefee...", ".eeeeeeeeeee.", ".eeffeeeffee.", ".eeeee.eeeee.", "..eee.f.eee..", "......f......", ".....ff......", ".....f.......", ".............", "............."],
        ["tooth"] = [".............", "..nnnnnnnnn..", ".n.........n.", ".n.........n.", "..n.......n..", "...nngggnn...", "....wwwwc....", "....wwwwc....", "....wwwc.....", ".....wwc.....", ".....wc......", "......c......", "............."],
        ["scrap"] = [".............", ".............", "......sss....", ".....sswss...", ".ooo.sdsds...", ".ozo..sss....", ".ooo.........", "....dd..sss..", "..dddsssswss.", ".ddsdd.ssdds.", "..ddd...sss..", ".............", "............."],
        ["ember_pepper"] = [".......ff....", "......ff.....", ".....eee.....", "....rrrrr....", "....rzrrr....", "....rzrrr....", "....rzrrr....", ".....rrrr....", ".....rrr.....", "......rrr....", ".......rr....", "........r....", "............."],
        ["frost_moss"] = [".............", ".............", ".....x.......", "...xxxx.x....", "..xxwxxxxx...", ".xxxxxxwxxx..", ".xhxxxxxxhx..", "hhxxhxxxhhxh.", ".hhhhhhhhhh..", "..dddddddd...", ".............", ".............", "............."],
        ["lantern_lily"] = [".............", "......y......", "...y.yyy.y...", "...yyygyyy...", "...yygggyy...", "....ygggy....", ".....yyy.....", "......f......", "...f..f..f...", "....f.f.f....", ".....fff.....", "......f......", "............."],
        ["moonmoth"] = [".............", ".vv.......vv.", ".vvvv.d.vvvv.", ".vwvvvdvvvwv.", ".vvvvvdvvvvv.", "..vvvvdvvvv..", "....vvdvv....", "...vvvdvvv...", "..vvwv.vwvv..", "..vvv...vvv..", "...v.....v...", ".............", "............."],
        ["unknown"] = [".............", "...wwwwwww...", "..ww.....ww..", "..ww.....ww..", ".........ww..", "........ww...", "......www....", "......ww.....", "......ww.....", ".............", "......ww.....", "......ww.....", "............."],
        ["bulwark"] = ["..g.......g..", ".ggggggggggg.", ".gbbbbwbbbbg.", "ggbbbwwwbbbgg", ".gbbwwgwwbbg.", ".gbwwgggwwbg.", "ggbbwwgwwbbgg", ".gbbbwwwbbbg.", "..gbbbwbbbg..", "..ggbbbbbgg..", "...ggbbbgg...", ".....ggg.....", "......g......"],
        ["rockbreaker"] = ["....nn.......", "...nnn.......", "..sssss......", ".swwssss.....", ".sssssss.....", "..sssss..o...", ".......oo....", "dddddoddddddd", "sssdooodsssss", "ssddokodddsss", "sdddookooddss", "dddddokkodddd", "ddddddokodddd"],
        ["longshot"] = [".....rrr.....", "...rrwwwrr...", "..rwwrrrwwr..", ".rwwrwwwrwwr.", ".rwrwwrwwrwr.", "rrwrwrrrwrwrr", ".rwrwwrnwrwr.", ".rwwrwwnnwwr.", "..rwwrrrnnr..", "...rrwwwrnn..", ".....rrr..nn.", "...........ww", "...........w."],
        ["harrier"] = [".............", "......nnn....", "....nnnqnnn..", "...nnqqqqnnn.", "..cnnqqnnnnnn", "gkcnnnnnnn.nn", "ggccnnnnn...n", "..ccccnn.....", "...cccnnn....", "....cc.nnn...", "ww.....nnnn..", "..www...nnn..", "wwww......n.."],
        ["thunderhead"] = ["....ssss.....", "..sswwwwss...", ".swwwwwwwwss.", "swwwwwwwwwwws", "sssssssssssss", "..yy.....yy..", ".yy.....yy...", ".yyyy...yyyy.", "...yy.....yy.", "..yy.....yy..", ".yy.....yy...", ".y......y....", "............."],
        ["rainkeeper"] = ["......s......", "...sssssss...", "..swwwwwwws..", ".swwwwwwwwws.", ".sssssssssss.", "..t..t..t..t.", ".t..t..t..t..", "....rr.rr....", "...rrrrrrr...", "...rwrrrrr...", "....rrrrr....", ".....rrr.....", "......r......"],
        ["shade"] = [".....ddd.....", "...ddkkkdd...", "..dkkkkkkkd..", "..dkkkkkkkd..", ".dkkwwkwwkkd.", ".dkkwwkwwkkd.", ".dkkkkkkkkkd.", ".dkkkkkkkkkd.", ".dkkkkkkkkkd.", ".dkkkkkkkkkd.", ".dkkdkkkdkkd.", ".dkd.dkd.dkd.", "..d...d...d.."],
        ["dancer"] = ["w....rrr....w", "ww...rrr...ww", ".ww..ccc..ww.", "..ww.ccc.ww..", "...nn.r.nn...", "....rrrrr....", ".....rrr.....", ".....rrr.....", "....rrrrr....", "...rr...rr...", "..rr.....rr..", ".kk.......kk.", "............."],
        ["climbing"] = [".............", "......w......", ".....www.....", ".....www.....", "....wwwww....", "....swwss....", "...sssssss...", "...sssssss...", "..ssssssdss..", "..sssssddss..", ".sssssssddss.", ".sssssssssss.", "............."],
        ["gliding"] = [".............", "ww...........", "wwww.........", "bwwwww....ww.", "bwwwwwwwwwww.", "bbwwwwwwwww..", ".bbwwwwwww...", "..bbbwwwww...", "....bbbww....", "......bb.....", ".............", ".............", "............."],
        ["swimming"] = [".............", "...tt....tt..", "..t..t..t..t.", "tt....tt....t", ".............", ".............", "...tt....tt..", "..t..t..t..t.", "tt....tt....t", ".............", "...tt....tt..", "..t..t..t..t.", "tt....tt....t"],
        ["foraging"] = [".............", ".........ee..", ".......eeee..", "......eefee..", "..ee..eefe...", ".eeee.efe....", ".eefe.f......", "..eeff.......", "....ff.......", "....rrr......", "...rryrr.....", "...rrrrr.....", "....rrr......"],
        ["bond"] = [".............", "..rrr...rrr..", ".rrrrr.rrrrr.", ".ryyrrrrrrrr.", ".ryrrrrrrrrr.", ".rrrrrrrrrrr.", "..rrrrrrrrr..", "...rrrrrrr...", "....rrrrr....", ".....rrr.....", "......r......", ".............", "............."],
        ["saddle_strike"] = ["..........www", ".........wwww", "........wwww.", ".......wwww..", "......wwww...", ".....wwww....", ".gg.wwww.....", "..ggwww......", "...ggw.......", "..ngggg......", ".nn...gg.....", "nn...........", "............."],
        ["leap_off"] = ["....nnnn.....", "....nnnn.....", "....nnnn.....", "....nnnn.....", "....nnnnn....", "....nnnnnnn..", "...nnnnnnnnn.", "...ggggggggg.", ".............", ".w..ww..ww..w", "..w..w..w..w.", ".............", "............."],
        ["whistle"] = [".............", "..........t..", ".......t...t.", "........t..t.", ".ggggg..t..t.", "ggggggggt..t.", "gg.gggggg..t.", "gg..gg...t...", "gggggg....t..", ".gggg........", ".............", ".............", "............."],
        ["heart"] = [".............", ".............", "..rrr...rrr..", ".rrrrr.rrrrr.", ".rwrrrrrrrrr.", ".rwrrrrrrrrr.", ".rrrrrrrrrrr.", "..rrrrrrrrr..", "...rrrrrrr...", "....rrrrr....", ".....rrr.....", "......r......", "............."],
        ["heart_empty"] = [".............", ".............", "..ddd...ddd..", ".d...d.d...d.", ".d....d....d.", ".d.........d.", ".d.........d.", "..d.......d..", "...d.....d...", "....d...d....", ".....d.d.....", "......d......", "............."],
        ["saddle"] = [".............", "..........m..", ".n.......mm..", ".nn.....nnm..", ".nnnnnnnnnn..", ".mnnnnnnnnm..", "..mnnnnnnm...", "...mnnnnm....", "...mnnnm.....", "....nnn......", ".....m.......", "....ggg......", "....g.g......"],
        ["barding"] = [".............", "..bbbbbbbbb..", ".bvvvvvvvvvb.", ".bvvvgggvvvb.", ".bvvvgggvvvb.", ".bvvvvgvvvvb.", ".bvvvvvvvvvb.", ".bvvb...bvvb.", ".bvvb...bvvb.", ".bvvb...bvvb.", ".bbbb...bbbb.", ".gg.g...g.gg.", "............."],
        ["tack"] = [".............", ".............", "..nn.....oo..", "..nnn...ooo..", "..nnnnnnooo..", ".nnnnnnnnnnn.", ".nnnnnnnnnnn.", "..nnnnnnnnn..", "...mm...mm...", "...m.....m...", "...g.....g...", "..ggg...ggg..", "............."],
        ["tack.saddle.trail"] = ["..........g..", ".qq....oooo..", ".qqq...ozoo..", "..qnnnnoooo..", ".nnnnnnnnnn..", ".nnnnnnnnnn..", "..nnnnnnqqq..", "...nnnn.qgq..", "....qq..qqq..", "....qq.......", "....dd.......", "...d..d......", "...dddd......"],
        ["tack.saddle.racing"] = [".............", ".b.........b.", ".bb.......bbc", "..bbbbbbbbbcc", ".bbbbbbbbb.c.", ".bcbbbcbb..cc", "..cbbbcb....c", "..cbbbcb.....", "...bbbb......", "....vv.......", "....ww.......", "...w..w......", "...wwww......"],
        ["tack.saddle.war"] = ["..........mm.", "..........moo", "..........mm.", ".........sq..", "........mmsq.", ".m......mmsq.", ".mm....mmmsq.", ".mmmmmmmmmm..", "..mssmmmmm...", "..mssmmmm....", "....mm.......", "...s..s......", "...ssss......"],
        ["tack.saddle.bell"] = ["......ggggggg", "......g.t.t.g", "......g.t.t.g", "......gttttgg", ".n....g.....g", ".nn...g.....g", ".nnnnnnnnnnng", "..ngnnnnngn..", "..gnnnnnng...", "...nnnnn.....", "....nn.......", "...g..g......", "...gggg......"],
        ["tack.barding.quilt"] = [".............", "..bbbbbbbbb..", ".bvbvbvbvbvb.", ".bbvbvbvbvbb.", ".bvbvbvbvbvb.", ".bbvbvbvbvbb.", ".bvbvbvbvbvb.", ".bbvb...bvbb.", ".bvbb...bbvb.", ".bbvb...bvbb.", ".bbbb...bbbb.", ".c.c.....c.c.", "............."],
        ["tack.barding.copper"] = [".............", "..ooooooooo..", ".ogzzzzzzzgo.", ".ozzzzzzzzzo.", ".onnnnnnnnno.", ".ogzzzzzzzgo.", ".ozzzzzzzzzo.", ".onnn...nnno.", ".ogzz...zzgo.", ".ozzz...zzzo.", ".onnn...nnno.", ".oooo...oooo.", "............."],
        ["tack.barding.spiked"] = ["..w...w...w..", "..s...s...s..", ".ddddddddddd.", ".dvvvvvvvvvd.", "wsvvvvvvvvvsw", ".ddddddddddd.", ".dvvvvvvvvvd.", "wsvvv...vvvsw", ".dvvv...vvvd.", ".dddd...dddd.", ".dvvd...dvvd.", ".dddd...dddd.", "............."],
        ["tack.barding.bell"] = [".............", "..yyyyyyyyy..", ".ygggggggggy.", ".yggnnnnnggy.", ".yggnyyynggy.", ".yggnnynnggy.", ".ygggnnngggy.", ".yggg...gggy.", ".yggg...gggy.", ".yyyy...yyyy.", ".y.y.....y.y.", ".g.g.....g.g.", "............."],
        ["tack.bell.brass"] = [".............", "..mmmmmmmmm..", ".mm...m...mm.", ".m....m....m.", ".....ggg.....", "....gyggg....", "....gyggg....", "...gyggggg...", "...gyggggg...", "...gyggggg...", "..ggggggggg..", "......n......", "............."],
        ["tack.bell.hunting"] = [".............", "..mmmmmmmmm..", ".mm...m...mm.", ".m....m....m.", ".cc..ooo..cc.", ".cc..ozo..cc.", ".cc..ozo..cc.", "..c.oozoo.c..", "..c.oozoo.c..", "....oozoo....", "...ooooooo...", "......q......", "......q......"],
        ["tack.bell.silver"] = [".............", "mmmmmmmmmmmmm", ".m....m....m.", ".m....m....m.", ".s...sws...s.", "sws..sws..sws", "sws.sswss.sws", "ssssssssssssd", ".k..ssssd..k.", "....ssssd....", "...sssssss...", "......k......", "............."],
        ["tack.bell.first"] = ["y...mmmmm...y", ".y....m....y.", "....ttttt....", "...ttwtttt...", "r..twttttt..r", "rr.twttttt.rr", "r.ttwtttttt.r", "r.twttttttt.r", "rrtwtttttttrr", "r.yyyyyyyyy.r", "r.....y.....r", "..y.......y..", ".y.........y."],
        ["bell_cap"] = [".............", "....ooooo....", "..ooowwooo...", ".ooooowooooo.", ".owwoooooowo.", "ooowoooowwooo", "ooooooooowooo", ".zzzzzzzzzzz.", ".....ccc.....", ".....ccc.....", ".....cccc....", "...eeeeeeee..", "............."],
        ["duskberry"] = [".............", "......ff.....", "...ff.f.ff...", "...fefffef...", "....fefef....", "..bbb.f.bbb..", ".bvvbb.bvvbb.", ".bvbbb.bvbbb.", ".bbbbbbbbbbb.", "..bbbbvvbbb..", "....bbvbbb...", ".....bbbb....", "............."],
        ["wild_barley"] = ["......y......", ".y....g....y.", ".g...ggg...g.", "ggg..gyg..ggg", "gyg..ggg..gyg", "ggg..gyg..ggg", "gyg..ggg..gyg", ".gg...n...gg.", "..n...n...n..", "..nn..n..nn..", "...nn.n.nn...", "....nnnnn....", ".....nnn....."],
        ["redleaf"] = ["......r......", ".....rrr.....", ".....rzr.....", ".rr..rzr..rr.", ".rzr.rzr.rzr.", ".rrzrrzrrzrr.", "..rrzrzrzrr..", "...rrzzzrr...", "....rrzrr....", "......f......", "......f......", ".....ff......", "............."],
        ["bell_cap_stew"] = ["....w...w....", "...w...w.....", "....w...w....", ".............", "..oo.ggo.ee..", ".owoggooozeg.", "ddddddddddddd", ".dsddddddddd.", ".dsddddddddd.", ".dsddddddddd.", "..dddddddddd.", "...dddddddd..", "............."],
        ["redleaf_broth"] = ["....w...w....", "...w...w.....", "....w...w....", ".............", ".rrrerrrrrrr.", "wwwwwwwwwwwww", "wbwwwwwwwwwbw", ".wbbwbbwbbww.", ".wwwwwwwwwww.", "..wwwwwwwww..", "...sssssss...", ".............", "............."],
        ["duskberry_cake"] = [".............", ".....bb......", "....bvbb.....", "..bbbbbbbbb..", ".wwwwwwwwwww.", ".wbwwbwwbwww.", ".ccccccccccc.", ".gggggggggggg", ".bvbbbbvbbbb.", ".ccccccccccc.", ".nnnnnnnnnnn.", "wwwwwwwwwwwww", "............."],
        ["pepper_skewers"] = ["...........n.", ".........rr..", "........rror.", ".......crro..", "......ccc....", ".....cccy....", "....rrc......", "...roor......", "..ccrr.......", "..ccc........", ".ncy.........", "n............", "............."],
        ["riders_supper"] = [".............", "...ooo..bbb..", "..owooo.bvb..", "..zzzzz.bbb..", "...ccc.gggg..", ".rr.eegygygg.", ".rzreegggggg.", "nnnnnnnnnnnnn", "nqqqqqqqqqqqn", ".nnnnnnnnnnn.", "..n.......n..", ".............", "............."],
        ["craft"] = [".............", "...ddddddd...", "..dsssssssd..", "..dssssssdd..", "...ddddddd...", ".....nn......", ".....nn......", "..sssssssss..", "sssssssssssss", ".ddsssssssdd.", "...ddssdd....", "...ddssdd....", "..ddddddddd.."],
        ["potion"] = [".....nnn.....", ".....nnn.....", "....wwwww....", ".....w.w.....", ".....w.w.....", "....ww.ww....", "...ww...ww...", "..wrrrrrrrw..", "..wryrrrrrw..", "..wrrrrrrrw..", "..wrrrrrrrw..", "...wwwwwww...", "............."],
        ["emberjack"] = ["..mm.....mm..", "..oo.....oo..", ".oooo...oooo.", ".ooooooooooo.", ".ooooooooooo.", ".okkooooookk.", ".okkooooookk.", ".ooooooooooo.", ".wwwwkkkwwww.", "..wwwwkwwww..", "..wwwwwwwww..", "...wwwwwww...", "............."],
        ["headbutt"] = [".............", "....w........", "...www....w..", "..wwsww..w...", ".wws.sww.....", ".ws...sw..gg.", ".ws.w.sw.gyyg", ".ww.wwsw.gyyg", "..w..ssw..gg.", ".....sww.....", "...sww...w...", "..........w..", "............."],
        ["cragram"] = [".ccc.....ccc.", "cc.cc...cc.cc", "c...sssss...c", "cc.sssssss.cc", ".ccssssssscc.", "...skssskss..", "...skssskss..", "...sssssss...", "...nnnnnnn...", "...nnkkknn...", "....nnnnn....", ".....nnn.....", "............."],
        ["pondback"] = [".............", "....eeeee....", "...eefeeee...", "..eeeeefeee..", ".efeeeeeeeet.", ".eeeefeeefett", ".eeeeeeeeeett", "ccccccccccctt", ".ccccccccc...", "..tt....tt...", "..tt....tt...", ".............", "............."],
        ["map.town"] = [".............", "......o......", ".....ooo.....", "....ooooo....", "...ooooooo...", "..ooooooooo..", "...ccccccc...", "...cckccgc...", "...cckccgc...", "...cckcccc...", ".............", ".............", "............."],
        ["map.camp"] = [".............", "......w......", ".....www.....", ".....owo.....", "....oowoo....", "....owkwo....", "...oowkwoo...", "...owkkkwo...", "..oowkkkwoo..", "..owkkkkkwo..", ".............", ".............", "............."],
        ["map.dungeon"] = [".............", "...sssssss...", "..sssssssss..", "..ssdddddss..", "..sddkkkdds..", "..sdkkkkkds..", "..sdkkkkkds..", "..sdkktkkds..", "..sdkkkkkds..", "..sdkkkkkds..", ".sssssssssss.", ".............", "............."],
        ["map.wreck"] = ["......n......", "......nww....", "......nwww...", "......nwwww..", "......nwwww..", "......n......", "..n...n...n..", "..nnnnnnnnn..", "..nqnnqnnqn..", "...nnnnnnn...", ".bb.bbb.bbb..", "..bbb.bbb.bb.", "............."],
        ["map.ruin"] = [".............", "..ss.........", ".sssss.......", "..sds........", "..sds....ss..", "..sds...ssss.", "..sds....ds..", "..sds.ss.ds..", "..sds.sd.ds..", "..sds.sd.ds..", ".sssssssssss.", ".............", "............."],
        ["map.race"] = [".............", "..n..........", "..nwwkkwwkk..", "..nwwkkwwkk..", "..nkkwwkkww..", "..nkkwwkkww..", "..nwwkkwwkk..", "..nwwkkwwkk..", "..n..........", "..n..........", "..n..........", "..n..........", "............."],
        ["map.sight"] = [".............", "......g......", "......g......", ".....ggg.....", ".ggggggggggg.", "..ggggggggg..", "...ggggggg...", "...ggggggg...", "..ggggggggg..", "..ggg...ggg..", "..g.......g..", ".............", "............."],
        ["hushwing"] = [".b.........b.", ".bb.......bb.", ".bbbbbbbbbbb.", ".bwwwbbbwwwb.", ".bwkwwbwwkwb.", ".bwwwwgwwwwb.", ".bbwwgggwwbb.", ".bbbbwgwbbbb.", "..bbwwwwwbb..", "..bbbwwwbbb..", "...bbbbbbb...", "....g...g....", "............."],
    };
    static readonly Dictionary<string, Texture2D> Made = [];
    /// <summary>The picture for a content id, such as "skill.whirl" or "cube.copper"; a question mark until one is drawn.</summary>
    /// <summary>The picture for an id such as weapon.mace.third, gear.head.cap or potion.red.</summary>
    public static string For(string id) { var p = id.Split('.'); foreach (string name in new[] { id, p[Math.Min(1, p.Length - 1)], p[^1], p[0] }) if (Art.ContainsKey(name)) return name; return "unknown"; }
    /// <summary>The letters of each mount's picture that take a colour of its coat.</summary>
    static readonly Dictionary<string, (char Ink, string Colour)[]> Coats = new()
    {
        ["emberjack"] = [('o', "coat"), ('m', "ear"), ('w', "cream")], ["cragram"] = [('s', "face"), ('c', "horn"), ('n', "muzzle")],
        ["pondback"] = [('e', "shell_mid"), ('f', "shell_dark"), ('c', "rim"), ('t', "skin")], ["hushwing"] = [('b', "coat"), ('w', "cream"), ('g', "beak")],
    };
    /// <summary>A mount's face in the colours of its breed.</summary>
    public static string Of(Saddlewild.Sim.Mounts.MountKind kind, int breed)
    {
        string plain = kind.ToString().ToLowerInvariant(), name = $"{plain}.{breed}"; if (Made.ContainsKey(name)) return name; if (breed == 0 || Play.TackLooks.BreedOf("mount." + plain, breed) is not { Number: > 0 } b) return plain;
        var ink = new Dictionary<char, Color>(Ink); foreach (var (c, from) in Coats[plain]) if (b.Colours.TryGetValue(from, out string? to)) ink[c] = new(to); Made[name] = Draw(Art[plain], ink); return name;
    }
    public static Texture2D Get(string name) => Made.TryGetValue(name, out var t) ? t : Made[name] = Draw(Art[name], Ink);
    static ImageTexture Draw(string[] rows, Dictionary<char, Color> inks)
    {
        var im = Image.CreateEmpty(13, 13, false, Image.Format.Rgba8);
        for (int y = 0; y < rows.Length; y++) for (int x = 0; x < rows[y].Length && x < 13; x++) if (rows[y][x] != '.') im.SetPixel(x, y, inks[rows[y][x]]);
        return ImageTexture.CreateFromImage(im);
    }
}
