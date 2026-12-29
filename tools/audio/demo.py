"""Mix listening copies from the finished OGG files, for people who want to judge the sound without running the game.

  python3 tools/audio/demo.py <output folder>"""
import json, subprocess, sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).parent))
import numpy as np
from build import OUT
from dsp import SR, curve, db, limit, n, pan, place

M = json.loads((OUT / "manifest.json").read_text())
_cache = {}


def dec(rel):
    if rel not in _cache:
        raw = subprocess.run(["ffmpeg", "-v", "error", "-i", str(OUT / rel), "-ac", "2", "-f", "f32le", "-"], capture_output=True, check=True).stdout
        _cache[rel] = np.frombuffer(raw, "<f4").reshape(-1, 2).T.astype(float)
    return _cache[rel]


def write(x, path):
    pcm = (limit(x, .95).T * 32767).astype("<i2").tobytes()
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "s16le", "-ar", str(SR), "-ac", "2", "-i", "-", "-map_metadata", "-1", "-b:a", "192k", str(path)], input=pcm, check=True)


def layers(sec, start, **shape):
    out = np.zeros((2, n(sec)))
    for k, rel in M["music"]["marrow_ford"]["layers"].items():
        x = np.roll(dec(rel), -n(start), axis=1)[:, :n(sec)]
        out[:, :x.shape[1]] += x * curve(sec, *shape[k])[:x.shape[1]]
    return out


def scene(rng):
    """Half a minute of play: ride, charge a pack, leap off, finish on foot, whistle, ride on."""
    x = db(-6) * layers(32, 20, bed=[(0, 1), (32, 1)], lead=[(0, 1), (8, 1), (9, .55), (22, .55), (24, 1), (32, 1)],
                        ride=[(0, .2), (3, 1), (13, 1), (15, 0), (25, 0), (27, 1), (32, 1)], fight=[(0, 0), (7, 0), (8.5, 1), (20.5, 1), (23, 0), (32, 0)])
    amb = dec(M["sounds"]["amb.meadow"]["files"][0])[:, :n(32)]
    x += db(-3) * amb
    take = {}

    def go(at, id, g=1.0, p=0.0):
        files = M["sounds"][id]["files"]
        take[id] = take.get(id, -1) + 1
        s = dec(files[take[id] % len(files)])
        place(x, s if M["sounds"][id]["range"] == 0 else pan(s[0] * 1.2, p), at, g)

    def gallop(a, b):
        t = a
        while t < b:
            for off in (0, .07, .17, .24):              # four paws, then all four in the air
                go(t + off, "step.emberjack.grass", rng.uniform(.8, 1.1), rng.uniform(-.1, .1))
            t += .42
        wind = np.tile(dec(M["sounds"]["wind.ride"]["files"][0]), 3)[:, :n(b - a)]
        place(x, wind * curve(b - a, (0, 0), (1.5, .7), (b - a - .3, .7), (b - a, 0)), a)
    go(.4, "emberjack.happy", .8); gallop(.8, 9.6)
    go(5.6, "snapper.alert", .6, .5); go(6.4, "snapper.idle", .8, -.4)
    go(8.0, "emberjack.charge"); go(8.15, "skill.charge"); go(9.5, "skill.charge.hit"); go(9.56, "snapper.defeat", .9, .3); go(9.8, "hit.defeat", 1, .4)
    place(x, dec(M["sounds"]["fire.trail"]["files"][0]) * curve(5, (0, 0), (.3, .8), (3, .6), (5, 0)), 8.3)
    go(10.6, "mount.leap_off"); go(11.3, "mount.leap_hit"); go(11.4, "snapper.hurt", .9, -.2)
    for at, who in ((12.4, .4), (15.6, -.4)):
        go(at, "snapper.windup", 1, who); go(at + .5, "snapper.bite", 1, who); go(at + .55, "hit.block", 1, who * .5)
    for at in (13.5, 14.1, 14.8, 16.8, 17.4):
        go(at, "swing.mace"); go(at + .17, "hit.flesh", 1, .1); go(at + .2, "snapper.hurt", .7, .1)
    go(15.1, "hit.defeat", 1, .2); go(18.2, "skill.quake"); go(18.5, "snapper.defeat", 1, -.3); go(18.75, "hit.defeat", 1, -.3)
    go(19.4, "ui.xp"); go(19.7, "ui.loot"); go(20.6, "ui.level_up")
    go(24.0, "player.whistle"); go(24.9, "emberjack.answer", .9, .5)
    gallop(25.5, 26.7); go(26.9, "mount.up"); go(27.3, "emberjack.happy"); gallop(27.6, 32)
    return x * curve(32, (0, 0), (.5, 1), (30, 1), (32, 0))


def reel():
    parts, at, times = [], 0.0, []
    for id, s in M["sounds"].items():
        if id.startswith("amb.") or s["loop"]:
            take = [dec(s["files"][0])[:, :n(4)] * curve(4, (0, 0), (.3, 1), (3.5, 1), (4, 0))]
        else:
            take = [dec(f) for f in s["files"][:3]]
        times.append((at, id))
        for t in take:
            parts += [t, np.zeros((2, n(.18)))]
        parts.append(np.zeros((2, n(.5))))
        at = sum(p.shape[1] for p in parts) / SR
    return np.concatenate(parts, axis=1), times


if __name__ == "__main__":
    to = Path(sys.argv[1]); to.mkdir(parents=True, exist_ok=True)
    write(scene(np.random.default_rng(3)), to / "play-scene.mp3")
    write(layers(80, 0, bed=[(0, 1), (80, 1)], lead=[(0, 1), (50, 1), (52, .55), (68, .55), (71, 1), (80, 1)],
                 ride=[(0, 0), (20, 0), (22, 1), (80, 1)], fight=[(0, 0), (50, 0), (51.5, 1), (68, 1), (71, 0), (80, 0)]), to / "marrow-ford-theme.mp3")
    x, times = reel()
    write(x, to / "every-sound.mp3")
    (to / "every-sound-times.txt").write_text("".join(f"{int(t // 60)}:{t % 60:04.1f}  {i}\n" for t, i in times))
