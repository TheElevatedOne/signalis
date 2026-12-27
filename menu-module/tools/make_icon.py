#!/usr/bin/env python3
"""Menu Module's icon: a plug-in module (a card with an edge connector) that carries a small menu on its face,
shown the way the game shows an item: tilted, in a dark panel with an orange bar and four cross marks.

  make_icon.py <out.png>

Drawn from nothing but lines and polygons (no game art), at four times the size and reduced to 256 px; the
screen look (glow, scan lines, dark corners, a slight colour fringe) is put on at the end, as on Radiowave's icon.
"""
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

out = sys.argv[1] if len(sys.argv) > 1 else "icon.png"
S = 4
N = 256 * S
TILT = -12                                                                 # degrees; the top leans to the right

BLACK = (9, 9, 12)
ORANGE = (236, 70, 26)
DARK = (150, 40, 12)
WHITE = (244, 240, 232)
CYAN = (30, 190, 224)
GREY = (70, 70, 76)
BAND = (30, 30, 34)
BODY = (206, 202, 194)                                                     # the module's face
EDGE = (112, 110, 106)                                                     # its side, seen from the left
LINE = (150, 147, 140)                                                     # print on the face
BOARD = (58, 60, 66)                                                       # the connector's tongue
GOLD = (232, 168, 54)                                                      # its contacts


def px(v):
    return int(round(v * S))


def pts(points, dx=0, dy=0):
    return [(px(x + dx), px(y + dy)) for x, y in points]


def box(d, x0, y0, x1, y1, **kw):
    d.rectangle([px(x0), px(y0), px(x1) - 1, px(y1) - 1], **kw)


# --- the panel behind it: a thin frame, the orange bar on top, four cross marks
img = Image.new("RGB", (N, N), BLACK)
d = ImageDraw.Draw(img)
box(d, 8, 8, 248, 248, outline=DARK, width=px(1.5))
box(d, 8, 8, 248, 22, fill=ORANGE)
for x, y in ((34, 62), (222, 62), (34, 216), (222, 216)):
    box(d, x - 6, y - 1, x + 6, y + 1, fill=WHITE)
    box(d, x - 1, y - 6, x + 1, y + 6, fill=WHITE)

# --- the module, upright on a layer of its own
layer = Image.new("RGBA", (N, N), (0, 0, 0, 0))
m = ImageDraw.Draw(layer)
body = [(68, 40), (164, 40), (188, 64), (188, 190), (68, 190), (68, 178), (76, 178), (76, 166), (68, 166)]
tongue = [(88, 190), (168, 190), (168, 216), (88, 216)]
m.polygon(pts(tongue, -7, 5), fill=(34, 35, 39))                           # the thickness, down and to the left
m.polygon(pts(body, -7, 5), fill=EDGE)
m.polygon(pts(tongue), fill=BOARD)
for i in range(6):                                                         # the contacts that go into the slot
    x0 = 93 + i * 12.4
    box(m, x0, 197, x0 + 8, 216, fill=GOLD)
m.polygon(pts(body), fill=BODY)
m.line(pts([(164, 40), (188, 64)]), fill=EDGE, width=px(1.5))              # the cut corner

# the menu on its face: header, tabs with the last one lit, three rows with the middle one highlighted
box(m, 78, 50, 178, 134, fill=GREY)
box(m, 80, 52, 176, 132, fill=BLACK)
box(m, 84, 56, 172, 67, fill=ORANGE)
box(m, 114, 60, 142, 63, fill=BLACK)
for i in range(4):
    x0 = 84 + i * 22.5
    box(m, x0, 69, x0 + 20.5, 78, fill=WHITE if i == 3 else DARK)
for i, y in enumerate((90, 104, 118)):
    lit = i == 1
    if lit:
        box(m, 80, y - 6.5, 176, y + 6.5, fill=BAND)
    box(m, 88, y - 2, 118, y + 2, fill=WHITE if lit else ORANGE)
    if i == 2:                                                             # a slider: a line and its diamond knob
        box(m, 128, y - 0.75, 168, y + 0.75, fill=GREY)
        m.polygon(pts([(154, y - 4.5), (158.5, y), (154, y + 4.5), (149.5, y)]), fill=ORANGE)
        continue
    box(m, 128, y - 4.5, 168, y + 4.5, outline=WHITE if lit else GREY, width=px(1.25))
    box(m, 139, y - 1.5, 157, y + 1.5, fill=WHITE if lit else CYAN)

# print under the screen: a mark, two lines of text, a lamp
box(m, 80, 144, 94, 158, fill=ORANGE)
box(m, 100, 145, 150, 148.5, fill=LINE)
box(m, 100, 153.5, 136, 157, fill=LINE)
m.ellipse([px(163), px(144), px(177), px(158)], fill=BLACK)
m.ellipse([px(166), px(147), px(174), px(155)], fill=CYAN)
box(m, 100, 170, 176, 172, fill=LINE)
box(m, 100, 178, 176, 180, fill=LINE)

layer = layer.rotate(TILT, resample=Image.BICUBIC, center=(px(128), px(134)))
img.paste(layer, (0, 0), layer)

# --- to 256 px, then the screen
small = img.resize((256, 256), Image.LANCZOS)
a = np.asarray(small).astype(np.float32) / 255
glow = np.asarray(small.filter(ImageFilter.GaussianBlur(5))).astype(np.float32) / 255
a = 1 - (1 - a) * (1 - 0.45 * glow)                                        # light bleeds a little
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
