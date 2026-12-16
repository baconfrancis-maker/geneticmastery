# Draws About/ModIcon.png: a simplified version of the logo (About/Preview.png, full size in
# Art/incoming/meme_icon_a.png). A figure with head, shoulders and bust on a tall wrapped shaft that ends
# in a rim and a thin drip, four looping "wings" on each side with a brown dot inside each loop, and a
# white sticker outline around everything.
# Needs Pillow.  python make_mod_icon.py <output.png> [size]
import math, sys
from PIL import Image, ImageDraw, ImageFilter

OUT = sys.argv[1]
SIZE = int(sys.argv[2]) if len(sys.argv) > 2 else 256
SS = 4                     # supersampling
S = SIZE * SS

DEEP = (20, 88, 140)       # deep blue: head, outer edge of the loops
CYAN = (44, 214, 228)      # cyan: foot of the shaft, inner part of the loops
NODE = (150, 92, 28)       # brown dots inside the loops
NODE_RIM = (70, 40, 12)
STICKER = (250, 250, 247)  # white outline
STICKER_W = S * 0.028


def P(x, y):
    return (x * S, y * S)


def mix(a, b, t):
    t = min(1.0, max(0.0, t))
    return tuple(int(p + (q - p) * t) for p, q in zip(a, b)) + (255,)


def body_col(y):
    return mix(DEEP, CYAN, (y / S - 0.12) / 0.75)


def stroke(d, pts, width, col):
    """A round-capped stroke stamped as discs; col is a colour or a function of (x, y)."""
    r = width / 2
    dense = []
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        n = max(1, int(math.hypot(x1 - x0, y1 - y0) / (r * 0.15)))
        dense += [(x0 + (x1 - x0) * i / n, y0 + (y1 - y0) * i / n) for i in range(n)]
    dense.append(pts[-1])
    for x, y in dense:
        c = col(x, y) if callable(col) else col
        d.ellipse([x - r, y - r, x + r, y + r], fill=c)


def disc(d, c, r, col):
    d.ellipse([c[0] - r, c[1] - r, c[0] + r, c[1] + r], fill=col)


# --- wings: four teardrop loops per side ---------------------------------------------------------
LOOP_W = S * 0.034
DOT_R = S * 0.034
# (base on the body, angle in degrees for the left side, 180 = straight out, length, width)
LOOPS = [
    (P(0.480, 0.31), 124, 0.29, 0.13),
    (P(0.470, 0.335), 150, 0.33, 0.13),
    (P(0.470, 0.37), 177, 0.34, 0.13),
    (P(0.475, 0.41), 204, 0.31, 0.12),
]


def loop_points(base, ang, length, width, mirror):
    a = math.radians(ang)
    ux, uy = math.cos(a), -math.sin(a)     # along the loop, screen y down
    vx, vy = -uy, ux                       # across it
    L, W = length * S, width * S
    pts = []
    for i in range(121):
        t = 2 * math.pi * i / 120
        u = L * (1 - math.cos(t)) / 2
        v = W * 0.62 * math.sin(t) * (1 - math.cos(t)) / 2
        x, y = base[0] + ux * u + vx * v, base[1] + uy * u + vy * v
        pts.append((S - x, y) if mirror else (x, y))
    dot = (base[0] + ux * L * 0.66, base[1] + uy * L * 0.66)
    if mirror:
        dot = (S - dot[0], dot[1])
    return pts, dot


def loop_col(base, mirror, length):
    bx = S - base[0] if mirror else base[0]

    def f(x, y):
        return mix(CYAN, DEEP, math.hypot(x - bx, y - base[1]) / (length * S))
    return f


