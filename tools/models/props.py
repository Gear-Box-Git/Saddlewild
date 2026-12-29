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


ALL = [ember_pepper, pepper_bush, lantern_lily, lily_clump, snare, chest]
