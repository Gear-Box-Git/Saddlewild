"""Plants that can be gathered and cooked with."""
from boxkit import Model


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


ALL = [bell_caps, duskberry_bush, wild_barley, redleaf]
