"""Weapons, on whole-cube grids so that hand-placed weapon cubes can sit against them.
Origin is the grip. +Y runs up the blade, -Z is the striking edge (for a shield or bow, the side facing the enemy)."""
from boxkit import Clip, Model

STEEL = dict(steel="#c3cdd4", steel_dark="#98a5b0", shine="#eef3f5", gold="#e0b84a", gold_dark="#b98f2e", wood="#5a331c", wood_dark="#412411")


def new(id, **extra):
    m = Model("weapon." + id, palette=dict(STEEL, **extra))
    m.bone("grip", None, 0, 0, 0)
    m.grid = True
    return m


def ball(m, y, r, colour, edge):
    """A cube with its corners and edges cut back."""
    m.box("grip", -r, y - r + 1, -r + 1, 2 * r, 2 * r - 2, 2 * r - 2, colour)
    m.box("grip", -r + 1, y - r, -r + 1, 2 * r - 2, 1, 2 * r - 2, edge)
    m.box("grip", -r + 1, y + r - 1, -r + 1, 2 * r - 2, 1, 2 * r - 2, colour)
    m.box("grip", -r + 1, y - r + 1, -r, 2 * r - 2, 2 * r - 2, 1, colour)
    m.box("grip", -r + 1, y - r + 1, r - 1, 2 * r - 2, 2 * r - 2, 1, edge)


def mace():
    m = new("mace")
    b = lambda *a: m.box("grip", *a)
    b(-1, -4, -1, 2, 1, 2, "gold")
    b(-1, -3, -1, 2, 5, 2, "wood_dark")
    b(-1, 2, -1, 2, 8, 2, "wood")
    b(-2, 9, -2, 4, 1, 4, "gold_dark")
    ball(m, 14, 4, "steel", "steel_dark")
    b(-1, 18, -1, 2, 2, 2, "gold")
    for x in 4, -6:
        b(x, 13, -1, 2, 2, 2, "gold")
    b(-1, 13, -6, 2, 2, 2, "gold")
    b(-1, 13, 4, 2, 2, 2, "gold")
    m.socket("trail_a", "grip", 0, 8, 0)
    m.socket("trail_b", "grip", 0, 20, 0)
    return m


def blade(id, length, width, grip, **extra):
    m = new(id, **extra)
    b = lambda *a: m.box("grip", *a)
    h = width // 2
    b(-1, -grip - 1, -1, 2, 1, 2, "gold")
    b(-1, -grip, -1, 2, 2 * grip - 1, 2, "wood")
    g = grip - 1
    b(-1, g, -h - 1, 2, 2, width + 2, "gold")
    b(-1, g + 2, -h, 2, length, width, "steel")
    b(-1, g + 2 + length, -h + 1, 2, 2, width - 2 if width > 2 else 1, "steel")
    if width > 2:
        b(-1, g + 4 + length, -h + 1, 2, 1, 1, "shine")
    m.socket("trail_a", "grip", 0, g + 2, 0)
    m.socket("trail_b", "grip", 0, g + 5 + length, 0)
    return m, b, g + 2, h


def sword():
    m, b, y, h = blade("sword", 16, 4, 3)
    m.boxes = [x for x in m.boxes if x[7] != "steel" or x[2] != y]
    b(-1, y, -2, 2, 16, 1, "shine")
    b(-1, y, -1, 2, 16, 2, "steel_dark")
    b(-1, y, 1, 2, 16, 1, "steel")
    return m


def twinblade():
    m, b, y, h = blade("twinblade", 9, 4, 2)
    m.boxes = [x for x in m.boxes if x[7] != "steel" or x[2] != y]
    b(-1, y, -2, 2, 9, 1, "shine")
    b(-1, y, -1, 2, 9, 3, "steel")
    return m


def sickle():
    """A long handle and one great hooked blade, its edge on the inside."""
    m = new("sickle")
    b = lambda *a: m.box("grip", *a)
    b(-1, -7, -1, 2, 1, 2, "gold")
    b(-1, -6, -1, 2, 5, 2, "wood_dark")
    b(-1, -1, -1, 2, 8, 2, "wood")
    b(-1, 7, -2, 2, 3, 4, "gold")
    # Up and back, over the top, and down to a point ahead: back of the blade, then its bright edge.
    b(-1, 10, -1, 2, 4, 3, "steel")
    b(-1, 14, -4, 2, 3, 5, "steel")
    b(-1, 16, -10, 2, 2, 6, "steel")
    b(-1, 14, -14, 2, 3, 4, "steel")
    b(-1, 10, -16, 2, 4, 2, "steel")
    b(-1, 7, -17, 2, 3, 1, "steel")
    b(-1, 10, -2, 2, 4, 1, "shine")
    b(-1, 13, -4, 2, 1, 2, "shine")
    b(-1, 15, -10, 2, 1, 6, "shine")
    b(-1, 13, -13, 2, 1, 3, "shine")
    b(-1, 9, -14, 2, 4, 1, "shine")
    m.socket("trail_a", "grip", 0, 12, -2)
    m.socket("trail_b", "grip", 0, 15, -13)
    return m


