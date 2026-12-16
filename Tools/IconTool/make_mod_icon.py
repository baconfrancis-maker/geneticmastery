# Makes About/ModIcon.png from the logo (Art/incoming/meme_icon_a.png, the source of About/Preview.png).
# The mod list shows the icon at about 24 px, so the logo is simplified for it:
#   1. remove the flat background (connected to the border, within TOLERANCE of the corner colour),
#   2. crop to the figure and cut off the thin drip at the bottom, so the figure fills more of the square,
#   3. smooth away small details (median filter) and lift contrast and colour a little,
#   4. add a white sticker edge so it stands out on the dark UI.
# Needs Pillow.  python make_mod_icon.py [source.png] [output.png] [size]
import sys
from collections import deque
from PIL import Image, ImageEnhance, ImageFilter

SRC = sys.argv[1] if len(sys.argv) > 1 else "../../Art/incoming/meme_icon_a.png"
OUT = sys.argv[2] if len(sys.argv) > 2 else "../../About/ModIcon.png"
SIZE = int(sys.argv[3]) if len(sys.argv) > 3 else 256

TOLERANCE = 60        # sum of RGB differences from the corner colour that still counts as background
KEEP_HEIGHT = 0.90    # share of the figure's height kept: drops the thin drip
SMOOTH_PASSES = 3     # 7 px median filters
STICKER_WIDTH = 15    # white edge, in source pixels
STICKER = (250, 250, 247)
MARGIN = 0.02


def remove_background(img):
    """Makes the background connected to the border transparent."""
    img = img.convert("RGBA")
    w, h = img.size
    px = img.load()
    bg = px[2, 2]
    seen = bytearray(w * h)
    queue = deque()
    for x in range(w):
        queue.extend(((x, 0), (x, h - 1)))
    for y in range(h):
        queue.extend(((0, y), (w - 1, y)))
    while queue:
        x, y = queue.popleft()
        if x < 0 or y < 0 or x >= w or y >= h or seen[y * w + x]:
            continue
        r, g, b, _ = px[x, y]
        if abs(r - bg[0]) + abs(g - bg[1]) + abs(b - bg[2]) > TOLERANCE:
            continue
        seen[y * w + x] = 1
        px[x, y] = (0, 0, 0, 0)
        queue.extend(((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)))
    return img


def smooth(img):
    rgb = img.convert("RGB")
    for _ in range(SMOOTH_PASSES):
        rgb = rgb.filter(ImageFilter.MedianFilter(7))
    rgb = ImageEnhance.Color(ImageEnhance.Contrast(rgb).enhance(1.15)).enhance(1.15)
    out = rgb.convert("RGBA")
    out.putalpha(img.getchannel("A").filter(ImageFilter.MedianFilter(7)))
    return out


def sticker(img):
    solid = img.getchannel("A").point(lambda a: 255 if a > 40 else 0)
    grown = solid.filter(ImageFilter.MaxFilter(STICKER_WIDTH | 1)).filter(ImageFilter.GaussianBlur(1.5))
    base = Image.new("RGBA", img.size, STICKER + (0,))
    base.putalpha(grown)
    return Image.alpha_composite(base, img)


def to_square(img):
    pad = STICKER_WIDTH * 2
    padded = Image.new("RGBA", (img.width + 2 * pad, img.height + 2 * pad), (0, 0, 0, 0))
    padded.paste(img, (pad, pad))
    side = int(max(padded.size) * (1 + 2 * MARGIN))
    square = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    square.paste(padded, ((side - padded.width) // 2, (side - padded.height) // 2))
    return square.resize((SIZE, SIZE), Image.LANCZOS)


logo = remove_background(Image.open(SRC))
logo = logo.crop(logo.getchannel("A").point(lambda a: 255 if a > 20 else 0).getbbox())
logo = logo.crop((0, 0, logo.width, int(logo.height * KEEP_HEIGHT)))
icon = to_square(sticker(smooth(logo)))
icon.save(OUT)
print("wrote", OUT)
