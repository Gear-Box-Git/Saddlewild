"""Things that stand in the world: the pepper bush, the snare, and the food held out to an animal."""
from boxkit import Model


def pepper(m, x, y, z, big=False):
    s = 2 if big else 1.4
    m.box("root", x - s / 2, y, z - s / 2, s, s * 1.5, s, "pepper")
    m.box("root", x - s / 2 + .2, y - s * .6, z - s / 2 + .2, s - .4, s * .6, s - .4, "tip")
    m.box("root", x - s / 4, y + s * 1.5, z - s / 4, s / 2, s * .4, s / 2, "stalk")


def ember_pepper():
    """In the hand."""
    m = Model("food.ember_pepper", palette=dict(pepper="#ff6a2b", tip="#ffce4a", stalk="#3f8f3a"))
    m.bone("root", None, 0, 0, 0)
    pepper(m, 0, 0, 0, big=True)
    return m


def pepper_bush():
    m = Model("forage.ember_pepper", unit=.075, palette=dict(leaf="#4f9a3c", leaf_dark="#38762f", wood="#62391f", pepper="#ff6a2b", tip="#ffce4a", stalk="#2f6e2a"))
    m.bone("root", None, 0, 0, 0)
    b = lambda *a: m.box("root", *a)
    b(-1, 0, -1, 2, 4, 2, "wood")
    b(-7, 3, -6, 14, 6, 12, "leaf_dark")
    b(-5.5, 9, -5, 11, 4, 9.5, "leaf")
    b(-3, 13, -3, 6, 2.5, 6, "leaf")
    b(-9, 4.5, -3, 2, 4, 6, "leaf")
    b(7, 4, -2.5, 2, 4, 6, "leaf")
    for x, y, z in ((-4, 5, -7), (1.5, 6.5, -7), (5, 4.4, -7), (-3, 5, 7), (3.6, 6, 7), (-10, 5.4, 0), (10, 5.8, 1), (-2, 9.8, -6), (3.4, 10, 5.6)):
        pepper(m, x, y, z)
    return m


def lily(m, x, y, z, s=1.0):
    """A lantern lily: a closed gold flower that glows, in a cup of pale petals."""
    b = lambda *a: m.box("root", *a)
    b(x - 1.4 * s, y, z - 1.4 * s, 2.8 * s, 3.4 * s, 2.8 * s, "glow")
    for dx, dz, w, d in ((-2.2, -1.2, .8, 2.4), (1.4, -1.2, .8, 2.4), (-1.2, -2.2, 2.4, .8), (-1.2, 1.4, 2.4, .8)):
        b(x + dx * s, y - .4 * s, z + dz * s, w * s, 2.8 * s, d * s, "petal")
    b(x - .7 * s, y + 3.4 * s, z - .7 * s, 1.4 * s, .8 * s, 1.4 * s, "petal")


LILY = dict(glow="#ffce4a", petal="#fff0c8", stem="#3f8f6a")


def lantern_lily():
    """In the hand."""
    m = Model("food.lantern_lily", palette=dict(LILY))
    m.glow = ["glow"]
    m.bone("root", None, 0, 0, 0)
    lily(m, 0, 1.4, 0)
    m.box("root", -.5, -2.6, -.5, 1, 3.6, 1, "stem")
    return m


def lily_clump():
    """Broad leaves and three lanterns, at the edge of the water."""
    m = Model("forage.lantern_lily", unit=.075, palette=dict(LILY, leaf="#4f9a6a", leaf_dark="#357a58"))
    m.glow = ["glow"]
    m.bone("root", None, 0, 0, 0)
    b = lambda *a: m.box("root", *a)
    for x, z, w, d, y, c in ((-8, -5, 7, 6, .4, "leaf"), (1, -8, 7, 6, .7, "leaf_dark"), (2, 1, 7, 7, .3, "leaf"), (-7, 3, 6, 6, .8, "leaf_dark")):
        b(x, y, z, w, .8, d, c)
        b(x + 1, y + .8, z + 1, w - 2, .4, d - 2, c)
    for x, z, h in ((-2.4, -1.5, 8), (2.8, .6, 5.6), (-.6, 3.6, 4)):
        b(x - .5, 0, z - .5, 1, h, 1, "stem")
        lily(m, x, h, z, 1.05)
    return m


