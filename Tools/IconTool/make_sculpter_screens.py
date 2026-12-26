"""Draws the gene sculpter's two little screens (needs Pillow). Usage: python make_sculpter_screens.py <out folder>

Terminal.png  static terminal            Monitor.png  pulse monitor without its pulse
ScreenOff.png both, without power        Pulse.png    the pulse line, white: the game tints it and sweeps along it
All are the same size and drawn over each other, see SculpterScreens.cs.
"""
import math
import sys
from PIL import Image, ImageDraw

W, H, X = 160, 120, 4          # texture size, supersampling
L, T, R, B = 13, 13, 147, 107  # the screen inside the bezel
CYAN, DIM, GOLD = (64, 214, 232), (24, 104, 122), (222, 170, 74)


def canvas():
    im = Image.new("RGBA", (W * X, H * X), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    return im, d


def box(d, x0, y0, x1, y1, r, fill):
    d.rounded_rectangle([x0 * X, y0 * X, x1 * X, y1 * X], radius=r * X, fill=fill)


def screen(d, fill):
    box(d, 0, 0, W - 1, H - 1, 16, (24, 26, 29, 255))
    box(d, 4, 4, W - 5, H - 5, 13, (92, 97, 102, 255))
    box(d, L - 3, T - 3, R + 3, B + 3, 8, (18, 20, 23, 255))
    box(d, L, T, R, B, 6, fill)


def save(im, name):
    im.resize((W, H), Image.LANCZOS).save(f"{sys.argv[1]}/{name}.png")


def pulse(x):
    """Height of the line at x (0 to 1): two beats, flat at both ends."""
    y = 0.0
    for beat in (0.27, 0.75):
        for at, width, height in ((-0.085, 0.022, 0.16), (-0.022, 0.009, -0.16), (0.0, 0.011, 1.0),
                                  (0.024, 0.010, -0.42), (0.095, 0.030, 0.24)):
            y += height * math.exp(-(((x - beat - at) / width) ** 2) / 2)
    return y


def line(d, colour, width):
    pts = [((L + (R - L) * i / 400) * X, (72 - 42 * pulse(i / 400)) * X) for i in range(401)]
    d.line(pts, fill=colour, width=int(width * X), joint="curve")


im, d = canvas(); screen(d, (12, 15, 18, 255)); save(im, "ScreenOff")

im, d = canvas(); screen(d, (7, 24, 31, 255))
for i, (indent, parts) in enumerate((
        (0, ((34, GOLD), (52, CYAN))), (0, ((70, CYAN),)), (12, ((22, CYAN), (48, DIM))),
        (12, ((58, CYAN),)), (0, ((26, DIM), (34, CYAN))), (0, ((8, GOLD), (12, CYAN))))):
    x, y = L + 10 + indent, T + 10 + i * 13.5
    for w, colour in parts:
        box(d, x, y, x + w, y + 6, 1, colour + (255,))
        x += w + 7
save(im, "Terminal")

im, d = canvas(); screen(d, (7, 24, 31, 255))
for x in range(L + 17, R, 17):
    d.line([x * X, (T + 1) * X, x * X, (B - 1) * X], fill=(16, 48, 58, 255), width=X)
for y in range(T + 16, B, 16):
    d.line([(L + 1) * X, y * X, (R - 1) * X, y * X], fill=(16, 48, 58, 255), width=X)
line(d, (20, 78, 92, 255), 3)
save(im, "Monitor")

im = Image.new("RGBA", (W * X, H * X), (255, 255, 255, 0)); line(ImageDraw.Draw(im), (255, 255, 255, 255), 6)
save(im, "Pulse")
