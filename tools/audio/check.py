"""Measure the finished OGG files, not the samples that went in. Exit code 1 if anything is out of bounds.
These checks catch clicks, clipping, late hits, bad loops and wrong levels. They cannot say whether a sound is pleasant.

  python3 tools/audio/check.py [-v]"""
import json, subprocess, sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
sys.path.insert(0, str(Path(__file__).parent))
import numpy as np
from build import OUT, THEMES, manifest
from catalog import SOUNDS
from dsp import SR, filt, loudness, n

bad = []


def need(ok, what):
    if not ok:
        bad.append(what)


def decode(rel):
    info = subprocess.run(["ffprobe", "-v", "error", "-show_entries", "stream=channels,sample_rate,codec_name,duration_ts", "-of", "csv=p=0", str(OUT / rel)],
                          capture_output=True, text=True, check=True).stdout.strip().split(",")
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", str(OUT / rel), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    need(info[0] == "vorbis" and int(info[1]) == SR, f"{rel}: format {info}")
    return np.frombuffer(raw, "<f4").reshape(-1, int(info[2])).T.astype(float)[:, :int(info[3])]      # the file says where it ends; the last block may run past it


def envelope(x, ms=5):
    w = n(ms / 1000)
    m = x.shape[1] // w * w
    return np.sqrt((x[:, :m].reshape(len(x), -1, w) ** 2).mean(axis=(0, 2)))


def centroid(x):
    p = np.abs(np.fft.rfft(x.sum(axis=0))) ** 2
    return (p * np.fft.rfftfreq(x.shape[1], 1 / SR)).sum() / p.sum()


def seam(x):
    """Step across the loop point against the largest step nearby: above 1 would be a click."""
    near = np.abs(np.diff(np.concatenate([x[:, -2000:], x[:, :2000]], axis=1), axis=1))
    at = near[:, 1999].max()
    return at / np.delete(near, 1999, axis=1).max()


want = manifest()
have = json.loads((OUT / "manifest.json").read_text())
need(want == have, "manifest.json is stale: run build.py")
listed = [f for s in have["sounds"].values() for f in s["files"]] + [f for m in have["music"].values() for f in m["layers"].values()]
on_disk = sorted(str(p.relative_to(OUT)) for p in OUT.rglob("*.ogg"))
need(sorted(listed) == on_disk, f"files and manifest differ: {set(listed) ^ set(on_disk)}")
with ThreadPoolExecutor(4) as pool:
    audio = dict(zip(on_disk, pool.map(decode, on_disk)))

rows, tone_of = [], {}
IMPACT = ("hit.", "step.", "mount.leap_hit", "skill.quake", "skill.charge.hit", "skill.headbutt.hit", "bruiser.slam", "spitter.splat", "mother.ring", "mother.splat", "ui.move", "ui.accept")
for id, s in SOUNDS.items():
    takes = [audio[f] for f in have["sounds"][id]["files"]]
    for i, x in enumerate(takes):
        name = f"{id}.{i + 1}"
        peak, loud, e = np.abs(x).max(), loudness(x), envelope(x)
        onset = np.argmax(e > e.max() * .25) * 5
        rows.append((name, x.shape[1] / SR, loud, peak, onset, centroid(x)))
        need(peak < .97, f"{name}: peak {peak:.2f}")
        need(abs(loud - s.lufs) < 1.5, f"{name}: loudness {loud:.1f}, wanted {s.lufs}")
        need(np.abs(x.mean(axis=1)).max() < .004, f"{name}: DC offset")
        need(s.range == 0 or len(x) == 1, f"{name}: placed sounds must be mono")
        if s.loop:
            need(seam(x) < 1, f"{name}: loop seam {seam(x):.2f}")
        else:
            need(np.abs(x[:, -30:]).max() < .02, f"{name}: ends abruptly at {np.abs(x[:, -30:]).max():.3f}")
        if id.startswith(IMPACT):
            need(onset <= 15, f"{name}: hit starts {onset} ms late")
            small = loudness(filt(x, "hp", 300)) - loud
            need(small > -12, f"{name}: loses {-small:.0f} dB on small speakers")
        if s.tell:
            need(abs(x.shape[1] / SR - s.tell) < .025,          # the encoder may pad the end with silence
                 f"{name}: length is not the wind-up")
            # smoothed over 60 ms: a pulsed growl has many local peaks
            k = np.convolve(e, np.ones(12) / 12, "same")
            top = np.argmax(k) * .005
            need(top > .6 * s.tell, f"{name}: loudest at {top:.2f} s of a {s.tell} s wind-up")
    for a in range(len(takes)):
        for b in range(a):
            m = min(takes[a].shape[1], takes[b].shape[1])
            c = np.corrcoef(takes[a][0, :m], takes[b][0, :m])[0, 1]
            need(c < .98, f"{id}: takes {a + 1} and {b + 1} are the same")
    tone_of[id] = np.mean([centroid(x) for x in takes])