def moss(m, x, y, z, s=1.0):
    """A cushion of pale green, tipped with frost."""
    m.box("root", x - 2 * s, y, z - 1.8 * s, 4 * s, 1.6 * s, 3.6 * s, "moss_dark")
    m.box("root", x - 1.4 * s, y + 1.6 * s, z - 1.3 * s, 2.8 * s, 1.1 * s, 2.5 * s, "moss")
    m.box("root", x - .9 * s, y + 2.7 * s, z - .3 * s, 1 * s, .7 * s, 1 * s, "frost")
    m.box("root", x + 1.3 * s, y + 1.6 * s, z - 1.5 * s, .9 * s, .8 * s, .9 * s, "frost")


def frost_moss():
    """In the hand."""
    m = Model("food.frost_moss", palette=dict(moss="#a6e07a", moss_dark="#5fae5c", frost="#e9fbff"))
    m.bone("root", None, 0, 0, 0)
    moss(m, 0, 0, 0)
    return m


def moss_rock():
    """Where frost moss grows: the lee of a grey boulder."""
    m = Model("forage.frost_moss", unit=.075, palette=dict(rock="#8d9aa0", rock_dark="#6f7c84", snow="#f4f8fb", moss="#a6e07a", moss_dark="#5fae5c", frost="#e9fbff"))
    m.bone("root", None, 0, 0, 0)
    b = lambda *a: m.box("root", *a)
    b(-6, 0, -5, 12, 5, 10, "rock_dark")
    b(-4.5, 5, -3.6, 9, 3, 7.4, "rock")
    b(-8, 0, -2, 2, 3, 5, "rock")
    b(-3.4, 8, -2.4, 6, .9, 5, "snow")
    for x, y, z, s in ((-3.6, 5, -5, .9), (4.6, 5, .6, 1), (0, .1, -7.2, 1.3), (6.8, .1, -4.2, 1.1), (-7.6, 3, 1, .8), (-5, .1, 6.4, 1.1), (3, .1, 6.6, 1.2), (3.6, 8, 2.2, .7)):
        moss(m, x, y, z, s)
    return m


def moth(m, x, y, z, s=1.0, up=1.0):
    """Wings up, as a moth rests on a flower."""
    b = lambda ax, ay, az, w, h, d, c: m.box("root", x + ax * s, y + ay * s, z + az * s, w * s, h * s, d * s, c)
    b(-.5, 0, -1.6, 1, 1.1, 3.4, "body")
    for k in (0, 1):
        for ax, ay, w, h, az, d, c in (.6, .7, 1.7, .5, -1.8, 2.8, "wing"), (2.3, .7 + up, 1.5, .5, -2, 2.4, "wing"), (.6, .6, 1.5, .5, 1.1, 1.6, "edge"):
            b(ax if k else -ax - w, ay, az, w, h, d, c)


def moonmoth():
    """In the hand."""
    m = Model("food.moonmoth", palette=dict(body="#6a5fa8", wing="#b9c2fb", edge="#8f9be8"))
    m.glow = ["wing"]
    m.bone("root", None, 0, 0, 0)
    moth(m, 0, 0, 0, 1.25)
    return m


def moonbell():
    """A pale flower that moonmoths gather on."""
    m = Model("forage.moonmoth", unit=.075, palette=dict(stem="#3f7a55", leaf="#2f6a4c", bell="#a99be8", bell_dark="#7c6cc4", body="#6a5fa8", wing="#b9c2fb", edge="#8f9be8"))
    m.glow = ["wing"]
    m.bone("root", None, 0, 0, 0)
    b = lambda *a: m.box("root", *a)
    b(-6, 0, -5, 12, 2, 10, "leaf")
    b(-4, 2, -7, 8, 1.6, 14, "leaf")
    for x, z, h in (0, 0, 13), (-5, 3, 9), (4.6, 2.4, 10.4), (1.6, -5, 7.6):
        b(x - .5, 1, z - .5, 1, h, 1, "stem")
        b(x - 2, h + .6, z - 2, 4, 2.4, 4, "bell")
        b(x - 2.6, h - .6, z - 2.6, 5.2, 1.2, 5.2, "bell_dark")
    moth(m, 0, 16, 0)
    moth(m, -5, 12, 3, .8)
    moth(m, 5.4, 15.6, 4.6, .8, .5)
    return m


