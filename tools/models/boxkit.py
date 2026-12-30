"""Box models and keyed animation, as plain data. Standard library only.

Space: X right, Y up, facing -Z, feet at y = 0. Coordinates are in cubes of `unit` metres.
Rotations are degrees, applied Z then X then Y (Godot's default YXZ order).
  +X on an arm or leg swings it forward; -X on the spine leans forward; +Y turns left; +Z leans left.
"""
import json
import math

EASES = "slioe"  # smooth, linear, in (speeds up), out (slows down), elastic overshoot


# ---- small matrix kit: a transform is (3x3 rows, translation) ----
def rot(x, y, z):
    x, y, z = (math.radians(a) for a in (x, y, z))
    cx, sx, cy, sy, cz, sz = math.cos(x), math.sin(x), math.cos(y), math.sin(y), math.cos(z), math.sin(z)
    return ((cy * cz + sy * sx * sz, -cy * sz + sy * sx * cz, sy * cx),
            (cx * sz, cx * cz, -sx),
            (-sy * cz + cy * sx * sz, sy * sz + cy * sx * cz, cy * cx))


def apply(m, v):
    r, t = m
    return tuple(r[i][0] * v[0] + r[i][1] * v[1] + r[i][2] * v[2] + t[i] for i in range(3))


def mul(a, b):
    ra, rb = a[0], b[0]
    r = tuple(tuple(sum(ra[i][k] * rb[k][j] for k in range(3)) for j in range(3)) for i in range(3))
    return r, apply(a, b[1])


def unapply(m, v):
    """Inverse transform of a point, for a rotation without scale."""
    r, t = m
    d = [v[i] - t[i] for i in range(3)]
    return tuple(sum(r[k][i] * d[k] for k in range(3)) for i in range(3))


def ease(kind, u):
    if kind == "l":
        return u
    if kind == "i":
        return u * u
    if kind == "o":
        return 1 - (1 - u) ** 2
    if kind == "e":
        c = 1.9
        return 1 + (c + 1) * (u - 1) ** 3 + c * (u - 1) ** 2
    return u * u * (3 - 2 * u)