# Mounts sound bright and foes sound dark. Whose voice is whose is read from the game's own content.
DATA = OUT.parents[1] / "data"
mounts = tuple(m["id"].split(".")[1] + "." for p in DATA.glob("mounts/**/*.json") if (d := json.loads(p.read_text()))["kind"] == "mount" for m in d["items"])
voices = {e.get("voice", "snapper") for p in DATA.glob("enemies/**/*.json") if (d := json.loads(p.read_text()))["kind"] == "enemy" for e in d["items"]}
BIG = ("cragram.", "pondback.")
friend = min(v for k, v in tone_of.items() if k.startswith(mounts) and not k.startswith(BIG) and not k.endswith((".idle", ".beat")))
foe = max(v for k, v in tone_of.items() if k.split(".")[0] in voices and (k.endswith(".alert") or SOUNDS[k].tell))
# These two are big enough to be low, but what they say to you must still stand clear of a threat.
for beast in BIG:
    low = min(v for k, v in tone_of.items() if k.startswith(beast) and k.split(".")[1] in ("happy", "answer", "hurt", "retreat"))
    need(low > foe, f"{beast[:-1].title()} ({low:.0f} Hz) and foes ({foe:.0f} Hz) overlap in tone")
need(friend > foe, f"Mounts ({friend:.0f} Hz) and foes ({foe:.0f} Hz) overlap in tone")

for source in THEMES:
    theme = next(iter(source.MANIFEST))
    layers = {k: audio[f] for k, f in have["music"][theme]["layers"].items()}
    size = round(source.LENGTH * SR)
    for k, x in layers.items():
        need(x.shape == (2, size), f"{theme} {k}: {x.shape}, wanted {size} samples")
        need(seam(x) < 1, f"{theme} {k}: loop seam {seam(x):.2f}")
        need(np.abs(x).max() < .97, f"{theme} {k}: peak")
        rows.append((f"{theme}.{k}", size / SR, loudness(x, 3), np.abs(x).max(), 0, centroid(x)))
    for mix in (("bed", "lead"), ("bed", "lead", "ride"), ("bed", "lead", "ride", "fight")):
        total = sum(layers[k] for k in mix)
        rows.append((" + ".join(mix), size / SR, loudness(total, 3), np.abs(total).max(), 0, centroid(total)))
        need(np.abs(total).max() * 10 ** (-6 / 20) < 1, f"{theme} {mix}: clips even with the Music bus at -6 dB")

if "-v" in sys.argv:
    for r in rows:
        print("%-32s %6.2fs %6.1f LUFS  peak %.2f  onset %3d ms  centre %5.0f Hz" % r)
    print(f"friend lowest {friend:.0f} Hz, foe highest {foe:.0f} Hz")
print(f"{len(on_disk)} files, {len(bad)} problems")
print("\n".join(bad))
sys.exit(bool(bad))
