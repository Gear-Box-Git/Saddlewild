#!/usr/bin/env python3
"""Writes game/models/*.json from the scripts beside this file.

  python3 tools/models/build.py            write the files and run the checks
  python3 tools/models/build.py --check    change nothing; fail if the files are stale or a check fails
"""
import importlib
import json
import math
import pathlib
import sys

sys.dont_write_bytecode = True
sys.path.insert(0, str(pathlib.Path(__file__).parent))
from boxkit import dump  # noqa: E402

# Every script beside this one is picked up. MODELS lists what moves, as (model, clips or None); ALL lists what stands still.
ART = [importlib.import_module(p.stem) for p in sorted(pathlib.Path(__file__).parent.glob("*.py")) if p.stem not in ("boxkit", "build", "tack")]
import hero, weapons  # noqa: E402

OUT = pathlib.Path(__file__).resolve().parents[2] / "game" / "models"


def everything():
    """[(file stem, data, model, clips)]"""
    out = []
    heroes = [hero.hero(c) for c in hero.OUTFITS]
    hc = hero.clips(heroes[0])
    sets = [(h, None) for h in heroes] + [(f(), make) for a in ART for f, make in getattr(a, "MODELS", [])]
    for m, make in sets:
        settle(m)
        out.append((m.id, m.to_json(), m, None))
        if make:
            out.append((m.id + ".anim", *anim(m, make(m))))
    out.append(("hero.anim", *anim(heroes[0], hc)))
    for f in [f for a in ART for f in getattr(a, "ALL", [])]:
        m = f()
        out.append((m.id, m.to_json(), m, None))
        if m.id == "weapon.bow":
            out.append(("weapon.bow.anim", *anim(m, weapons.bow_clips(hc))))
    return out


def anim(m, cs):
    names = [c.name for c in cs]
    assert len(set(names)) == len(names), "two clips share a name"
    return dict(format=1, kind="anim", rig=m.rig, bones=[b["name"] for b in m.bones], clips={c.name: c.to_json(m) for c in cs}), m, cs


# ---------------------------------------------------------------- checks
def together(a, b):
    """False for box groups that are never drawn at once, such as two breeds or two saddles. See tack.py."""
    (p, _, x), (q, _, y) = a.partition("."), b.partition(".")
    return p != q or not x or not y or bool(set(x.split("+")) & set(y.split("+")))


def settle(m):
    """Shifts the boxes of optional parts by a hair wherever their faces would share a plane with something else."""
    if not any("." in b[8] for b in m.boxes):
        return
    for _ in range(12):
        clash = {(i if "." in m.boxes[i][8] else j, ax) for i, j, ax, _ in clashes(m, True)}
        if not clash:
            return
        for n, (i, ax) in enumerate(sorted(clash)):
            b = list(m.boxes[i])
            b[1 + ax] = round(b[1 + ax] + .06 + .02 * (n % 3), 4)
            m.boxes[i] = tuple(b)


def z_fights(m):
    """Faces of different colours that lie in the same plane at rest, facing the same way, and overlap."""
    return [text for *_, text in clashes(m)]


def clashes(m, optional=False):
    """[(first box, second box, axis, words)]. optional looks only at pairs with a part that is not always drawn."""
    bad = []
    for i, a in enumerate(m.boxes):
        for j, b in enumerate(m.boxes[i + 1:], i + 1):
            if a[7] == b[7] or optional and "." not in a[8] and "." not in b[8] or not together(a[8], b[8]):
                continue
            for ax in range(3):
                o = [k for k in range(3) if k != ax]
                over = [min(a[1 + k] + a[4 + k], b[1 + k] + b[4 + k]) - max(a[1 + k], b[1 + k]) for k in o]
                if min(over) < .15:
                    continue
                for fa, fb, side in ((a[1 + ax], b[1 + ax], "-"), (a[1 + ax] + a[4 + ax], b[1 + ax] + b[4 + ax], "+")):
                    if abs(fa - fb) < .04 and not covered(m, ax, side, fa, a, b, o):
                        bad.append((i, j, ax, f"{m.id}: {a[7]} and {b[7]} flicker on {m.bones[a[0]]['name']}, {m.bones[b[0]]['name']} at {side}{'xyz'[ax]} {fa:.2f}"))
    return bad


