"""The shape of every piece of tack, fitted to each mount from a few measurements.

A box group called "saddle.war" is drawn only while that piece is worn, "saddle.plain+trail" for either of two, and "breed.2" only for
that breed. "plain" is a mount with no saddle of its own choosing. The groups "tack", "barding" and "bell" hold what all pieces share.
"""
from dataclasses import dataclass


@dataclass
class Fit:
    """Lengths in cubes. Panels are (bone, x, y, z, w, h, d) of the right-hand cloths; the left ones mirror them."""
    panels: list
    chest: tuple          # bone, bottom, front face, width, height
    brow: tuple           # bone, top face, front, depth
    flap: tuple           # bone, outer face, bottom, top, front, back
    cantle: tuple         # bone, foot, back face, width
    collar: tuple         # bone, bottom of the bell, middle of the bell front to back
    pack: tuple = ()      # bone, y, z of the space behind the seat
    slim: bool = False    # folded wings lie over the sides, so nothing may stick out there


def dress(m, f):
    saddles(m, f)
    bardings(m, f)
    bells(m, f)


def saddles(m, f):
    fb, fx, low, top, z0, z1 = f.flap
    cb, foot, back, wide = f.cantle
    pb, py, pz = f.pack or (cb, foot, back)
    # Trail: a tin cup and a rope on the packs
    g = "saddle.trail"
    m.mid(pb, py + 4.5, pz + .5, 5, 1.1, 3.2, "saddle_dark", g)
    m.mid(pb, py + 5.6, pz + 1.1, 3.4, .8, 2, "saddle", g)
    m.box(pb, wide * .28, py + 4.5, pz + .9, 1.9, 2, 1.9, "buckle", g)
    # Racing: no packs; pale stripes, and two ribbons that stream from the seat
    g = "saddle.racing"
    for z in (z0 + .5, z1 - 1.7):
        m.pair(fb, fx + .02, low + .7, z, .34, top - low - 1.4, 1.2, "roll", g)
    m.mid(cb, foot + 2.45, back - 1.5, wide * .7, .8, 1.2, "roll", g)
    for i, (y, long) in enumerate(((.3, 6.4), (1.5, 4.8))):
        m.pair(pb, 1.2 + i * 1.7, py + y, pz + .3, 1.3, .7, long, "roll" if i == 0 else "roll_dark", g)
    # War: a high back with a bright rim, a studded shield on each side, and a pennant
    g = "saddle.war"
    m.mid(cb, foot + .3, back + .1, wide + 1, 6.2, 1.2, "saddle", g)
    m.mid(cb, foot + 6.5, back - .1, wide - 1, 1, 1.6, "buckle", g)
    m.pair(cb, wide / 2 + .5, foot + .8, back - .1, .8, 5, 1.6, "buckle", g)
    m.mid(cb, foot + 2, back + 1.3, 3, 3, .5, "buckle", g)
    if not f.slim:
        mid = (low + top) / 2
        m.pair(fb, fx + .1, mid - 2.6, (z0 + z1) / 2 - 2.6, .9, 5.2, 5.2, "saddle_dark", g)
        m.pair(fb, fx + 1, mid - 1, (z0 + z1) / 2 - 1, .8, 2, 2, "buckle", g)
    m.box(pb, wide / 2 - .4, py + .2, pz + .5, .9, 14.5, .9, "saddle_dark", g)
    for i, (h, d) in enumerate(((4.4, 3), (3.2, 2.6), (2, 2.2))):
        m.box(pb, wide / 2 - .25, py + 14 - h, pz + 1.4 + sum((3, 2.6, 2.2)[:i]), .6, h, d, "saddle" if i % 2 == 0 else "roll", g)
    # Bellwright's: a gilded arch behind the rider with three small bells in it
    g = "saddle.bell"
    m.pair(cb, wide / 2 - .3, foot + .2, back + .1, 1.1, 7.6, 1.1, "buckle", g)
    m.mid(cb, foot + 7.8, back, wide + 1.8, 1.1, 1.3, "buckle", g)
    m.mid(cb, foot + 8.9, back + .1, 3, 1, 1.1, "roll", g)
    for x, drop in ((0, 3.4), (wide * .29, 2.6), (-wide * .29, 2.6)):
        m.mid(cb, foot + 7.8 - drop, back + .2, 1.7, drop - .5, .9, "roll", g, x=x)
        m.mid(cb, foot + 7.3 - drop, back - .05, 2.3, .6, 1.4, "roll_dark", g, x=x)
    m.pair(fb, fx + .02, low - .5, z0 + .2, .4, 1.1, z1 - z0 - .4, "buckle", g)


