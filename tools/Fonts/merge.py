"""Makes the game's one font: Lilita One (Latin), Rubik (Cyrillic), Fredoka (Hebrew) and Lalezar (Arabic), all under the SIL Open Font License.

    pip install fonttools uharfbuzz skia-pathops;  python3 merge.py FOLDER_WITH_THE_FOUR_FONTS

One font means that any phone can draw any friend's name. Unity's text drawing doesn't join Arabic letters, so each joined shape gets
its own character (Unicode's "presentation forms"), and Script.cs in the rules package picks them.
"""
import io, pathlib, sys
import uharfbuzz as hb
from fontTools.misc.transform import Transform
from fontTools.pens.boundsPen import BoundsPen
from fontTools.pens.recordingPen import DecomposingRecordingPen
from fontTools.pens.transformPen import TransformPen
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import OverlapMode, instantiateVariableFont

src = pathlib.Path(sys.argv[1]); root = pathlib.Path(__file__).resolve().parents[2]; out = root / "Unity/Assets/Resources/UI/RaccoonRush.ttf"
base = TTFont(src / "LilitaOne-Regular.ttf"); cmap = dict(base.getBestCmap()); order = base.getGlyphOrder()[:]

def add(code, name, pen, width):
    order.append(name); base["glyf"].glyphs[name] = pen.glyph(); base["hmtx"].metrics[name] = (max(0, round(width)), 0); cmap[code] = name

def draw(glyphs, pieces, t):
    pen = TTGlyphPen(None)
    for g, x, y in pieces: whole = DecomposingRecordingPen(glyphs); glyphs[g].draw(whole); whole.replay(TransformPen(pen, t.translate(x, y)))
    return pen

def take(font, codes, sx, sy):
    glyphs, names = font.getGlyphSet(), font.getBestCmap(); k = 1000 / font["head"].unitsPerEm
    for c in codes:
        if c in cmap: continue
        n = names[c]; add(c, f"uni{c:04X}", draw(glyphs, [(n, 0, 0)], Transform(sx * k, 0, 0, sy * k, 0, 0)), glyphs[n].width * sx * k)

rubik = instantiateVariableFont(TTFont(src / "Rubik.ttf"), {"wght": 850}, overlap=OverlapMode.REMOVE); take(rubik, [0x401, 0x451, *range(0x410, 0x450), 0x404, 0x454, 0x406, 0x456, 0x407, 0x457, 0x490, 0x491], 0.90, 1.0)
fredoka = instantiateVariableFont(TTFont(src / "Fredoka.ttf"), {"wght": 700, "wdth": 100}, overlap=OverlapMode.REMOVE); take(fredoka, [*range(0x5D0, 0x5EB), 0x20AA], 1.10, 1.10)

# Arabic. First character, and whether the letter joins on both sides (4 shapes), only to the one before (2) or not at all (1).
LETTERS = {0x621: (0xFE80, 1), 0x622: (0xFE81, 2), 0x623: (0xFE83, 2), 0x624: (0xFE85, 2), 0x625: (0xFE87, 2), 0x626: (0xFE89, 4), 0x627: (0xFE8D, 2), 0x628: (0xFE8F, 4), 0x629: (0xFE93, 2),
           **{0x62A + i: (0xFE95 + 4 * i, 4) for i in range(5)}, **{0x62F + i: (0xFEA9 + 2 * i, 2) for i in range(4)}, **{0x633 + i: (0xFEB1 + 4 * i, 4) for i in range(8)},
           **{0x641 + i: (0xFED1 + 4 * i, 4) for i in range(7)}, 0x648: (0xFEED, 2), 0x649: (0xFEEF, 2), 0x64A: (0xFEF1, 4)}
LIGATURES = {0x622: 0xFEF5, 0x623: 0xFEF7, 0x625: 0xFEF9, 0x627: 0xFEFB}
data = (src / "Lalezar-Regular.ttf").read_bytes(); lalezar = TTFont(io.BytesIO(data)); glyphs = lalezar.getGlyphSet(); names = lalezar.getGlyphOrder(); shaper = hb.Font(hb.Face(data)); k = 1.22
def shape(text):
    """Pieces and width of one letter, drawn as if its neighbours were there."""
    b = hb.Buffer(); b.add_str(text); b.guess_segment_properties(); b.direction = "rtl"; b.script = "Arab"; hb.shape(shaper, b); x = 0; pieces = []
    for i, p in zip(b.glyph_infos, b.glyph_positions):
        n = names[i.codepoint]
        if text[i.cluster] != "\u200d" and n != "space": pieces.append((n, x + p.x_offset, p.y_offset))
        x += p.x_advance
    return pieces, x
def arabic(code, text): pieces, w = shape(text); assert pieces and not any(n == ".notdef" for n, _, _ in pieces), hex(code); add(code, f"uni{code:04X}", draw(glyphs, pieces, Transform(k, 0, 0, k, 0, 0)), w * k)
J = "\u200d"
for letter, (first, shapes) in LETTERS.items():
    c = chr(letter); arabic(letter, c)
    for i, text in enumerate([c, J + c, c + J, J + c + J][:shapes]): arabic(first + i, text)
for alef, first in LIGATURES.items(): arabic(first, "\u0644" + chr(alef)); arabic(first + 1, J + "\u0644" + chr(alef))
for c in (0x60C, 0x61B, 0x61F, 0x640): arabic(c, chr(c))

base.setGlyphOrder(order); base["glyf"].glyphOrder = order
for t in base["cmap"].tables:
    if t.isUnicode(): t.cmap = dict(cmap) if t.format != 0 else t.cmap
for name in order:   # left edges, for renderers that use them
    pen = BoundsPen(base.getGlyphSet()); base.getGlyphSet()[name].draw(pen); w, _ = base["hmtx"].metrics[name]; base["hmtx"].metrics[name] = (w, round(pen.bounds[0]) if pen.bounds else 0)
for tag in ("GSUB", "GPOS", "GDEF", "kern", "DSIG", "hdmx", "VDMX", "LTSH", "fpgm", "prep", "cvt ", "gasp", "FFTM"):
    if tag in base: del base[tag]
for g in base["glyf"].glyphs.values(): g.expand(base["glyf"]); g.removeHinting()
rec = base["name"]; notice = "; ".join([rec.getDebugName(0), rubik["name"].getDebugName(0), fredoka["name"].getDebugName(0), lalezar["name"].getDebugName(0)])
rec.names = []   # "Lilita One" is a reserved name, so a changed version must be called something else
for i, s in {0: notice, 1: "Raccoon Rush", 2: "Regular", 3: "RaccoonRush-1", 4: "Raccoon Rush", 5: "Version 1.0", 6: "RaccoonRush-Regular", 13: "This Font Software is licensed under the SIL Open Font License, Version 1.1.", 14: "https://openfontlicense.org"}.items(): rec.setName(s, i, 3, 1, 0x409); rec.setName(s, i, 1, 0, 0)
base["OS/2"].recalcUnicodeRanges(base); base.save(out); print(out.name, out.stat().st_size, "bytes,", len(order), "glyphs,", len(cmap), "characters")