def covered(m, ax, side, at, a, b, o):
    """True if another box hides the shared patch."""
    lo = [max(a[1 + k], b[1 + k]) for k in o]
    hi = [min(a[1 + k] + a[4 + k], b[1 + k] + b[4 + k]) for k in o]
    for c in m.boxes:
        if all(c[1 + k] <= l + .01 and c[1 + k] + c[4 + k] >= h - .01 for k, l, h in zip(o, lo, hi)):
            out = c[1 + ax] < at - .03 < c[1 + ax] + c[4 + ax] if side == "-" else c[1 + ax] < at + .03 < c[1 + ax] + c[4 + ax]
            if out:
                return True
    return False


OFF_GROUND = {"ride_climb", "ride_cling", "cling", "slide", "ride_idle", "ride_walk", "ride_run", "ride_charge", "ride_air", "mount_up", "leap_off", "swim", "tread", "glide", "climb", "fall", "defeated", "knocked", "get_up", "dodge", "dodge_back", "spawn", "lie_down", "rest", "dive", "drift", "swim_fast", "shell_swim", "flap", "dive_windup", "dig"}


def check_clip(m, c):
    bad, tag = [], f"{m.rig}/{c.name}"
    ts = [t for t, _, _ in c.keys]
    if any(b <= a for a, b in zip(ts, ts[1:])) or ts[0] != 0 or abs(ts[-1] - c.length) > .001:
        bad.append(f"{tag}: key times must rise from 0 to {c.length}: {ts}")
    if any(not 0 <= t <= c.length for t, _, _ in c.events):
        bad.append(f"{tag}: event outside the clip")
    if c.loop:
        a, b = c.keys[0][2], c.keys[-1][2]
        for k in c.channels():
            d = max(abs(((x - y + 180) % 360) - 180) if "." not in k else abs(x - y) for x, y in zip(a.get(k, c.rest_of(k)), b.get(k, c.rest_of(k))))
            if d > .05:
                bad.append(f"{tag}: {k} jumps {d:.2f} at the loop")
    if getattr(c, "short", 0) > .35:
        bad.append(f"{tag}: a planted foot floats {c.short:.2f} cubes")
    if m.feet and c.name not in OFF_GROUND:
        for i in range(25):
            p = c.sample(c.length * i / 24)
            w = m.world(p)
            low = min(m.place(w, b, s)[1] for b, s in m.feet.values())
            if low < -.9:
                bad.append(f"{tag}: foot {low:.2f} cubes under ground at {c.length * i / 24:.2f}s")
                break
    heavy, strikes = next(((h.HEAVY, h.STRIKES) for h in ART if hasattr(h, "HEAVY") and m.rig == h.RIG), ({}, []))
    for t in heavy.get(c.name, ()):
        w = m.world(c.sample(t))
        low = min(m.place(w, b, p)[1] for b, p in strikes)
        if not -4 < low < 3:
            bad.append(f"{tag}: the blow should land on the ground, but its lowest point is {low:.1f} cubes up at {t}s")
    if c.stride and m.feet and c.name in ("walk", "trot", "run", "charge", "back", "climb"):
        bad += slips(m, c, tag)
    if c.name in ("swim", "swim_fast", "dive"):
        bad += backstrokes(m, c, tag, ("hand_r", "hand_l", "fpaw_r", "fpaw_l"), "strokes")
    if not m.feet and c.name in ("walk", "run", "charge"):
        bad += backstrokes(m, c, tag, [n for n in m.index if n.startswith(("shin", "fin_"))], "steps")
    if c.name == "defeated":
        bad += hovers(m, c, tag)
    if m.rig.startswith("enemy.") and c.active is not None and c.active < .35:
        bad.append(f"{tag}: wind-up {c.active}s is under the 0.35s players need")
    return bad


