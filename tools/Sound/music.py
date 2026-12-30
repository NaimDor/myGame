"""
Writes the game's music: notes here, instruments from the FluidR3 sound font (MIT licence), mixed to seamless loops.
Usage: music.py OUTDIR [sound font]. Needs fluidsynth, ffmpeg, numpy, scipy, mido, pyloudnorm.
The match has two loops of the same length that play together: "sneak" always, "chase" on top while the human is awake.
"""
import sys, os, re, random, tempfile, subprocess, numpy as np, mido
from concurrent.futures import ThreadPoolExecutor
from dsp import *
FONT = sys.argv[2] if len(sys.argv) > 2 else '/usr/share/sounds/sf2/FluidR3_GM.sf2'
STEP = dict(C=0, D=2, E=4, F=5, G=7, A=9, B=11)
def pitch(s): m = re.match(r'([A-G])([#b]*)(-?\d)$', s); return 12 * (int(m[3]) + 1) + STEP[m[1]] + m[2].count('#') - m[2].count('b')

def line(text, start=0.0, vel=88, hold=0.9):
    """Notes as text: 'D4:.5 -:.5 F4+A4:1!' is a note, a rest and an accented chord, lengths in beats. Bars are split by |."""
    out, at = [], start
    for n, bar in enumerate(text.split('|')):
        begin = at
        for tok in bar.split():
            m = re.match(r'(.+?):([\d.]+)([!,]*)$', tok); d = float(m[2]); v = vel + 16 * m[3].count('!') - 18 * m[3].count(',')
            if m[1] != '-': out += [(at, d * hold, pitch(p), v) for p in m[1].split('+')]
            at += d
        assert abs(at - begin - 4) < 1e-6 or not bar.strip(), (n, bar, at - begin)
    return out

def moved(notes, beats=0, tones=0, louder=0): return [(a + beats, d, p + tones, v + louder) for a, d, p, v in notes]
def every(bars, pattern, start=0): return [(start + b * 4 + a, d, p, v) for b in bars for a, d, p, v in pattern]