# --- body ----------------------------------------------------------------------------------------
HEAD_C, HEAD_R = P(0.5, 0.125), S * 0.056
BUST = [P(0.452, 0.30), P(0.548, 0.30)]
BUST_R = S * 0.060
SHAFT_TOP, SHAFT_BOT, SHAFT_W = 0.36, 0.80, S * 0.085
RIM_C, RIM_RX, RIM_RY = P(0.5, 0.815), S * 0.058, S * 0.030
DRIP_TOP, DRIP_BOT = 0.83, 0.93
WRAPS = [0.44, 0.55, 0.66]           # y of each diagonal wrap across the shaft


def draw_body(d, solid=None):
    """solid: draw everything in one colour (for the outline mask)."""
    c = (lambda y: solid) if solid else body_col
    sc = (lambda x, y: solid) if solid else (lambda x, y: body_col(y))
    # Neck and shoulders.
    d.rectangle([S * 0.475, S * 0.17, S * 0.525, S * 0.24], fill=c(S * 0.2))
    d.ellipse([S * 0.40, S * 0.215, S * 0.60, S * 0.30], fill=c(S * 0.25))
    # Shaft: a tall rounded bar, a little wider where it meets the bust.
    stroke(d, [P(0.5, SHAFT_TOP), P(0.5, SHAFT_BOT)], SHAFT_W, sc)
    stroke(d, [P(0.5, 0.33), P(0.5, 0.37)], SHAFT_W * 1.15, sc)
    # Rim near the foot, then the drip.
    x, y = RIM_C
    d.ellipse([x - RIM_RX, y - RIM_RY, x + RIM_RX, y + RIM_RY], fill=c(y))
    stroke(d, [P(0.5, DRIP_TOP), P(0.5, DRIP_BOT)], S * 0.016, sc)
    disc(d, P(0.5, DRIP_BOT), S * 0.016, c(S * DRIP_BOT))
    # Head and bust.
    disc(d, HEAD_C, HEAD_R, c(HEAD_C[1]))
    for b in BUST:
        disc(d, b, BUST_R, c(b[1]))


def body_details(d):
    sticker = STICKER + (255,)
    # Wraps: thin white diagonals across the shaft, like the ribbon in the logo.
    for y in WRAPS:
        stroke(d, [P(0.5 - 0.042, y + 0.025), P(0.5 + 0.042, y - 0.025)], S * 0.012, sticker)
    # Bust: dark under each lobe and between them; the top blends into the shoulders.
    shade = mix(DEEP, (0, 0, 0), 0.45)
    for x, y in BUST:
        r = BUST_R * 0.96
        d.arc([x - r, y - r, x + r, y + r], 25, 155, fill=shade, width=int(S * 0.011))
    stroke(d, [P(0.5, 0.285), P(0.5, 0.33)], S * 0.010, shade)


# --- draw ------------------------------------------------------------------------------------------
loops = []
for base, ang, length, width in LOOPS:
    for mirror in (False, True):
        pts, dot = loop_points(base, ang, length, width, mirror)
        loops.append((pts, dot, loop_col(base, mirror, length)))

# Silhouette mask, grown for the sticker outline.
mask = Image.new("L", (S, S), 0)
md = ImageDraw.Draw(mask)
for pts, dot, _ in loops:
    stroke(md, pts, LOOP_W, 255)
    disc(md, dot, DOT_R, 255)
draw_body(md, solid=255)
outline = mask.filter(ImageFilter.MaxFilter(int(STICKER_W * 2) | 1))

img = Image.new("RGBA", (S, S), STICKER + (0,))
img.putalpha(outline)
d = ImageDraw.Draw(img)

# Loops: each with a white edge so overlapping ones stay apart, bottom loops first.
for pts, dot, col in reversed(loops):
    stroke(d, pts, LOOP_W + S * 0.014, STICKER + (255,))
    stroke(d, pts, LOOP_W, col)
for pts, dot, _ in loops:
    disc(d, dot, DOT_R, NODE_RIM + (255,))
    disc(d, dot, DOT_R * 0.72, NODE + (255,))

draw_body(d)
body_details(d)

img = img.resize((SIZE, SIZE), Image.LANCZOS)
img.save(OUT)
print("wrote", OUT)