def snare():
    """Stakes and rope round a caught animal; open in the middle so the animal shows."""
    m = Model("prop.snare", palette=dict(stake="#7a4a28", cut="#c79a63", rope="#e3cf9a", rope_dark="#b79c62"))
    m.bone("root", None, 0, 0, 0)
    b = lambda *a: m.box("root", *a)
    for x, z in ((-20, -20), (17, -20), (-20, 17), (17, 17)):
        b(x, -4, z, 3, 26, 3, "stake")
        b(x + .5, 22, z + .5, 2, 2, 2, "cut")
    for y, c in ((8, "rope"), (16, "rope_dark")):
        b(-17, y, -19.2, 34, 1.4, 1.4, c)
        b(-17, y, 17.8, 34, 1.4, 1.4, c)
        b(-19.2, y, -17, 1.4, 1.4, 34, c)
        b(17.8, y, -17, 1.4, 1.4, 34, c)
    return m


def chest():
    """A treasure chest. The lid is a bone of its own, hinged at the back, so the game can swing it open. Its front faces -Z."""
    m = Model("prop.chest", palette=dict(wood="#8a5a30", wood_dark="#62391f", band="#d9a441", lock="#7cc4ff", inside="#2a2350", glow="#ffce4a"))
    m.glow = ["glow"]
    m.bone("root", None, 0, 0, 0)
    m.bone("lid", "root", 0, 10, 7)
    b = lambda *a: m.box("root", *a)
    b(-11, 0, -7, 22, 2, 14, "wood_dark")
    for z in (-7, 5):
        b(-11, 2, z, 22, 8, 2, "wood")
    for x in (-11, 9):
        b(x, 2, -5, 2, 8, 10, "wood")
    b(-9, 2, -5, 18, 4, 10, "inside")
    b(-7, 6, -4, 14, 1, 8, "glow", "glow")
    for x in (-9, 7):
        b(x, .3, -7.5, 2, 9.7, 1, "band")
        b(x, .3, 6.5, 2, 9.7, 1, "band")
    l = lambda *a: m.box("lid", *a)
    l(-11.5, 10, -7.5, 23, 3, 15, "wood")
    l(-10.5, 13, -6, 21, 2, 12, "wood_dark")
    for x in (-9, 7):
        l(x, 10.3, -8, 2, 3.2, 16, "band")
        l(x, 13, -6.5, 2, 2.5, 13, "band")
    l(-2, 7.5, -8.7, 4, 4.5, 1.4, "band")
    l(-1, 8.6, -9.2, 2, 2, .8, "lock")
    return m


def race_flag():
    """One side of a race gate: a pole as tall as a mounted rider, with a pennant on a bone of its own so that it can fly. The cloth points to +X."""
    m = Model("prop.race_flag", palette=dict(wood="#8a5a30", wood_dark="#62391f", band="#d9a441", cloth="#ffce4a", cloth_dark="#e8a23c", tip="#fff1b8", stone="#8f9a86"))
    m.glow = ["tip", "cloth", "cloth_dark"]
    m.bone("root", None, 0, 0, 0)
    m.bone("flag", "root", 1.5, 66, 0)
    m.bone("flag2", "flag", 17, 62, 0)
    b = lambda *a: m.box("root", *a)
    b(-5, -6, -5, 10, 9, 10, "stone")
    b(-3.5, 3, -3.5, 7, 3, 7, "wood_dark")
    b(-1.5, 6, -1.5, 3, 72, 3, "wood")
    for y in (24, 43, 76.4):
        b(-2.2, y, -2.2, 4.4, 2, 4.4, "band")
    b(-2, 78, -2, 4, 4, 4, "tip")
    f = lambda *a: m.box("flag", *a)
    f(1.5, 48, -.6, 16, 28, 1.2, "cloth")
    f(1.5, 59, -.8, 16, 6, 1.6, "cloth_dark")
    g = lambda *a: m.box("flag2", *a)
    g(17.5, 51, -.6, 9, 22, 1.2, "cloth")
    g(26.5, 55, -.6, 8, 14, 1.2, "cloth")
    g(34.5, 59, -.6, 5, 6, 1.2, "cloth")
    g(17.5, 59, -.8, 17, 6, 1.6, "cloth_dark")
    return m


