"""
Builds the game's sound effects from public-domain recordings (see CREDITS.md), a few synthesised voices and notes from the music's instruments.
Usage: effects.py OUTDIR PACKS, where PACKS holds the unpacked npm packages game-sound-effects (folder p1) and media-cut-workbench-sounds-sfx (p3).
A number at the end of a name marks variants; the game picks one at random.
"""
import sys, os, glob, wave
from concurrent.futures import ThreadPoolExecutor
from scipy.signal import resample_poly
from fractions import Fraction
from dsp import *
import music

def src(name, a=0.0, b=None, semis=0.0, gain=1.0, hp=None, lp=None, fade=0.02):
    """A piece of a recording, moved in pitch and speed together like a tape. Silence before the first sound is cut, so it plays at once."""
    f = (glob.glob(f'{PACKS}/p1/package/public/sounds/*/{name}.mp3') + glob.glob(f'{PACKS}/p3/package/audio/{name}-*.wav'))[0]; x = load(f).mean(1)[int(a * SR):None if b is None else int(b * SR)]
    if semis: q = Fraction(2 ** (-semis / 12)).limit_denominator(160); x = resample_poly(x, q.numerator, q.denominator)
    if hp: x = high(x, hp)
    if lp: x = low(x, lp)
    top = np.abs(x).max(); x = x[max(0, np.nonzero(np.abs(x) > top * 0.02)[0][0] - 40):np.nonzero(np.abs(x) > top * 0.004)[0][-1] + 1].copy(); n = min(len(x) // 2, int(fade * SR)); x[-n:] *= np.linspace(1, 0, n) ** 2; x[:32] *= np.linspace(0, 1, 32); return x / np.abs(x).max() * gain

def mix(*layers):
    """Layers are sounds or (seconds, sound)."""
    L = [(0, l) if isinstance(l, np.ndarray) else l for l in layers]; out = np.zeros(max(int(t * SR) + len(x) for t, x in L))
    for t, x in L: i = int(t * SR); out[i:i + len(x)] += x
    return out

def notes(program, text, bpm=240, gain=1.0, ring=0.8, drums=0):
    music.LEVELS['fx'] = {'n': -20}; bars = text.count('|') + 1; x = music.render('fx', {'n': (program, drums, music.line(text, 0, 100, 1), 0, 0)}, bpm, bars * 4, .5, 1, ring)[0].mean(1); on = np.nonzero(np.abs(x) > 0.004)[0]; x = x[max(0, on[0] - 60):on[-1]]; n = min(len(x), int(.15 * SR)); x[-n:] *= np.linspace(1, 0, n); return x / np.abs(x).max() * gain

def voice(points, seconds, trill=0.0, rough=0.10, seed=0, gain=1.0, mouth=(1150, 2700)):
    """A small animal's voice: a buzzing throat through two mouth resonances. points are (time 0-1, Hz); trill chops it like a raccoon's chitter."""
    rng = np.random.default_rng(seed); n = int(seconds * SR); t = np.arange(n) / SR; f = np.interp(t / seconds, [p[0] for p in points], [p[1] for p in points]) * (1 + 0.012 * np.sin(2 * np.pi * 9 * t) + 0.02 * low(rng.standard_normal(n), 30) * 8); ph = np.cumsum(f) / SR * 2 * np.pi; x = np.zeros(n)
    for k in range(1, 26):
        h = f * k; form = sum(np.exp(-((h - m) / (260 + 0.16 * m)) ** 2) * w for m, w in zip(mouth, (1.0, .6))) + 0.05; x += np.sin(ph * k + rng.uniform(0, 6)) * form / k ** 0.45 * (h < 15000)
    x += high(rng.standard_normal(n), 1500) * rough * np.abs(x).max(); env = np.minimum(1, t / 0.012) * np.minimum(1, (seconds - t) / (seconds * .35)) ** 1.3
    if trill: env *= 0.18 + 0.82 * np.clip(np.sin(2 * np.pi * trill * t * (1 + .06 * np.sin(t * 13))) * 1.6 + .4, 0, 1)
    x = low(x * env, 9000); return x / np.abs(x).max() * gain

def squeak(seed):
    r = np.random.default_rng(seed); k = r.uniform(.94, 1.08); up = voice([(0, 700 * k), (.25, 1500 * k), (1, 1750 * k)], .13, 0, .05, seed, 1, (1900, 3900)); down = voice([(0, 1650 * k), (.3, 1850 * k), (1, 950 * k)], .21, 0, .07, seed + 9, .8, (1700, 3600)); return mix(up, (.16, down))

def looped(x, seconds, overlap=2.0):
    """Cuts a stretch of sound whose end melts into its start."""
    n, o = int(seconds * SR), int(overlap * SR); x = np.tile(x, (int(np.ceil((n + o) / len(x))),) + (1,) * (x.ndim - 1))[:n + o].copy(); w = np.sqrt(np.linspace(0, 1, o)); w = w[:, None] if x.ndim > 1 else w; x[:o] = x[:o] * w + x[n:n + o] * w[::-1]; return x[:n]

def level(x, db):
    """Sets the loudest 60 ms to db, then catches peaks."""
    n = int(.06 * SR); p = np.pad(x, (0, max(0, n - len(x)))); r = np.sqrt(uniform_filter1d(p ** 2, n, mode='constant').max()); return limit((x * 10 ** (db / 20) / max(r, 1e-9))[:, None], .92)[:, 0]

def recipes():
    R = {}; put = lambda name, db, make: R.__setitem__(name, (db, make)); S, V, N = src, voice, notes
    # Buttons
    put('ui_tap', -20, lambda: mix(S('pop-4', gain=.8, semis=3), N(12, 'D5:1 -:3', gain=.6, ring=.2))); put('ui_back', -21, lambda: mix(S('pop-4', gain=.8, semis=-3), N(12, 'A4:1 -:3', gain=.6, ring=.2))); put('ui_no', -20, lambda: N(45, 'C#4:.5 C4:1 -:2.5', 300, ring=.2))
    put('ui_buy', -15, lambda: mix(S('cash-1', gain=.8), (.10, S('107', gain=.45, semis=2)), (.12, N(9, 'D6:.5 F#6:.5 A6:.5 D7:1.5 -:1', 300, .5)))); put('ui_wear', -18, lambda: mix(S('cloth2', gain=.8), (.06, N(12, 'A4:.5 D5:.5 F#5:1 -:2', 360, .6, .3)))); put('ui_pick', -17, lambda: mix(S('pop-1', gain=.7), N(12, 'D5:.5 A5:1 -:2.5', 360, .6, .3)))
    put('count', -15, lambda: mix(N(12, 'D5:1 -:3', gain=.9, ring=.4), S('099', .30, .42, 3, .4))); put('go', -12, lambda: mix(N(12, 'D5+A5+D6:2 -:2', gain=.8), S('bicycle_horn-1', gain=.35, semis=2), S('tambourine-1', gain=.3)))
    # Loot, each with its own feel. The bright "pop" is separate, because the game raises its pitch with every item you stack.
    put('grab_pop', -19, lambda: mix(S('pop-5', gain=.7, semis=2), N(12, 'D5:1 -:3', gain=.75, ring=.25)))
    put('grab0', -19, lambda: S('eat-4', .10, .34, 1, 1, 300)); put('grab1', -20, lambda: mix(S('squish-5', gain=.7, semis=2), S('handleSmallLeather2', gain=.6))); put('grab2', -20, lambda: mix(S('chain-4', gain=.8, semis=2), (.05, N(9, 'A6:1 -:3', gain=.35, ring=.3)))); put('grab3', -18, lambda: mix(S('porcelain-1', gain=.8), (.04, S('squish-4', gain=.6, semis=-2)))); put('grab4', -18, lambda: mix(S('porcelain-5', gain=.7), S('impactGlass_light_001', gain=.4)))
    put('grab5', -17, lambda: mix(S('impactPlank_medium_001', gain=.9), S('dropLeather', gain=.6), (.07, S('spaceTrash1', 0, .25, 4, .15, 800)))); put('grab6', -15, lambda: mix(S('impactTin_medium_002', gain=.8), S('impactBell_heavy_001', gain=.5, semis=5), (.08, N(9, 'D6:.5 A6:.5 D7:1 -:2', 360, .5))))
    put('take', -17, lambda: mix(S('cloth4', gain=.5), S('pop-2', gain=.5), (.03, N(12, 'A4:.5 E5:.5 A5:1 -:2', 420, .7, .3))))
    # Banking: lid, coins and a tune that grows with the haul
    can = lambda g=1.0: mix(S('impactTin_medium_000', gain=.8 * g), (.05, S('impactMetal_light_002', gain=.35 * g)))
    put('bank0', -16, lambda: mix(can(), (.05, S('103', gain=.5)), (.06, N(12, 'D5:.5 F#5:.5 A5:1 -:2', 400, .7, .4)))); put('bank1', -14, lambda: mix(can(), (.05, S('107', gain=.55)), (.06, N(12, 'D5:.5 F#5:.5 A5:.5 D6:.5 F#6:1 -:1', 400, .7, .5)), (.30, N(9, 'D7:1 -:3', gain=.3))))
    put('bank2', -12, lambda: mix(can(), (.04, S('107', gain=.6)), (.45, S('107', gain=.5, semis=2)), (.06, N(12, 'D5:.5 F#5:.5 A5:.5 D6:.5 F#6:.5 A6:.5 D7:1', 400, .7, .5)), (.35, N(61, 'D4+F#4+A4+D5:1.5 -:2.5', 200, .4)), (.40, S('144', gain=.4)))); put('bank_other', -22, lambda: mix(can(.8), (.05, S('103', gain=.5))))
    # Running and fighting
    put('dash0', -17, lambda: S('003', gain=1, semis=3, hp=200)); put('dash1', -17, lambda: S('001', gain=1, semis=1, hp=200)); put('throw0', -18, lambda: S('008', gain=1, semis=4, hp=250)); put('throw1', -18, lambda: S('009', gain=1, semis=5, hp=250))
    for i in range(3): put(f'tackle{i}', -12, lambda i=i: mix(S(f'impactPunch_medium_00{i}', gain=.9, semis=1), S(f'impactSoft_heavy_00{i}', gain=.6), (.02, S('099', .30, .55, 2 * i, .5)), (.05, S('spring-3', gain=.25, semis=3))))
    for i in range(2): put(f'pillow{i}', -14, lambda i=i: mix(S(f'impactSoft_heavy_00{i + 3}', gain=1), (.01, S(f'cloth{i + 1}', gain=.7)), (.04, S('wing_flap-1', gain=.35))))
    for i in range(2): put(f'splat{i}', -13, lambda i=i: mix(S('squish-2', .10, None, -1 + 2 * i, .9), S('impactSoft_medium_001', gain=.6), (.05, S('splash-5', gain=.45, semis=-1 + 2 * i))))
    put('sock', -15, lambda: mix(S('impactSoft_medium_002', gain=.5), S(f'hiss-1', gain=.7, semis=-7), (.03, S('squish-3', gain=.5, semis=-5)))); [put(f'squeak{i}', -14, lambda i=i: squeak(i + 1)) for i in range(3)]
    put('pots', -10, lambda: mix(S('metalPot1', gain=.9), S('impactMetal_heavy_001', gain=.6), (.13, S('metalPot3', gain=.8, semis=-2)), (.24, S('dishes-3', gain=.6)), (.33, S('clang-3', gain=.5, semis=-2)), (.52, S('impactTin_medium_003', gain=.6, semis=2)), (.70, S('impactMetal_medium_001', gain=.4)), (.84, S('impactMetal_light_001', gain=.25))))
    put('slip', -13, lambda: mix(S('092', .22, .58, 5, .7), (.24, S('impactSoft_heavy_001', gain=1)), (.25, S('impactPunch_medium_003', gain=.6)), (.29, S('spring-1', gain=.25, semis=3)))); put('glue', -15, lambda: mix(S('squish-1', gain=.9, semis=-5), (.22, S('squish-3', gain=.8, semis=-7)), (.55, S('squish-5', gain=.4, semis=-3)))); put('fake', -13, lambda: mix(S('091', .15, None, 5, .6), (.10, S('spring-1', gain=.6, semis=2)), (.30, S('spring-2', gain=.6)), S('impactWood_light_001', gain=.5)))
    put('set', -19, lambda: mix(S('impactSoft_medium_000', gain=.8, semis=2), (.04, S('metalLatch', gain=.4, semis=3)))); [put(f'drop{i}', -19, lambda i=i: mix(S(f'impactWood_light_00{i}', gain=.8, semis=2), (.09, S(f'impactPlate_light_00{i}', gain=.4)), (.17, S(f'impactWood_light_00{i + 1}', gain=.35, semis=4)))) for i in range(3)]
    # Feet
    for i in range(5):
        for floor, f, s in (('wood', 'wood', 1), ('tile', 'concrete', 2), ('carpet', 'carpet', 1), ('grass', 'grass', 1)): put(f'step_{floor}{i}', -27, lambda i=i, f=f, s=s: mix(S(f'footstep_{f}_00{i}', 0, .22, s, 1, 140), S(f'impactSoft_medium_00{i}', semis=3, gain=.45, hp=110, lp=1400)))   # the second is the soft pad of the paw
        put(f'slipper{i}', -17, lambda i=i: mix(S(f'footstep_carpet_00{i}', gain=.8, semis=-3), S(f'impactSoft_medium_00{i}', gain=.7, semis=-4, lp=900))); put(f'dogstep{i}', -23, lambda i=i: mix(S(f'footstep_concrete_00{i}', 0, .16, 4, .8, 250), (.035, S(f'footstep_wood_00{i}', 0, .16, 4, .6, 250))))
    # The human
    air = dict(hp=70, lp=5200, fade=.25); put('snore0', -19, lambda: mix(S('snore-3', 3.05, 4.35, -1, 1, **air), (1.75, S('snore-3', .65, 2.05, -1, .35, hp=400, lp=6000, fade=.6)))); put('snore1', -19, lambda: mix(S('snore-2', 1.45, 3.0, 0, 1, **air), (1.85, S('snore-3', .65, 2.05, 1, .35, hp=400, lp=6000, fade=.6)))); put('snore2', -19, lambda: mix(S('snore-3', 3.05, 4.35, 1, 1, **air), (1.7, S('snore-3', .65, 2.05, 1, .4, hp=400, lp=6000, fade=.6))))
    put('snort', -17, lambda: S('snore-2', .08, .72, 1, 1, **air)); put('gasp', -13, lambda: S('gasp-1', gain=1, semis=-6)); put('grumble0', -16, lambda: S('zombie-3', gain=1, semis=2)); put('grumble1', -16, lambda: S('zombie-5', gain=1, semis=1)); put('yawn', -18, lambda: mix(S('gasp-2', gain=.7, semis=-9, lp=3500), (.65, S('breath-1', gain=.4, semis=-5))))
    put('human_fall', -11, lambda: mix(S('092', .22, .62, 1, .6), (.33, S('impactSoft_heavy_002', gain=1, semis=-4)), (.33, S('impactPlank_medium_002', gain=.8, semis=-4)), (.40, S('zombie-5', 0, .4, 0, .6)), (.55, S('dishes-2', gain=.35)))); put('caught', -12, lambda: mix(S('slap-1', gain=.7), S('impactSoft_heavy_000', gain=.8), (.08, S('092', gain=.6, semis=-1)), (.10, S('cloth1', gain=.5))))
    put('heart', -17, lambda: S('heartbeat-1', .18, .55, 3, 1)); put('tick0', -17, lambda: S('clock_tick-4', gain=1, semis=2)); put('tick1', -17, lambda: S('clock_tick-4', gain=1, semis=-1))
    # The dog, then the raccoons: happy, hurt, effort, scared
    for i in range(5): put(f'bark{i}', -13, lambda i=i: mix(S(f'dog-{i + 1}', gain=1, semis=-1), S(f'dog-{i + 1}', gain=.4, semis=-6, lp=900)))
    put('dog_bite', -13, lambda: mix(S('dog-2', gain=.7, semis=-3), (.05, S('eat-4', .10, .34, -3, .7)), (.05, S('impactPunch_medium_002', gain=.7)))); put('dog_yelp', -14, lambda: mix(V([(0, 700), (.2, 1350), (1, 620)], .26, 0, .06, 4), (.30, V([(0, 650), (.25, 1100), (1, 560)], .30, 0, .06, 5, .7))))
    for i in range(3):
        j = 1 + .06 * (i - 1); put(f'voice_happy{i}', -19, lambda i=i, j=j: mix(V([(0, 620 * j), (1, 980 * j)], .13, 30, .06, 10 + i), (.15, V([(0, 820 * j), (.5, 1240 * j), (1, 1120 * j)], .20, 34, .06, 20 + i)))); put(f'voice_hurt{i}', -16, lambda i=i, j=j: V([(0, 900 * j), (.12, 1500 * j), (.5, 1150 * j), (1, 560 * j)], .36, 22, .14, 30 + i))
        put(f'voice_go{i}', -20, lambda i=i, j=j: V([(0, 560 * j), (.4, 860 * j), (1, 700 * j)], .15, 0, .12, 40 + i)); put(f'voice_scared{i}', -18, lambda i=i, j=j: V([(0, 900 * j), (.3, 1250 * j), (.6, 1050 * j), (1, 1300 * j)], .55, 26, .12, 50 + i))
    put('owl', -24, lambda: S('owl-2', gain=1, hp=200, lp=3000, fade=.3))
    return R

def ambience():
    """Two stereo loops: the garden at night and the sleeping house."""
    def st(name, a=0, b=None, hp=60, lp=9000): f = glob.glob(f'{PACKS}/p1/package/public/sounds/*/{name}.mp3')[0]; x = low(high(load(f), hp), lp)[int(a * SR):None if b is None else int(b * SR)]; return x / np.sqrt((x ** 2).mean())
    far = lambda x, s: x + np.roll(x[:, ::-1], int(s * SR), 0) * .5
    garden = far(looped(st('crickets-2', .3, 14.6, 900), 24), 5.3) + far(looped(st('crickets-4', 0, None, 1500), 24), 8.1) * .35 + looped(st('wind-4', .5, 14.5, 80, 1200), 24) * .45
    clock = st('clock_tick-2', 0, 3.23, 300, 6000); period = 2.0; tick = np.zeros((int(24 * SR), 2)); ticks = [clock[int(k * 1.0 * SR):int((k * 1.0 + .22) * SR)] for k in (0, 1)]
    for k in range(24): t = ticks[k % 2] * np.linspace(1, 0, len(ticks[k % 2]))[:, None]; i = int(k * period / 2 * SR); tick[i:i + len(t)] += t[:len(tick) - i]
    house = looped(st('fridge-1', .2, None, 45, 700), 24) * .5 + tick * .30
    for name, x, db in (('amb_garden', garden, -33), ('amb_house', house, -36)): x = x * 10 ** ((db - loudness(x)) / 20); ogg(limit(x), f'{OUT}/{name}.ogg', 4)

def save(name, x):
    with wave.open(f'{OUT}/{name}.wav', 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.clip(x, -1, 1) * 32767).astype('<i2').tobytes())

if __name__ == '__main__':
    OUT, PACKS = sys.argv[1], sys.argv[2]; os.makedirs(OUT, exist_ok=True)
    def one(kv): name, (db, make) = kv; save(name, level(make(), db)); return name
    with ThreadPoolExecutor(8) as ex: a = ex.submit(ambience); done = list(ex.map(one, recipes().items())); a.result()
    print(len(done), 'effects', sum(os.path.getsize(f'{OUT}/{n}.wav') for n in done) // 1024, 'KB')