def render(song, parts, bpm, beats, swing, loops=1, tail=0.0, seed=1):
    """parts: name -> (program, drum kit?, notes, pan, send), as loud as LEVELS says. Returns the dry mix and the sum sent to the reverb."""
    spb = 60 / bpm; total = beats * spb * loops + tail; tmp = tempfile.mkdtemp()
    def one(item):
        k, (name, (program, drums, notes, pan, send)) = item; rng = random.Random(seed * 100 + k); f = mido.MidiFile(ticks_per_beat=960); t = mido.MidiTrack(); f.tracks.append(t); ch = 9 if drums else 0
        ev = [(0, mido.MetaMessage('set_tempo', tempo=mido.bpm2tempo(bpm))), (0, mido.Message('program_change', channel=ch, program=program))]; loose = [(rng.gauss(0, 0.007), rng.randint(-6, 6)) for _ in notes]   # nobody plays perfectly, but every round is the same
        for L in range(loops):
            for (a, d, p, v), (jt, jv) in zip(notes, loose):
                w = a % 1; a2 = int(a) + (w / 0.5 * swing if w < 0.5 else swing + (w - 0.5) / 0.5 * (1 - swing)); s = max(0, (a2 + L * beats + jt / spb)); ev += [(s, mido.Message('note_on', channel=ch, note=p, velocity=max(1, min(127, v + jv)))), (s + max(0.05, d), mido.Message('note_off', channel=ch, note=p, velocity=0))]
        ev.sort(key=lambda e: (e[0], e[1].type == 'note_on')); last = 0
        for s, m in ev: tick = round(s * 960); t.append(m.copy(time=tick - last)); last = tick
        mid, wav = f'{tmp}/{k}.mid', f'{tmp}/{k}.wav'; f.save(mid); subprocess.run(['fluidsynth', '-ni', '-q', '-R', '0', '-C', '0', '-g', '0.6', '-r', str(SR), '-O', 'float', '-T', 'wav', '-F', wav, FONT, mid], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        x = load(wav); n = int(total * SR); x = np.pad(x, ((0, max(0, n - len(x))), (0, 0)))[:n]; x = x.mean(1, keepdims=True) * 0.6 + x * 0.4; a = (pan + 1) * np.pi / 4
        if name in ('bass', 'low', 'tuba', 'timpani'): m = high(low(x, 900), 60); top = max(1e-6, np.abs(m).max()); x = high(x, 55) * 0.8 + high(np.tanh(m * 3 / top), 180) * top * 0.35   # overtones, so a phone speaker can carry the low notes
        x = x * 10 ** ((LEVELS[song][name] - loudness(x)) / 20) * np.array([np.cos(a), np.sin(a)]) * 1.414; return x, x * send
    with ThreadPoolExecutor(8) as ex: res = list(ex.map(one, enumerate(parts.items())))
    return sum(r[0] for r in res), sum(r[1] for r in res)

def finish(dry, wet, target, ir, bright=2.5):
    x = dry + reverb(wet, ir)[:len(dry)]; x = high(x, 35); x = shelf(x, 2600, bright); x /= max(1e-9, np.sqrt((x ** 2).mean()) / 0.12); x = squeeze(x, 0.16, 2.0); x *= 10 ** ((target - loudness(x)) / 20); return limit(x)

def loop(parts, bpm, bars, swing, name, target, ir):
    beats = bars * 4; n = round(beats * 60 / bpm * SR); d, w = render(name, parts, bpm, beats, swing, loops=3); x = finish(d, w, target, ir)[n:2 * n]   # the middle round already has the echo of the one before it
    ogg(x, f'{OUT}/{name}.ogg'); return x

LEVELS = {   # loudness of every instrument before mixing, in LUFS: whoever has the tune is about 5 above the rest
    'music_sneak': dict(pizz=-23, bassoon=-28, clarinet=-24.5, vibes=-33, glock=-35, guitar=-30.5, bass=-26.5, kit=-30),
    'music_chase': dict(strings=-28, low=-32, brass=-26.5, tuba=-31, xylo=-31, timpani=-31, kit=-26),
    'music_menu': dict(vibes=-26, clarinet=-26, piano=-32, guitar=-32, pizz=-29, celesta=-34, bass=-28.5, kit=-34),
    'jingle_win': dict(brass=-22, xylo=-27, low=-27, timpani=-28, strings=-28, kit=-26), 'jingle_lose': dict(bone=-22, bassoon=-28, tuba=-27, pizz=-27, kit=-32),
    'sting_wake': dict(brass=-21, strings=-26, timpani=-24, kit=-25), 'sting_gold': dict(harp=-22, glock=-27, brass=-28), 'sting_end': dict(timpani=-23, brass=-23, kit=-26),
}

# ---- The theme: four bars of tiptoe, four bars of answer, then a lift to the major for the middle part ----
A = ('D4:.5 -:.5 F4:.5 -:.5 A4:.5 -:.5 G#4:.5 A4:.5! | -:1 A4:.5 G#4:.5 A4:.5 C5:.5 A4:1 | Bb4:.5 -:.5 A4:.5 -:.5 G4:.5 -:.5 F4:.5 E4:.5 | C#4:1 -:1 E4:.5 G4:.5 A4:.5! -:.5 |'
     'D4:.5 -:.5 F4:.5 -:.5 A4:.5 -:.5 G#4:.5 A4:.5! | Bb4:.5 D5:.5! -:1 Bb4:.5 G4:.5 D4:1 | E4:.5 -:.5 G#4:.5 -:.5 B4:.5 D5:.5 C#5:.5 A4:.5 | ')
END = 'D5:.5! -:.5 A4:.5 -:.5 D4:1 -:1'; TURN = 'D5:.5! -:.5 A4:.5 F4:.5 D4:.5 -:.5 C5:1'
B = ('A4:1.5 C5:.5 F5:1! E5:.5 D5:.5 | C5:1.5 Bb4:.5 G4:1 -:1 | A4:1.5 D5:.5 F5:1! E5:.5 D5:.5 | C#5:1.5 E5:.5 A4:1 -:1 |'
     'D5:1 F5:.5 D5:.5 Bb4:1 D5:1 | C5:1 F5:.5 C5:.5 A4:1 C5:1 | B4:.5 -:.5 B4:.5 D5:.5 G#4:1 B4:1 | A4:.5 C#5:.5 E5:.5 G5:.5 A5:1! -:1')
ANSWER = ('-:4 | -:2.5 E5:.5 F5:.5 E5:.5 | -:4 | -:1.5 A5:.5 G5:.5 E5:.5 C#5:1 | -:4 | -:1 G5:.5 F5:.5 D5:1 -:1 | -:4 | -:2 A5:.5 G#5:.5 A5:1!')
BASS_A = 'D2:1 A2:1 D2:1 A2:1 | C2:1 A2:1 C2:1 A1:1 | Bb1:1 F2:1 Bb1:1 B1:1 | A1:1 E2:1 A1:1 C#2:1 | D2:1 A2:1 D2:1 F2:1 | G2:1 D2:1 G1:1 A1:1 | E2:1 B1:1 A1:1 E2:1 | D2:1 A1:1 D2:.5 E2:.5 F2:.5 G2:.5'
BASS_B = 'F2:1 A2:1 C3:1 A2:1 | E2:1 G2:1 C2:1 E2:1 | D2:1 F2:1 A2:1 F2:1 | A1:1 C#2:1 E2:1 G2:1 | Bb1:1 D2:1 F2:1 D2:1 | A1:1 C2:1 F2:1 A2:1 | E2:1 G#2:1 B2:1 E2:1 | A2:1 G2:1 E2:1 C#2:1'
CH_A = ['D4+F4+A4', 'C4+F4+A4', 'D4+F4+Bb4', 'C#4+G4+A4', 'D4+F4+A4', 'D4+G4+Bb4', 'D4+E4+G#4/C#4+G4+A4', 'D4+F4+A4']; CH_B = ['C4+F4+A4', 'Bb3+E4+G4', 'D4+F4+A4', 'C#4+E4+G4', 'D4+F4+Bb4', 'C4+F4+A4', 'D4+E4+G#4', 'C#4+E4+A4']
def half(c, second): return c.split('/')[-1 if second else 0]   # 'one/two' changes chord in the middle of the bar
def chops(chords, start, vel=70): return line('|'.join(f'-:1 {half(c, 0)}:.25 -:.75 -:1 {half(c, 1)}:.25 -:.75' for c in chords), start, vel)
theme = lambda s, e=END, **k: line(A + e, s, **k)
KICK, SIDE, SNARE, CLAP, HAT, PEDAL, OPEN, RIDE, CRASH, TAMB, SHAKER, COWB, TRI = 36, 37, 38, 39, 42, 44, 46, 51, 49, 54, 70, 56, 81

def sneak():
    s = [0, 32, 64, 96]; ride = [(0, .4, RIDE, 62), (1, .4, RIDE, 74), (1.5, .3, RIDE, 50), (2, .4, RIDE, 60), (3, .4, RIDE, 76), (3.5, .3, RIDE, 52)]; feet = [(1, .2, PEDAL, 70), (3, .2, PEDAL, 74), (0, .3, KICK, 66), (2.5, .3, KICK, 48)]
    snaps = [(1, .2, SIDE, 58), (3, .2, SIDE, 66)]; shake = [(k * .5, .2, SHAKER, 44 if k % 2 else 30) for k in range(8)]; fill = [(2, .2, SNARE, 60), (2.5, .2, SNARE, 66), (3, .2, SNARE, 74), (3.5, .2, SNARE, 86)]
    return {
        'pizz':     (45, 0, theme(s[0]) + theme(s[1], TURN, vel=84) + theme(s[3], vel=94) + chops(CH_B, s[2], 64), -.25, .30),
        'bassoon':  (70, 0, moved(theme(s[0], hold=.55, vel=74), tones=-12) + moved(theme(s[1], TURN, hold=.55, vel=74), tones=-12) + moved(theme(s[3], hold=.55, vel=80), tones=-12), .22, .28),
        'clarinet': (71, 0, line(ANSWER, s[1], 74, .8) + line(B, s[2], 86, .96) + line(ANSWER, s[3], 80, .8), .10, .34),
        'vibes':    (11, 0, chops(CH_A, s[1], 56) + chops(CH_B, s[2], 52), .45, .40),
        'glock':    (9, 0, moved(line(ANSWER, s[3], 62, .5), tones=12), .40, .45),
        'guitar':   (26, 0, chops(CH_A, s[0], 66) + chops(CH_A, s[1], 66) + chops(CH_B, s[2], 66) + chops(CH_A, s[3], 70), -.45, .18),
        'bass':     (32, 0, line(BASS_A, s[0], 94, .8) + line(BASS_A, s[1], 94, .8) + line(BASS_B, s[2], 92, .92) + line(BASS_A, s[3], 98, .8), 0, .06),
        'kit':      (40, 1, every(range(4, 32), ride) + every(range(0, 32), feet) + every(range(0, 16), snaps) + every(range(24, 32), snaps) + every(range(8, 32), shake) + every([7, 15, 23, 31], fill) + [(0, 1, TRI, 60), (64, 2, CRASH, 62), (96, 2, CRASH, 70)], .08, .16),
    }

def chase():
    s = [0, 32, 64, 96]; roots = {'A': ['D', 'C', 'Bb', 'A', 'D', 'G', 'E', 'D'], 'B': ['F', 'E', 'D', 'A', 'Bb', 'A', 'E', 'A']}; P, L, S, T, X = [], [], [], [], []
    for sec, (form, chords) in enumerate([('A', CH_A), ('A', CH_A), ('B', CH_B), ('A', CH_A)]):
        for b, c in enumerate(chords):
            at = s[sec] + b * 4; both = [[pitch(p) for p in half(c, k).split('+')] for k in (0, 1)]; tones = both[0]; r = pitch(roots[form][b] + '2'); r = r if r < 44 else r - 12
            S += [(at + k * .5, .3, both[k // 4][(0, 2, 1, 2, 0, 2, 1, 2)[k]] + (12 if sec % 2 else 0), 98 if k % 4 == 0 else 78) for k in range(8)]; q = [r, r] if '/' not in c else [r, pitch('A2')]; L += [(at + k, .45, q[k // 2] + 7 * (k % 2) - (12 if k % 2 and q[k // 2] > 42 else 0), 92) for k in range(4)]
            hits = [0, 1.5] if b % 4 < 3 else [0, 1.5, 2.5, 3]; P += [(at + h, .35, t, 104 if h == 0 else 92) for h in hits for t in both[h >= 2]]; T += [(at, .5, r + (12 if r < 38 else 0), 96)] + ([(at + 3 + k * .25, .25, r + (12 if r < 38 else 0), 70 + k * 10) for k in range(4)] if b % 4 == 3 else [])
            if b % 2: X += [(at + 2 + k * .25, .2, t, 88) for k, t in enumerate([tones[2] + 24, tones[1] + 24, tones[2] + 24, tones[0] + 24, tones[1] + 24, tones[0] + 24, tones[2] + 12, tones[1] + 12])]
    beat = [(0, .3, KICK, 108), (1, .3, SNARE, 98), (2, .3, KICK, 104), (2.5, .3, KICK, 84), (3, .3, SNARE, 104)] + [(k * .5, .2, TAMB if k % 2 else HAT, 64 + 16 * (k % 2)) for k in range(8)]; roll = [(2 + k * .25, .2, SNARE, 66 + k * 7) for k in range(8)]
    return {
        'strings': (48, 0, S, -.35, .24), 'low':  (43, 0, [(a, d, p, v) for a, d, p, v in L], .15, .12), 'brass': (61, 0, P, .30, .28),
        'tuba':    (58, 0, [(a, d, p, v - 10) for a, d, p, v in L if a % 2 == 0], .05, .12), 'xylo': (13, 0, X, .50, .30), 'timpani': (47, 0, T, -.10, .30),
        'kit':     (0, 1, every(range(32), beat) + every([7, 15, 23, 31], roll) + [(x, 2, CRASH, 92) for x in s], .05, .14),
    }

def menu():
    """The same theme at home: slower, warm, brushes and vibraphone."""
    s = [0, 32, 64]; ride = [(0, .4, RIDE, 46), (1, .4, RIDE, 58), (1.5, .3, RIDE, 36), (2, .4, RIDE, 46), (3, .4, RIDE, 60), (3.5, .3, RIDE, 38)]; feet = [(1, .2, PEDAL, 56), (3, .2, PEDAL, 58), (0, .3, KICK, 46)]
    pad = lambda ch, at: [(at + b * 4 + 2 * k, 1.9, pitch(p), 46 - 6 * k) for b, c in enumerate(ch) for k in (0, 1) for p in half(c, k).split('+')]
    return {
        'vibes':    (11, 0, theme(s[0], hold=1.6, vel=78) + moved(line(ANSWER, s[2], 66, 1.4)), .20, .42), 'clarinet': (71, 0, line(B, s[1], 78, .97) + moved(theme(s[2], hold=.8, vel=72), tones=-12), -.10, .36),
        'piano':    (4, 0, pad(CH_A, s[0]) + pad(CH_B, s[1]) + pad(CH_A, s[2]), -.30, .30), 'guitar': (24, 0, chops(CH_A, s[0], 58) + chops(CH_B, s[1], 58) + chops(CH_A, s[2], 60), .40, .22),
        'pizz':     (45, 0, theme(s[2], vel=78), -.40, .34), 'celesta': (8, 0, moved(line(ANSWER, s[0], 54, .8)), .45, .50),
        'bass':     (32, 0, line(BASS_A, s[0], 84, .95) + line(BASS_B, s[1], 84, .95) + line(BASS_A, s[2], 86, .95), 0, .06), 'kit': (40, 1, every(range(24), ride) + every(range(24), feet) + [(32, 2, CRASH, 40), (64, 2, CRASH, 46)], .08, .18),
    }

def jingle(name, bpm, parts, beats, target, ir, swing=.5, tail=2.0):
    d, w = render(name, parts, bpm, beats, swing, 1, tail); x = finish(d, w, target, ir); n = np.nonzero(np.abs(x).max(1) > 0.002)[0][-1]; x = x[:n]; x[-4000:] *= np.linspace(1, 0, 4000)[:, None]; ogg(x, f'{OUT}/{name}.ogg'); return x

def jingles(ir):
    br = lambda t, v=104: line(t, 0, v, .85)
    win = {'brass': (61, 0, br('A4+D5+F#5:.5 A4+D5+F#5:.25 A4+D5+F#5:.25 B4+D5+G5:.5 A4+D5+F#5:.5 C#5+E5+A5:2! | D5+F#5+A5+D6:3! -:1'), .15, .30), 'xylo': (13, 0, br('-:2 A5:.25 B5:.25 C#6:.25 D6:.25 E6:.25 F#6:.25 G6:.25 A6:.25 | D6:.5! A6:.5 F#6:.5 D7:.5 -:2'), -.35, .32), 'low': (58, 0, br('D2:.5 -:.5 G2:.5 A2:.5 A1:1 C#2:1 | D2:3 -:1'), 0, .15),
           'timpani': (47, 0, br('D3:.5 -:.5 D3:.5 D3:.5 A2:.25 A2:.25 A2:.25 A2:.25 A2:.25 A2:.25 A2:.25 A2:.25 | D3:2! -:2'), -.1, .3), 'strings': (48, 0, br('D4+F#4+A4:2 E4+A4+C#5:2 | D4+F#4+A4+D5:3 -:1', 90), -.3, .3), 'kit': (0, 1, [(0, .3, KICK, 100), (1, .3, SNARE, 96), (4, 3, CRASH, 112), (4, .5, KICK, 116)] + [(2 + k * .25, .2, SNARE, 64 + 7 * k) for k in range(8)], 0, .2)}
    lose = {'bone': (57, 0, line('D4:1 C#4:1 C4:1 B3:.9 -:.1 | Bb3:3, -:1', 0, 96, .95), .05, .3), 'bassoon': (70, 0, line('F3:1 E3:1 Eb3:1 D3:1 | D3:3 -:1', 0, 84, .95), -.3, .3), 'tuba': (58, 0, line('-:4 | Bb1:1 -:.5 F1:.5 Bb1:1! -:1', 0, 92, .8), 0, .2), 'pizz': (45, 0, line('-:4 | -:1.5 F4:.5 D4:.5 Bb3:.5 -:1', 0, 92), .35, .35), 'kit': (40, 1, [(4, 1, KICK, 70), (6, .4, SIDE, 80)], 0, .2)}
    wake = {'brass': (61, 0, line('A3+D4+G#4+C5:.5! A3+D4+G#4+C5:1.5! -:2', 0, 112, .95), .1, .35), 'strings': (44, 0, line('D5+G#5+D6:2 -:2', 0, 112, 1), -.2, .35), 'timpani': (47, 0, line('D3:.25! D3:.25 D3:.25 D3:.25 D3:1! -:2', 0, 112), 0, .3), 'kit': (0, 1, [(0, 2, CRASH, 118), (.5, .5, KICK, 118), (0, .4, KICK, 112)], 0, .25)}
    gold = {'harp': (46, 0, [(k * .125, 1.5, p, 74 + k * 3) for k, p in enumerate([62, 66, 69, 73, 74, 78, 81, 85, 86, 90, 93, 97])], -.2, .5), 'glock': (9, 0, line('-:1.5 A6:.25 D7:1.25! -:1', 0, 92, 1), .3, .55), 'brass': (60, 0, line('-:1.5 D4+F#4+A4+C#5:1.5 -:1', 0, 78, 1), .1, .5)}
    end = {'timpani': (47, 0, line('D3:.25 D3:.25 D3:.5! -:3', 0, 108), 0, .3), 'brass': (61, 0, line('-:.5 D4+A4+D5:.5! -:3', 0, 108), .1, .3), 'kit': (0, 1, [(.5, 2, CRASH, 110), (.5, .4, KICK, 112)], 0, .25)}
    for a in [('jingle_win', 132, win, 8, -14), ('jingle_lose', 104, lose, 8, -16), ('sting_wake', 150, wake, 4, -12.5), ('sting_gold', 96, gold, 4, -15), ('sting_end', 126, end, 4, -14)]: jingle(*a, ir)

if __name__ == '__main__':
    OUT = sys.argv[1]; os.makedirs(OUT, exist_ok=True); small, big = room(0.9), room(1.7, 5, 6500)
    with ThreadPoolExecutor(4) as ex:
        jobs = [ex.submit(loop, sneak(), 128, 32, .62, 'music_sneak', -18, small), ex.submit(loop, chase(), 128, 32, .62, 'music_chase', -16.5, small), ex.submit(loop, menu(), 104, 24, .64, 'music_menu', -18.5, big), ex.submit(jingles, big)]
        for j in jobs: j.result()
    for f in sorted(os.listdir(OUT)):
        if f.endswith('.ogg') and re.match('music|jingle|sting', f): x = load(f'{OUT}/{f}'); print(f'{f:18} {len(x)/SR:7.3f} s  {loudness(x):6.1f} LUFS  peak {np.abs(x).max():.2f}  {os.path.getsize(f"{OUT}/{f}")//1024} KB')
