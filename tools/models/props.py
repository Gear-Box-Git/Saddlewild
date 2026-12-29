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


def bell_caps():
    """Round mushrooms with a pale rim, in a ring of moss."""
    m = Model("forage.bell_cap", unit=.075, palette=dict(cap="#d9735a", cap_dark="#b5533f", spot="#ffe6c4", stem="#f1e2c4", rim="#ffd9a0", moss="#4f8f3c"))
    m.bone("root", None, 0, 0, 0)
    b = lambda *a: m.box("root", *a)
    b(-6, 0, -5, 12, 1, 10, "moss")
    for x, z, h, w in ((-1, 0, 7, 7), (4.5, -3, 4, 4.6), (-5, 3, 3.2, 4.2), (4, 4, 2.4, 3.4)):
        s = w * .32
        b(x - s / 2, 1, z - s / 2, s, h - 1, s, "stem")
        b(x - w / 2, h, z - w / 2, w, w * .2, w, "rim")
        b(x - w / 2 + .3, h + w * .2, z - w / 2 + .3, w - .6, w * .3, w - .6, "cap")
        b(x - w / 2 + 1, h + w * .5, z - w / 2 + 1, w - 2, w * .2, w - 2, "cap_dark")
        b(x - w * .28, h + w * .24, z - w / 2 + .05, w * .2, w * .18, .4, "spot")
        b(x + w * .1, h + w * .3, z + w / 2 - .45, w * .2, w * .16, .4, "spot")
        b(x - w * .12, h + w * .7, z - w * .1, w * .24, .4, w * .24, "spot")
    return m


def duskberry_bush():
    """Low and wide, dark leaves, violet berries in threes."""
    m = Model("forage.duskberry", unit=.075, palette=dict(leaf="#3f7f58", leaf_dark="#2c5f45", wood="#62391f", berry="#7a5be0", berry_light="#b39bff"))
    m.bone("root", None, 0, 0, 0)
    b = lambda *a: m.box("root", *a)
    b(-1, 0, -1, 2, 3, 2, "wood")
    b(-8, 2, -6.5, 16, 4.5, 13, "leaf_dark")
    b(-6, 6.5, -5, 12, 3, 10, "leaf")
    b(-10, 3, -3.5, 2, 3, 7, "leaf")
    b(8, 3.4, -3, 2, 3, 6, "leaf")
    for x, y, z in ((-5, 3.4, -7.6), (0, 4.2, -7.6), (5, 3, -7.6), (-4.4, 3.8, 7.6), (3, 3.2, 7.6), (-4, 9.6, -2), (2.6, 9.6, 1.6), (-11, 4, 1), (11, 4.4, -1)):
        b(x - .9, y, z - .9, 1.8, 1.8, 1.8, "berry")
        b(x + .8, y - 1.3, z - .7, 1.5, 1.5, 1.4, "berry")
        b(x - .4, y + 1.8, z - .4, .8, .3, .8, "berry_light")
    return m


def wild_barley():
    """A tuft of ears, some bent."""
    m = Model("forage.wild_barley", unit=.075, palette=dict(stalk="#b6b04a", blade="#8fae45", ear="#f0c659", tip="#ffe9a6"))
    m.bone("root", None, 0, 0, 0)
    b = lambda *a: m.box("root", *a)
    for i, (x, z, h) in enumerate(((0, 0, 14), (-3, 1.5, 11.5), (3, -1.4, 12.4), (1.6, 3, 10.4), (-1.8, -3, 12), (-5, -1.6, 9.4), (5.2, 2, 9.8), (4, -4.4, 8.6), (-4.2, 4.6, 8.8))):
        lean = (i % 3 - 1) * .7
        b(x - .3, 0, z - .3, .6, h, .6, "stalk")
        b(x - .75 + lean, h, z - .75, 1.5, 3.6, 1.5, "ear")
        b(x - .3 + lean * 1.4, h + 3.6, z - .3, .6, 1.8, .6, "tip")
    for x, z in ((-4, 0), (3.8, .6), (0, -4.6), (.4, 5)):
        b(x - 1, 0, z - .35, 2, 4.2, .7, "blade")
    return m


def redleaf():
    """Broad red leaves round a pale heart."""
    m = Model("forage.redleaf", unit=.075, palette=dict(leaf="#d8434e", leaf_dark="#a42f45", vein="#ffb3a0", stem="#5f8f3a", heart="#ffe0b0"))
    m.bone("root", None, 0, 0, 0)
    b = lambda *a: m.box("root", *a)
    b(-1, 0, -1, 2, 7, 2, "stem")
    for x, z in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        for r, y, w, c in ((3.6, 1.6, 4.6, "leaf_dark"), (6.6, 3, 3.4, "leaf"), (2.6, 5, 3.2, "leaf")):
            b(x * r - (w if z else 3.4) / 2, y, z * r - (w if x else 3.4) / 2, w if z else 3.4, .9, w if x else 3.4, c)
        b(x * 3.4 - (.6 if z else 2.8) / 2, 5.9, z * 3.4 - (.6 if x else 2.8) / 2, .6 if z else 2.8, .25, .6 if x else 2.8, "vein")
    b(-1.6, 7, -1.6, 3.2, 1.8, 3.2, "heart")
    b(-.9, 8.8, -.9, 1.8, 1, 1.8, "leaf")
    return m


ALL = [ember_pepper, pepper_bush, snare, chest, bell_caps, duskberry_bush, wild_barley, redleaf]