class Model:
    def __init__(self, id, unit=0.05, palette=None, rig=None):
        self.id, self.unit, self.rig = id, unit, rig or id
        self.palette = dict(palette or {})
        self.glow = []
        self.bones, self.index, self.boxes = [], {}, []
        self.sockets, self.groups, self.blink = {}, ["base"], None
        self.upper, self.drag = [], []        # bones an upper-body action owns; bones that trail behind a turn
        self.grid = False
        self.feet = {}                       # lower leg: (foot bone, sole point)

    def bone(self, name, parent, x, y, z, scale=None):
        self.index[name] = len(self.bones)
        self.bones.append(dict(name=name, parent=self.index[parent] if parent else -1, pivot=(x, y, z), scale=scale))

    def box(self, bone, x, y, z, w, h, d, colour, group="base"):
        """Minimum corner and size."""
        assert w > 0 and h > 0 and d > 0, (bone, w, h, d)
        assert colour in self.palette, colour
        if group not in self.groups:
            self.groups.append(group)
        self.boxes.append((self.index[bone], x, y, z, w, h, d, colour, group))

    def mid(self, bone, y, z, w, h, d, colour, group="base", x=0):
        """Centred on x; y and z are minimums."""
        self.box(bone, x - w / 2, y, z, w, h, d, colour, group)

    def pair(self, bone, x, y, z, w, h, d, colour, group="base"):
        """The box and its mirror image. '{}' in the bone name becomes r or l."""
        self.box(bone.format("r"), x, y, z, w, h, d, colour, group)
        self.box(bone.format("l"), -x - w, y, z, w, h, d, colour, group)

    def blob(self, bone, cx, cy, cz, rx, ry, rz, colour, cell=1.0, group="base", power=2.6, clip=None):
        """A stepped rounded lump: a superellipsoid of cubes, merged into runs. colour is a name or f(x, y, z)."""
        pick = colour if callable(colour) else (lambda *_: colour)
        nx, ny, nz = (max(1, round(2 * r / cell)) for r in (rx, ry, rz))
        rows = {}
        for j in range(ny):
            for k in range(nz):
                run = None
                for i in range(nx + 1):
                    p = [((n + .5) / m * 2 - 1) for n, m in ((i, nx), (j, ny), (k, nz))]
                    q = [c + v * r for c, v, r in zip((cx, cy, cz), p, (rx, ry, rz))]
                    inside = i < nx and sum(abs(v) ** power for v in p) <= 1 and (not clip or clip(*q))
                    col = pick(*q) if inside else None
                    if run and run[1] != col:
                        rows.setdefault((run[0], i - run[0], j, run[1]), []).append(k)
                        run = None
                    if col and not run:
                        run = (i, col)
        sx, sy, sz = 2 * rx / nx, 2 * ry / ny, 2 * rz / nz
        for (i, w, j, col), ks in rows.items():
            start = prev = ks[0]
            for k in ks[1:] + [None]:
                if k != prev + 1 if k is not None else True:
                    self.box(bone, cx - rx + i * sx, cy - ry + j * sy, cz - rz + start * sz,
                             w * sx, sy, (prev - start + 1) * sz, col, group)
                    start = k
                prev = k

    def socket(self, name, bone, x, y, z, rx=0, ry=0, rz=0):
        self.sockets[name] = dict(bone=self.index[bone], at=(x, y, z), rot=(rx, ry, rz))

    # ---- posing ----
    def world(self, pose):
        """Bone transforms for a pose: {'bone': (rx,ry,rz), 'bone.p': (x,y,z)}."""
        out = []
        for b in self.bones:
            par = b["parent"]
            base = self.bones[par]["pivot"] if par >= 0 else (0, 0, 0)
            p = pose.get(b["name"] + ".p", (0, 0, 0))
            m = (rot(*pose.get(b["name"], (0, 0, 0))), tuple(b["pivot"][i] - base[i] + p[i] for i in range(3)))
            out.append(mul(out[par], m) if par >= 0 else m)
        return out

    def place(self, world, bone, point):
        i = self.index[bone]
        piv = self.bones[i]["pivot"]
        return apply(world[i], tuple(point[k] - piv[k] for k in range(3)))

    def leg_ik(self, pose, upper, lower, sole, target, knee=1, pitch=0):
        """Bend a two-part leg so the point `sole` (at rest) reaches `target`. knee=1 points forward, -1 back.
        The foot is held at `pitch` degrees to the ground, toes up positive. Returns how far short it fell."""
        foot = self.feet.get(lower, (None,))[0]
        if foot:
            ankle = self.bones[self.index[foot]]["pivot"]
            lift = apply((rot(pitch, 0, 0), (0, 0, 0)), tuple(a - s for a, s in zip(ankle, sole)))
            target, sole = tuple(t + l for t, l in zip(target, lift)), ankle
        w = self.world(pose)
        ui, li = self.index[upper], self.index[lower]
        up, lp = self.bones[ui]["pivot"], self.bones[li]["pivot"]
        par = self.bones[ui]["parent"]
        t = unapply(w[par], target)
        pp = self.bones[par]["pivot"]
        off = pose.get(upper + ".p", (0, 0, 0))
        dy, dz = t[1] - (up[1] - pp[1] + off[1]), t[2] - (up[2] - pp[2] + off[2])
        a, b = up[1] - lp[1], math.hypot(lp[1] - sole[1], lp[2] - sole[2])
        want = math.hypot(dy, dz)
        d = min(max(want, abs(a - b) + .05), (a + b) * .999)
        base = math.degrees(math.atan2(-dz, -dy))
        al = math.degrees(math.acos(max(-1, min(1, (a * a + d * d - b * b) / (2 * a * d)))))
        be = 180 - math.degrees(math.acos(max(-1, min(1, (a * a + b * b - d * d) / (2 * a * b)))))
        z = pose.get(upper, (0, 0, 0))
        pose[upper] = (base + knee * al, z[1], z[2])
        # the ankle may sit forward of the knee at rest
        be = knee * be + math.degrees(math.atan2(lp[2] - sole[2], lp[1] - sole[1]))
        pose[lower] = (-be, 0, 0)
        if foot:
            r = w[par][0]
            pose[foot] = (pitch - math.degrees(math.atan2(r[2][1], r[2][2])) - base - knee * al + be, 0, 0)
        return max(0, want - d)

    def lowest(self, pose, but=()):
        w = self.world(pose)
        return min(self.place(w, self.bones[b]["name"], (x + i * dx, y + j * dy, z + k * dz))[1]
                   for b, x, y, z, dx, dy, dz, c, _ in self.boxes if not self.bones[b]["scale"] and self.bones[b]["name"] not in but
                   for i in (0, 1) for j in (0, 1) for k in (0, 1))

    def keep_above_ground(self, clip, steps=14, rolling=False, lying=None):
        """Re-key a tumble so no part of the body sinks. rolling=True also brings it down to touch all the way round.
        lying: when the body has come to rest, for a clip that ends on the ground. It then ends up touching it, and
        whatever the hands hold is laid down instead of propping the body up."""
        held = [h for h in ("hand_r", "hand_l") if lying is not None and sum(self.bones[b[0]]["name"] == h for b in self.boxes) > 4]
        drop = max(0, self.lowest(clip.sample(clip.length), held) + .3) if lying is not None else 0
        keys, turns = [], {}
        for i in range(steps + 1):
            t = clip.length * i / steps
            pose = clip.sample(t)
            x, y, z = pose.get("body.p", (0, 0, 0))
            if drop:
                y -= drop * min(1, t / lying) ** 2
                pose["body.p"] = (x, y, z)
            low = self.lowest(pose, held) + .3
            if low < 0 or (rolling and 0 < i < steps):
                pose["body.p"] = (x, y - low, z)
            for h in held:
                turns[h] = pose[h] = self.lay_down(pose, h, turns.get(h) if i else None, t >= lying)
            keys.append((round(t, 4), "l", pose))
        clip.keys = keys

    def lay_down(self, pose, hand, near, flat):
        """The turn of a hand that keeps what it holds out of the ground, close to its turn a moment before. flat=True rests it there."""
        w, i = self.world(pose), self.index[hand]
        b = self.bones[i]
        off = tuple(b["pivot"][k] - self.bones[b["parent"]]["pivot"][k] for k in range(3))
        points = {(x + i_ * dx - b["pivot"][0], y + j * dy - b["pivot"][1], z + k * dz - b["pivot"][2])
                  for n, x, y, z, dx, dy, dz, _, _ in self.boxes if n == i for i_ in (0, 1) for j in (0, 1) for k in (0, 1)}
        meant = pose.get(hand, (0, 0, 0))
        near = near or meant

        def cost(turn):
            m = mul(w[b["parent"]], (rot(*turn), off))
            ys = [apply(m, p)[1] for p in points]
            out = 20 * max(0, -.3 - min(ys)) + .01 * sum(abs(a - c) for a, c in zip(turn, near))
            return out + (max(ys) if flat else .01 * sum(abs(a - c) for a, c in zip(turn, meant)))
        best, turn = min((cost(t), t) for t in {near, meant})
        for size in 30, 10, 3:
            moved = True
            while moved:
                moved = False
                for k in range(3):
                    for d in size, -size:
                        t = tuple(a + (d if n == k else 0) for n, a in enumerate(turn))
                        if (c := cost(t)) < best - .001:
                            best, turn, moved = c, t, True
        return turn

    def land_blow(self, clip, times, points, arms):
        """Lift the arms in the keys at `times` until the striking points rest on the ground instead of passing through it."""
        for t, _, pose in clip.keys:
            if t not in times:
                continue
            for _ in range(120):
                w = self.world(pose)
                if min(self.place(w, b, p)[1] for b, p in points) >= -1:
                    break
                for a in arms:
                    x, y, z = pose[a]
                    pose[a] = (x + 1, y, z)

    def to_json(self):
        names = list(self.palette)
        return dict(format=1, kind="model", id=self.id, rig=self.rig, unit=self.unit, grid=self.grid,
                    palette=[dict(name=n, colour=c, glow=n in self.glow) for n, c in self.palette.items()],
                    groups=self.groups, blink=self.blink, upper=self.upper, drag=self.drag,
                    bones=[dict(name=b["name"], parent=b["parent"], pivot=rnd(b["pivot"]),
                                **({"scale": b["scale"]} if b["scale"] else {})) for b in self.bones],
                    sockets={k: dict(bone=v["bone"], at=rnd(v["at"]), rot=rnd(v["rot"])) for k, v in self.sockets.items()},
                    boxes=[[b, *rnd((x, y, z, w, h, d)), names.index(c), self.groups.index(g)]
                           for b, x, y, z, w, h, d, c, g in self.boxes])