def bardings(m, f):
    chest, cy, cz, cw, ch = f.chest
    brow, top, bz, bd = f.brow
    for i, (bone, x, y, z, w, h, d) in enumerate(f.panels):
        face, t = x + w, .22 if f.slim else .4
        # Quilt: stitched squares, set like a draughts board, over a soft hem
        g, n, r = "barding.quilt", max(1, int(d // 2.1)), max(1, int(h // 2.1))
        for a in range(n):
            for b in range(r):
                if (a + b) % 2 == 0:
                    m.pair(bone, face, y + h * b / r + .35, z + d * a / n + .3, t, h / r - .7, d / n - .6, "barding_dark", g)
        # Copper: plates that lap over one another, riveted at the ends
        g = "barding.copper"
        for b in range(3):
            m.pair(bone, face, y + h * b / 3 + .15, z + .2, t + b * .18, h / 3 * .62, d - .4, "barding" if b % 2 else "barding_dark", g)
            if d > 3:
                for q in (z + .7, z + d - 1.5):
                    m.pair(bone, face + t + b * .18, y + h * b / 3 + .6, q, .3, .8, .8, "buckle", g)
        # Bristle: iron bands, and spikes where nothing brushes past
        g = "barding.spiked"
        m.pair(bone, face, y + h * .38, z + .15, t, h * .26, d - .3, "barding_dark", g)
        if not f.slim and i == 0:
            for q in (.18, .5, .82):
                m.pair(bone, face + t, y + h * .51 - .9, z + d * q - .9, 1.1, 1.8, 1.8, "barding", g)
                m.pair(bone, face + t + 1.1, y + h * .51 - .5, z + d * q - .5, 1.2, 1, 1, "buckle", g)
        # Bellforged: a border of light gold and a row of tiny bells along the hem
        g = "barding.bell"
        m.pair(bone, face, y + h - 1.1, z + .1, t, .9, d - .2, "buckle", g)
        m.pair(bone, face, y + .2, z + .1, t, .7, d - .2, "buckle", g)
        k = max(1, int(d // 2.6))
        for a in range(k):
            m.pair(bone, x + w * .2, y - 2.6, z + d * (a + .5) / k - .65, w * .7, 1.5, 1.3, "buckle", g)
    m.mid(chest, cy + ch * .3, cz - .4, cw * .3, ch * .4, .4, "barding_dark", "barding.quilt")
    for b in range(2):
        m.mid(chest, cy + ch * (.12 + .44 * b), cz - .45 - b * .15, cw * (.7 + .2 * b), ch * .3, .45 + b * .15, "barding_dark" if b else "buckle", "barding.copper")
    for x in (-cw * .3, 0, cw * .3):
        m.mid(chest, cy + ch * .5 - .9, cz - 1.1, 1.8, 1.8, 1.1, "barding_dark", "barding.spiked", x=x)
        m.mid(chest, cy + ch * .5 - .5, cz - 2.3, 1, 1, 1.2, "buckle", "barding.spiked", x=x)
    m.mid(chest, cy + ch * .22, cz - .5, cw * .42, ch * .5, .5, "buckle", "barding.bell")
    m.mid(chest, cy + ch * .34, cz - .8, cw * .2, ch * .26, .3, "barding_dark", "barding.bell")
    # the brow: a tuft, a ridge, horns of iron, a crest
    m.mid(brow, top, bz + bd * .4, 1.6, 1.3, 1.6, "barding_dark", "barding.quilt")
    m.mid(brow, top, bz + .5, 1.5, .7, bd - 1, "barding_dark", "barding.copper")
    for a in range(3):
        m.mid(brow, top, bz + .6 + a * (bd - 1.4) / 3, 1.4, 1.1 + a * .7, 1.2, "barding_dark", "barding.spiked")
        m.mid(brow, top + 1.1 + a * .7, bz + .85 + a * (bd - 1.4) / 3, .8, .9, .7, "buckle", "barding.spiked")
    for x, h in ((0, 3), (1.5, 2), (-1.5, 2)):
        m.mid(brow, top, bz + bd * .3, 1.1, h, 1.3, "buckle", "barding.bell", x=x)


def bells(m, f):
    bone, y, z = f.collar
    # Brass: one plain bell
    g = "bell.brass"
    m.mid(bone, y + .7, z - 1.2, 3, 2.9, 2.4, "bell", g)
    m.mid(bone, y, z - 1.6, 3.8, .8, 3.2, "bell", g)
    # Hunting: long and narrow, between two fangs
    g = "bell.hunting"
    m.mid(bone, y + 1.4, z - .9, 2.2, 2.4, 1.8, "bell", g)
    m.mid(bone, y - .4, z - 1.2, 2.9, 1.8, 2.4, "bell", g)
    m.mid(bone, y - 1.5, z - .5, 1, 1.1, 1, "saddle_dark", g)
    m.pair(bone, 2.3, y + .8, z - .9, 1, 2.8, 1, "fang", g)
    m.pair(bone, 2.5, y - .4, z - .7, .6, 1.2, .6, "fang", g)
    # Silver: a chime of three
    g = "bell.silver"
    for x, d in ((0, .4), (3.1, -.7), (-3.1, -.7)):
        m.mid(bone, y + .5 - d, z - .8, 1.8, 2.4, 1.6, "bell", g, x=x)
        m.mid(bone, y - .1 - d, z - 1.1, 2.5, .6, 2.2, "bell", g, x=x)
        m.mid(bone, y + 2.9 - d, z - .5, .7, 1, 1, "saddle_dark", g, x=x)
    # First Light: a great bell with a shining rim, hung on ribbons
    g = "bell.first"
    m.mid(bone, y + 1.6, z - 1.5, 3.4, 2.5, 2.8, "bell", g)
    m.mid(bone, y - .6, z - 1.9, 4.6, 2.2, 3.6, "bell", g)
    m.mid(bone, y - 1.3, z - 2.2, 5.3, .7, 4.2, "shine", g)
    m.mid(bone, y - 2.3, z - .6, 1.2, 1, 1.2, "shine", g)
    m.pair(bone, 3, y - .8, z - .5, 1.3, 4.4, .6, "ribbon", g)
    m.pair(bone, 3.5, y - 3, z - .4, 1.1, 2.2, .6, "ribbon", g)


EXTRA = dict(fang="#f3e8cf", shine="#fff3c0", ribbon="#c8455a")