def race_buoy():
    """The same at sea: a barrel that floats, and a short pennant."""
    m = Model("prop.race_buoy", palette=dict(wood="#8a5a30", band="#d9a441", cloth="#ffce4a", cloth_dark="#e8a23c", tip="#fff1b8", float="#f47a54", white="#f7f0dc"))
    m.glow = ["tip", "cloth", "cloth_dark"]
    m.bone("root", None, 0, 0, 0)
    m.bone("flag", "root", 1.5, 40, 0)
    m.bone("flag2", "flag", 13, 40, 0)
    b = lambda *a: m.box("root", *a)
    for y, r, h, c in ((-10, 9, 5, "float"), (-5, 12, 6, "float"), (1, 12, 4, "white"), (5, 10, 4, "float"), (9, 6, 3, "band")):
        b(-r, y, -r * .72, r * 2, h, r * 1.44, c)
        b(-r * .72, y, -r, r * 1.44, h, r * 2, c)
    b(-1.5, 12, -1.5, 3, 36, 3, "wood")
    b(-2.2, 48, -2.2, 4.4, 4.4, 4.4, "tip")
    f = lambda *a: m.box("flag", *a)
    f(1.5, 32, -.6, 12, 15, 1.2, "cloth")
    f(1.5, 37.5, -.8, 12, 4, 1.6, "cloth_dark")
    g = lambda *a: m.box("flag2", *a)
    g(13.5, 34, -.6, 7, 11, 1.2, "cloth")
    g(20.5, 37, -.6, 5, 5, 1.2, "cloth")
    return m


def toll_bell():
    """A bell at shoulder height in a frame of its own, with a rope. It hangs from a bone, so that it can swing about X."""
    m = Model("prop.toll_bell", unit=.0625, palette=dict(wood="#6d4526", wood_dark="#4a2c18", roof="#2f9c95", roof_dark="#247a78", copper="#c8743c", copper_light="#e79a58", copper_dark="#99512a", rope="#e3cf9a", tongue="#ffce4a", stone="#8f9a86"))
    m.glow = ["tongue"]
    m.bone("root", None, 0, 0, 0)
    m.bone("bell", "root", 0, 34, 0)
    b = lambda *a: m.box("root", *a)
    b(-17, -6, -9, 34, 9, 18, "stone")
    for x in (-14, 11):
        b(x, 3, -1.5, 3, 34, 3, "wood")
        b(x - .6, 3, -6, 4.2, 3, 12, "wood_dark")
    b(-18, 35, -2, 36, 3.5, 4, "wood_dark")
    for y, w, c in ((38.5, 9, "roof"), (41, 6.4, "roof_dark"), (43.5, 3.8, "roof"), (46, 1.4, "roof_dark")):
        b(-19, y, -w, 38, 2.5, w * 2, c)
    k = lambda *a: m.box("bell", *a)
    k(-1.2, 31, -1.2, 2.4, 4, 2.4, "wood_dark")
    for y, r, h, c in ((28, 3, 3, "copper_light"), (22, 5, 6, "copper"), (17, 6, 5, "copper_light"), (13, 7.4, 4, "copper"), (11, 8.6, 2, "copper_dark")):
        k(-r, y, -r * .7, r * 2, h, r * 1.4, c)
        k(-r * .7, y, -r, r * 1.4, h, r * 2, c)
    k(-1.4, 8, -1.4, 2.8, 4, 2.8, "tongue")
    k(-.5, 3, -.5, 1, 6, 1, "rope")
    k(-1, 1.6, -1, 2, 2, 2, "rope")
    return m


ALL = [ember_pepper, pepper_bush, lantern_lily, lily_clump, frost_moss, moss_rock, moonmoth, moonbell, snare, chest, race_flag, race_buoy, toll_bell]