def rnd(v):
    out = []
    for a in v:
        a = round(float(a), 3) + 0.0
        out.append(int(a) if a == int(a) else a)
    return out


class Clip:
    """Keyed poses. Each key repeats the last pose with changes, so a bone never drifts between keys it was left out of."""

    def __init__(self, name, length, loop=False, mask="auto", stride=0, active=None, recover=None):
        """mask: 'full' whole body; 'auto' whole body standing, upper body while moving or riding.
        stride: metres covered by one loop. active and recover: end of the wind-up and end of the strike."""
        self.name, self.length, self.loop, self.mask, self.stride = name, length, loop, mask, stride
        self.active, self.recover = active, recover
        self.keys, self.events, self.pose = [], [], {}

    def key(self, t, ease_="s", _pose=None, **changes):
        """Bone rotations as name=(x, y, z). A trailing _p moves the bone; _s scales it."""
        assert ease_ in EASES
        for d in (_pose or {}), changes:
            for k, v in d.items():
                for suffix in ("_p", "_s"):
                    if k.endswith(suffix):
                        k = k[:-2] + "." + suffix[1]
                        break
                self.pose[k] = tuple(v)
        self.keys.append((t, ease_, dict(self.pose)))
        return self

    def raise_tail(self, prefix="tail"):
        """Tails are written with + as up. A tail points along +Z, where a positive X turn would lower it."""
        for _, _, pose in self.keys:
            for k in [k for k in pose if k.startswith(prefix) and "." not in k]:
                x, y, z = pose[k]
                pose[k] = (-x, y, z)

    def event(self, t, name, foot=None):
        self.events.append((t, name, foot))
        return self

    def rest_of(self, key):
        return (1, 1, 1) if key.endswith(".s") else (0, 0, 0)

    def channels(self):
        return sorted({k for _, _, p in self.keys for k in p})

    def sample(self, t):
        ks = self.keys
        if t <= ks[0][0]:
            return dict(ks[0][2])
        for (t0, _, a), (t1, e, b) in zip(ks, ks[1:]):
            if t <= t1:
                u = ease(e, (t - t0) / (t1 - t0))
                return {k: tuple(x + (y - x) * u for x, y in zip(a.get(k, self.rest_of(k)), b.get(k, self.rest_of(k))))
                        for k in set(a) | set(b)}
        return dict(ks[-1][2])

    def to_json(self, model):
        tracks = {}
        for ch in self.channels():
            name, _, part = ch.partition(".")
            assert name in model.index, (self.name, name)
            rows = [[t, e, p.get(ch, self.rest_of(ch))] for t, e, p in self.keys]
            keep = [r for i, r in enumerate(rows) if i in (0, len(rows) - 1)
                    or not (rows[i - 1][2] == r[2] == rows[i + 1][2])]
            if len(keep) == 2 and keep[0][2] == keep[1][2]:
                keep = keep[:1]
            if all(r[2] == self.rest_of(ch) for r in keep) and part != "s":
                continue
            tracks.setdefault(name, {})[part or "r"] = [[*rnd([t]), e, *rnd(v)] for t, e, v in keep]
        d = dict(length=self.length, loop=self.loop, mask=self.mask)
        if self.stride:
            d["stride"] = self.stride
        if self.active is not None:
            d.update(active=self.active, recover=self.recover)
        d["events"] = [[*rnd([t]), n, *([f] if f else [])] for t, n, f in sorted(self.events, key=lambda e: (e[0], e[1], e[2] or ""))]
        d["tracks"] = tracks
        return d


