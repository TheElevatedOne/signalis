#!/usr/bin/env python3
"""Radiowave's icon: a radio tuner on one of the game's orange terminal screens, with a wave packet on it.

  make_icon.py <out.png>

Drawn from nothing but lines and rectangles (no game art), at four times the size and reduced to 256 px; the
screen look (glow, scan lines, dark corners, a slight colour fringe) is put on at the end.
"""
import math
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

out = sys.argv[1] if len(sys.argv) > 1 else "icon.png"
S = 4
N = 256 * S

BLACK = (9, 9, 12)
ORANGE = (236, 70, 26)
WHITE = (244, 240, 232)
CYAN = (30, 190, 224)
GREY = (70, 70, 76)


def px(v):
    return int(round(v * S))


img = Image.new("RGB", (N, N), BLACK)
d = ImageDraw.Draw(img)

# --- the panel: a frame with a thick header bar, like the game's inventory and map screens
d.rectangle([px(14), px(14), px(242) - 1, px(242) - 1], outline=ORANGE, width=px(3))
d.rectangle([px(14), px(14), px(242) - 1, px(44)], fill=ORANGE)
d.rectangle([px(22), px(21), px(84), px(37)], fill=WHITE)                  # the label field
for i in range(5):                                                         # the page marks beside it
    x = 150 + i * 17
    d.rectangle([px(x), px(25), px(x + 11), px(33)], fill=BLACK if i else WHITE)

# --- registration crosses
for cx, cy in ((40, 70), (216, 70), (40, 196), (216, 196)):
    d.line([px(cx - 5), px(cy), px(cx + 5), px(cy)], fill=GREY, width=px(1.5))
    d.line([px(cx), px(cy - 5), px(cx), px(cy + 5)], fill=GREY, width=px(1.5))

# --- the dial: a scale along the bottom, longer marks every fifth, and the needle
for i in range(41):
    x = 34 + i * 4.7
    long = i % 5 == 0
    d.line([px(x), px(214 if long else 220), px(x), px(228)], fill=ORANGE, width=px(2 if long else 1.3))
d.line([px(34), px(228), px(222), px(228)], fill=ORANGE, width=px(2))
needle = 34 + 26 * 4.7
d.line([px(needle), px(60), px(needle), px(228)], fill=CYAN, width=px(2))
d.polygon([(px(needle - 7), px(56)), (px(needle + 7), px(56)), (px(needle), px(68))], fill=CYAN)

# --- the wave packet: a carrier that swells where the needle stands
points = []
for i in range(0, 188 * S + 1):
    x = 34 + i / S
    envelope = math.exp(-((x - needle) / 34.0) ** 2)
    y = 134 - (5 + 58 * envelope) * math.sin((x - needle) * 0.36) * (0.25 + 0.75 * envelope)
    points.append((x * S, y * S))
d.line(points, fill=WHITE, width=px(4.5), joint="curve")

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
