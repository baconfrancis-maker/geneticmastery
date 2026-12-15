# Draws About/ModIcon.png: a teal DNA helix with gold nucleotide beads and a drop below it, on a dark badge.
# Colours follow About/Preview.png. Needs Pillow.  python make_mod_icon.py <output.png> [size]
import math, sys
from PIL import Image, ImageDraw, ImageFilter

OUT = sys.argv[1]
SIZE = int(sys.argv[2]) if len(sys.argv) > 2 else 256
SS = 4                     # supersampling
S = SIZE * SS

DARK, LIGHT = (11, 84, 128), (34, 214, 228)    # strand gradient, top -> bottom
GOLD, GOLD_DARK = (232, 170, 60), (120, 72, 18)
BG_TOP, BG_BOT = (36, 44, 52), (17, 21, 26)


def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(len(a)))


img = Image.new("RGBA", (S, S), (0, 0, 0, 0))

# Badge: rounded square with a vertical gradient and a thin teal rim.
mask = Image.new("L", (S, S), 0)
pad, rad = int(S * 0.03), int(S * 0.2)
ImageDraw.Draw(mask).rounded_rectangle([pad, pad, S - pad, S - pad], rad, fill=255)
grad = Image.new("RGBA", (S, S))
gd = ImageDraw.Draw(grad)
for y in range(S):
    gd.line([(0, y), (S, y)], fill=lerp(BG_TOP, BG_BOT, y / S) + (255,))
img.paste(grad, (0, 0), mask)
ImageDraw.Draw(img).rounded_rectangle([pad, pad, S - pad, S - pad], rad, outline=lerp(DARK, LIGHT, 0.4) + (255,),
                                      width=int(S * 0.012))

# Soft glow behind the helix.
glow = Image.new("RGBA", (S, S), (0, 0, 0, 0))
ImageDraw.Draw(glow).ellipse([S * 0.28, S * 0.12, S * 0.72, S * 0.86], fill=(34, 214, 228, 55))
img.alpha_composite(glow.filter(ImageFilter.GaussianBlur(S * 0.08)))

d = ImageDraw.Draw(img)
cx, top, bot = S / 2, S * 0.13, S * 0.70
amp, turns = S * 0.2, 1.5
strand_w = S * 0.045


def pt(t, phase):
    ang = t * turns * 2 * math.pi + phase
    return cx + amp * math.sin(ang), top + (bot - top) * t, math.cos(ang)   # x, y, depth (+ = front)


def strand(phase, front):
    steps = 400
    for i in range(steps):
        t0, t1 = i / steps, (i + 1) / steps
        x0, y0, z0 = pt(t0, phase)
        x1, y1, _ = pt(t1, phase)
        if (z0 >= 0) != front:
            continue
        shade = 0.55 + 0.45 * (z0 + 1) / 2          # back half darker
        col = tuple(int(c * shade) for c in lerp(DARK, LIGHT, t0))
        d.line([(x0, y0), (x1, y1)], fill=col + (255,), width=int(strand_w))
        r = strand_w / 2
        d.ellipse([x1 - r, y1 - r, x1 + r, y1 + r], fill=col + (255,))


# Base-pair rungs, drawn between the back and front strands.
def rungs():
    n = 12
    for k in range(n):
        t = (k + 0.5) / n
        xa, y, _ = pt(t, 0)
        xb, _, _ = pt(t, math.pi)
        if abs(xa - xb) < S * 0.05:
            continue
        # A base pair: half gold, half pale cyan, with a small gap in the middle.
        mx, w, gap = (xa + xb) / 2, S * 0.03, S * 0.012
        half = [(xa, mx - (gap if xa < xb else -gap)), (mx + (gap if xa < xb else -gap), xb)]
        for (p, q), col in zip(half, [GOLD if k % 2 else (170, 236, 240), (170, 236, 240) if k % 2 else GOLD]):
            d.line([(p, y), (q, y)], fill=GOLD_DARK + (255,), width=int(w + S * 0.008))
            d.line([(p, y), (q, y)], fill=col + (255,), width=int(w))
            for e in (p, q):
                r = w / 2
                d.ellipse([e - r, y - r, e + r, y + r], fill=col + (255,))


strand(0, False); strand(math.pi, False)
rungs()
strand(0, True); strand(math.pi, True)

# Drop falling from the bottom of the helix.
dx, dy, dr = cx, S * 0.80, S * 0.055
drop = [(dx, dy - dr * 2.3)]
for a in range(-30, 211, 5):
    rad_a = math.radians(a)
    drop.append((dx + dr * math.cos(rad_a), dy + dr * math.sin(rad_a)))
d.polygon(drop, fill=(225, 250, 252, 255))
d.ellipse([dx - dr * 0.55, dy - dr * 0.4, dx - dr * 0.15, dy + dr * 0.1], fill=(255, 255, 255, 255))
d.line([(cx, bot + S * 0.03), (cx, dy - dr * 2.4)], fill=LIGHT + (160,), width=int(S * 0.012))

img = img.resize((SIZE, SIZE), Image.LANCZOS)
img.save(OUT)
print("wrote", OUT)