def cycle(model, name, length, pose_at, legs, stride, stance, lift, steps=20, over=0, events=True, mask="full", toe=45):
    """A looping gait whose planted feet move back at exactly ground speed. `over` reaches further while a foot is in the air.
    legs: (upper, lower or None, sole xyz, phase, knee). pose_at(u) gives the body for u in 0..1."""
    c = Clip(name, length, loop=True, stride=stride, mask=mask)
    sweep = stride / model.unit * stance
    c.short = 0
    for i in range(steps + 1):
        u = i / steps
        pose = {k.replace("_p", ".p"): v for k, v in pose_at(u % 1).items()}
        for upper, lower, sole, phase, knee in legs:
            f = (u - phase) % 1
            if f < stance:
                z, y, pitch = -sweep / 2 + sweep * f / stance, 0, 0
            else:
                s = (f - stance) / (1 - stance)
                z = sweep / 2 - sweep * ease("s", s) + over * math.sin(2 * math.pi * s)
                y = lift * math.sin(math.pi * s) ** .8
                pitch = -toe * math.sin(math.pi * s ** .8)
            short = model.leg_ik(pose, upper, lower, sole, (sole[0], sole[1] + y, sole[2] + z), knee, pitch)
            if f < stance:
                c.short = max(c.short, short)
        c.key(round(u * length, 4), "l", pose)
    if events:
        for _, lower, _, phase, _ in legs:
            c.event(round(phase % 1 * length, 3), "step", model.feet.get(lower, (lower,))[0])
    return c


def wave(u, amp, phase=0, mean=0, times=1):
    return mean + amp * math.sin(2 * math.pi * (u * times + phase))


def dump(data):
    """One bone, box or track per line: small diffs, small files."""
    def flat(v):
        return json.dumps(v, separators=(",", ":"))

    def go(v, depth):
        pad = " " * depth
        if isinstance(v, dict) and v and depth < 4 and any(isinstance(x, (dict, list)) for x in v.values()):
            return "{\n" + ",\n".join(f'{pad} {flat(k)}:{go(x, depth + 1)}' for k, x in v.items()) + "\n" + pad + "}"
        if isinstance(v, list) and v and isinstance(v[0], (dict, list)) and depth < 2:
            return "[\n" + ",\n".join(f"{pad} {flat(x)}" for x in v) + "\n" + pad + "]"
        return flat(v)
    return go(data, 0) + "\n"
