#!/usr/bin/env python3
"""Menu Module's icon: a settings screen in the look of the game's orange terminals, with the last tab lit.

  make_icon.py <out.png>

Drawn from nothing but lines and rectangles (no game art), at four times the size and reduced to 256 px; the
screen look (glow, scan lines, dark corners, a slight colour fringe) is put on at the end, as on Radiowave's icon.
"""
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

out = sys.argv[1] if len(sys.argv) > 1 else "icon.png"
S = 4
N = 256 * S

BLACK = (9, 9, 12)
ORANGE = (236, 70, 26)
DARK = (150, 40, 12)
WHITE = (244, 240, 232)
CYAN = (30, 190, 224)
GREY = (70, 70, 76)
BAND = (30, 30, 34)


def px(v):
    return int(round(v * S))


def box(x0, y0, x1, y1, **kw):
    d.rectangle([px(x0), px(y0), px(x1) - 1, px(y1) - 1], **kw)


img = Image.new("RGB", (N, N), BLACK)
d = ImageDraw.Draw(img)

# --- the header bar and the row of tabs under it: four of the game's, and the lit one this mod adds
box(14, 14, 242, 44, fill=ORANGE)
box(98, 24, 158, 34, fill=BLACK)                                           # the title
for i in range(5):
    x0 = 14 + i * 46
    box(x0, 48, x0 + 44, 72, fill=WHITE if i == 4 else DARK)
    box(x0 + 9, 57, x0 + 35, 63, fill=BLACK if i == 4 else ORANGE)         # its name

# --- three rows: a name, and a value in a box between two arrows; the middle one is highlighted
for i, y in enumerate((100, 138, 176)):
    lit = i == 1
    if lit:
        box(0, y - 15, 256, y + 15, fill=BAND)
    box(30, y - 5, 104, y + 5, fill=WHITE if lit else ORANGE)              # the name
    if i == 2:                                                             # a slider: a line and its diamond knob
        box(124, y - 1, 226, y + 1, fill=GREY)
        k = 188
        d.polygon([(px(k), px(y - 8)), (px(k + 8), px(y)), (px(k), px(y + 8)), (px(k - 8), px(y))], fill=ORANGE)
        continue
    box(132, y - 11, 218, y + 11, outline=WHITE if lit else GREY, width=px(2.5))
    box(156, y - 4, 194, y + 4, fill=CYAN if i == 0 else GREY if not lit else WHITE)     # the value
    for x, s in ((124, -1), (226, 1)):
        d.polygon([(px(x), px(y - 7)), (px(x + 8 * s), px(y)), (px(x), px(y + 7))], fill=WHITE if lit else GREY)

# --- the Back button at the bottom left
box(14, 214, 96, 238, fill=ORANGE)
box(38, 222, 72, 230, fill=BLACK)

# --- to 256 px, then the screen
small = img.resize((256, 256), Image.LANCZOS)
a = np.asarray(small).astype(np.float32) / 255
glow = np.asarray(small.filter(ImageFilter.GaussianBlur(5))).astype(np.float32) / 255
a = 1 - (1 - a) * (1 - 0.55 * glow)                                        # light bleeds a little
shifted = np.empty_like(a)                                                 # red to the left, blue to the right
shifted[..., 0] = np.roll(a[..., 0], -1, axis=1)
shifted[..., 1] = a[..., 1]
shifted[..., 2] = np.roll(a[..., 2], 1, axis=1)
a = shifted
a[1::2] *= 0.84                                                            # scan lines
ys, xs = np.mgrid[0:256, 0:256].astype(np.float32)
r = np.hypot((xs - 127.5) / 127.5, (ys - 127.5) / 127.5)
a *= (1 - 0.38 * np.clip(r - 0.55, 0, 1) ** 1.6)[..., None]                # dark corners
Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8), "RGB").save(out, optimize=True)
print("wrote", out)