def shield():
    m = new("shield", blue="#28509e")
    b = lambda *a: m.box("grip", *a)
    # A wide top, stepped to a point; every row is rim, field, rim.
    rows = [(8, 5), (6, 7), (4, 7), (2, 7), (0, 7), (-2, 7), (-4, 6), (-6, 5), (-8, 3)]
    for y, hw in rows:
        b(-hw + 1, y, -2, 2 * hw - 2, 2, 1, "blue")
        b(-hw + 1, y, -1, 2 * hw - 2, 2, 1, "wood")
        b(-hw, y, -2, 1, 2, 2, "gold")
        b(hw - 1, y, -2, 1, 2, 2, "gold")
    b(-4, 10, -2, 8, 1, 2, "gold")
    b(-7, 8, -2, 2, 1, 2, "gold")
    b(5, 8, -2, 2, 1, 2, "gold")
    b(-2, -9, -2, 4, 1, 2, "gold")
    # Marrow Ford's bell
    for y, w in (6, 2), (5, 4), (4, 4), (3, 6), (2, 6), (1, 6), (0, 8):
        b(-w // 2, y, -3, w, 1, 1, "gold")
    b(-1, -2, -3, 2, 2, 1, "gold_dark")
    b(-1, -3, 0, 2, 7, 1, "wood_dark")
    return m


def staff():
    m = new("staff", crystal="#7ce8ff", crystal_light="#c8f8ff")
    m.glow = ["crystal", "crystal_light"]
    b = lambda *a: m.box("grip", *a)
    b(-1, -16, -1, 2, 1, 2, "gold")
    b(-1, -15, -1, 2, 12, 2, "wood")
    b(-1, -3, -1, 2, 6, 2, "wood_dark")
    b(-1, 3, -1, 2, 9, 2, "wood")
    b(-2, 12, -2, 4, 1, 4, "gold_dark")
    for x, z in (-3, -1), (2, -1):
        b(x, 12, z, 1, 4, 2, "gold")
    for z in -3, 2:
        b(-1, 12, z, 2, 3, 1, "gold")
    b(-2, 14, -2, 4, 6, 4, "crystal")
    b(-1, 20, -1, 2, 2, 2, "crystal_light")
    b(-3, 17, -1, 1, 2, 1, "crystal_light")
    b(2, 16, 0, 1, 2, 1, "crystal")
    b(0, 16, -3, 1, 2, 1, "crystal_light")
    m.socket("tip", "grip", 0, 19, 0)
    m.socket("trail_a", "grip", 0, 10, 0)
    m.socket("trail_b", "grip", 0, 21, 0)
    return m


def lantern():
    """A storm lantern on a short pole: blue light in a gold cage, under a little roof."""
    m = new("lantern", crystal="#4fb4ff", crystal_light="#c8f0ff")
    m.glow = ["crystal", "crystal_light"]
    b = lambda *a: m.box("grip", *a)
    b(-1, -6, -1, 2, 1, 2, "gold")
    b(-1, -5, -1, 2, 6, 2, "wood_dark")
    b(-1, 1, -1, 2, 5, 2, "wood")
    b(-4, 6, -4, 8, 1, 8, "gold_dark")
    for x in -4, 3:
        for z in -4, 3:
            b(x, 7, z, 1, 8, 1, "gold")
    b(-2, 7, -2, 4, 6, 4, "crystal")
    b(-1, 13, -1, 2, 1, 2, "crystal_light")
    b(-3, 9, -1, 1, 2, 2, "crystal_light")
    b(2, 8, -1, 1, 2, 2, "crystal_light")
    b(-1, 8, -3, 2, 3, 1, "crystal_light")
    b(-1, 9, 2, 2, 3, 1, "crystal_light")
    b(-5, 15, -5, 10, 1, 10, "gold_dark")
    b(-3, 16, -3, 6, 1, 6, "gold")
    b(-1, 17, -1, 2, 2, 2, "gold")
    m.socket("tip", "grip", 0, 10, 0)
    m.socket("trail_a", "grip", 0, 5, 0)
    m.socket("trail_b", "grip", 0, 18, 0)
    return m


def crossbow():
    """Held like a tool in one hand: the stock lies along the arm and points where it points."""
    m = new("crossbow", string="#f3ead2", shaft="#8a5a30", feather="#e5533d")
    b = lambda *a: m.box("grip", *a)
    b(-1, -6, -1, 2, 1, 3, "gold")
    b(-1, -5, -1, 2, 5, 2, "wood_dark")
    b(-1, 0, -11, 2, 2, 18, "wood")
    b(-1, -2, 5, 2, 2, 2, "wood_dark")
    b(-1, 2, 0, 2, 1, 2, "gold")
    b(-2, -1, -14, 4, 3, 3, "gold_dark")
    for s in 1, -1:
        side = lambda x, y, z, w, h, d, c: b(x if s > 0 else -x - w, y, z, w, h, d, c)
        side(2, 0, -13, 4, 2, 2, "wood")
        side(6, 0, -12, 3, 2, 2, "wood")
        side(9, 0, -10, 1, 2, 3, "gold")
        side(1, 1, -7, 8, 1, 1, "string")
    b(0, 2, -15, 1, 1, 14, "shaft")
    b(-1, 2, -17, 2, 1, 2, "steel")
    b(0, 3, -4, 1, 1, 3, "feather")
    m.socket("tip", "grip", 0, 2, -16)
    return m


def quarrel():
    m = new("quarrel", shaft="#8a5a30", feather="#e5533d")
    m.box("grip", -.5, -.5, -4, 1, 1, 9, "shaft")
    m.box("grip", -1, -1, -6, 2, 2, 2, "steel")
    m.box("grip", -.4, -1.5, 2, .8, 3, 2.5, "feather")
    return m


def arrow_boxes(m, bone, y0, z0, z1):
    """Arrow pointing at -Z, nock at z1."""
    m.box(bone, -.5, y0 - .5, z0 + 2, 1, 1, z1 - z0 - 2, "shaft")
    m.box(bone, -1, y0 - 1, z0, 2, 2, 2, "steel")
    m.box(bone, -.4, y0 - 1.5, z1 - 4, .8, 3, 3, "feather")


def bow():
    m = new("bow", string="#f3ead2", shaft="#8a5a30", feather="#e5533d")
    m.bone("string_u", "grip", 0, 15, 5)
    m.bone("string_d", "grip", 0, -15, 5)
    m.bone("arrow", "grip", 0, 0, 5, scale=(.001, .001, .001))
    b = lambda *a: m.box("grip", *a)
    b(-1, -2, -1, 2, 4, 2, "wood_dark")
    for y, z, c, n in (2, -2, "gold", 1), (3, -2, "wood", 3), (6, -1, "wood", 3), (9, 0, "wood", 3), (12, 2, "wood", 2), (14, 3, "gold", 2):
        b(-1, y, z, 2, n, 2, c)
        b(-1, -y - n, z, 2, n, 2, c)
    m.box("string_u", -.25, 0, 4.75, .5, 15, .5, "string")
    m.box("string_d", -.25, -15, 4.75, .5, 15, .5, "string")
    arrow_boxes(m, "arrow", 0, -13, 5)
    m.socket("nock", "arrow", 0, 0, 5)
    m.socket("tip", "grip", 0, 0, -3)
    return m


def arrow():
    m = new("arrow", shaft="#8a5a30", feather="#e5533d")
    arrow_boxes(m, "grip", 0, -9, 9)
    return m


def bow_clips(hero_clips):
    """The bow bends in step with the hero clip of the same name, so string and hand never part."""
    import math
    still = dict(string_u_s=(1, 1, 1), string_d_s=(1, 1, 1), arrow_s=(.001, .001, .001))
    out = [Clip("idle", 1, loop=True, mask="full").key(0, _pose=still).key(1, "l")]
    for h in hero_clips:
        if h.name not in ("bow_shot", "pinning_shot", "split_volley", "bow_aim"):
            continue
        pull = 11
        ang = math.degrees(math.atan2(pull, 15))
        stretch = math.hypot(15, pull) / 15
        full = dict(string_u=(-ang, 0, 0), string_u_s=(1, stretch, 1), string_d=(ang, 0, 0), string_d_s=(1, stretch, 1), arrow_p=(0, 0, pull), arrow_s=(1, 1, 1))
        slack = dict(string_u=(0, 0, 0), string_u_s=(1, 1, 1), string_d=(0, 0, 0), string_d_s=(1, 1, 1), arrow_p=(0, 0, 0))
        c = Clip(h.name, h.length, loop=h.loop, mask="full", active=h.active, recover=h.recover)
        if h.loop:
            c.key(0, _pose=full).key(h.length, "l")
        else:
            c.key(0, _pose=slack, arrow_s=(.001, .001, .001)).key(h.active * .3, "l").key(h.active * .35, "l", arrow_s=(1, 1, 1))
            c.key(h.active * .8, "s", full).key(h.active, "l").key(h.active + .015, "l", slack, arrow_s=(.001, .001, .001))
            c.key(h.active + .04, "o", string_u=(7, 0, 0), string_d=(-7, 0, 0)).key(h.active + .12, "s", slack).key(h.length, "l")
        out.append(c)
    return out


ALL = [mace, sword, shield, bow, crossbow, arrow, quarrel, staff, lantern, twinblade, sickle]