def slips(m, c, tag):
    """While a foot is down it must travel back at ground speed."""
    speed, worst = c.stride / m.unit / c.length * (-1 if getattr(c, "backward", 0) else 1), 0
    n = 60
    for b, s in m.feet.values():
        pts = [m.place(m.world(c.sample(c.length * i / n)), b, s) for i in range(n + 1)]
        for p, q in zip(pts, pts[1:]):
            if p[1] < .12 and q[1] < .12:
                worst = max(worst, abs((q[2] - p[2]) / (c.length / n) / speed - 1))
    return [f"{tag}: planted foot slips {worst:.0%}"] if worst > .3 else []


def hovers(m, c, tag):
    """A beaten body lies on the ground. It does not hang in the air, or from what its hands hold."""
    low = m.lowest(c.sample(c.length), ("hand_r", "hand_l"))
    return [f"{tag}: ends {low:.1f} cubes above the ground"] if low > 4 else []


def backstrokes(m, c, tag, limbs, does):
    """A hand, flipper or leg pushes back while it is low and returns while it is high. The other way round, the clip plays in reverse."""
    bad, n = [], 64
    for b in limbs:
        if b not in m.index:
            continue
        x, y, z = m.bones[m.index[b]]["pivot"]
        tip = (x, y - 1, z) if does == "strokes" else max(((q[1] + i * q[4], q[2], q[3] + q[6] / 2) for q in m.boxes if q[0] == m.index[b] for i in (0, 1)), key=lambda p: abs(p[0] - x) + abs(p[1] - y))
        pts = [m.place(m.world(c.sample(c.length * i / n)), b, tip) for i in range(n + 1)]
        if does == "steps" and min(p[1] for p in pts) > 1:
            continue                                      # held up, or only for balance
        if sum(p[2] * q[1] - q[2] * p[1] for p, q in zip(pts, pts[1:])) < 0:
            bad.append(f"{tag}: {b} {does} backwards")
    return bad


def close(a, b):
    if isinstance(a, dict):
        return isinstance(b, dict) and a.keys() == b.keys() and all(close(a[k], b[k]) for k in a)
    if isinstance(a, list):
        return isinstance(b, list) and len(a) == len(b) and all(map(close, a, b))
    if isinstance(a, (int, float)) and not isinstance(a, bool):
        return isinstance(b, (int, float)) and abs(a - b) < .003
    return a == b


def main():
    check, bad = "--check" in sys.argv, []
    OUT.mkdir(parents=True, exist_ok=True)
    items = everything()
    stems = {s + ".json" for s, *_ in items}
    for stem, data, m, cs in items:
        path = OUT / (stem + ".json")
        plain = json.loads(json.dumps(data))
        if check:
            if not path.exists() or not close(json.loads(path.read_text()), plain):
                bad.append(f"{path.name} is stale: run python3 tools/models/build.py")
        else:
            path.write_text(dump(data), newline="\n")
        if cs is None:
            bad += z_fights(m)
            if m.grid and any(v != int(v) for b in m.boxes if m.bones[b[0]]["name"] == "grip" and m.id not in ("weapon.arrow", "weapon.quarrel") for v in b[1:7]):
                bad.append(f"{m.id}: weapon boxes must sit on whole cubes")
            used = {b[7] for b in m.boxes}
            bad += [f"{m.id}: colour {n} is never used" for n in m.palette if n not in used and n not in weapons.STEEL]
            print(f"{stem:22} {len(m.bones):3} bones {len(m.boxes):4} boxes")
        else:
            for c in cs:
                bad += check_clip(m, c)
            print(f"{stem:22} {len(cs):3} clips")
    bad += [f"{p.name} has no script" for p in OUT.glob("*.json") if p.name not in stems]
    print("\n".join(["", *bad]) if bad else "All checks passed.")
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
