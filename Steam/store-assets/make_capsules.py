"""Builds Steam store + library art for Be! A! Bird! from the birdgame screenshots.

Run: python -I make_capsules.py   (reads ~/Downloads/birdgame*.png, writes ./capsules/)
"""
import os
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "capsules")
DL = os.path.expanduser("~/Downloads")
FONT = os.path.join(HERE, "..", "..", "Assets", "Resources", "XTRAS", "Texturina-VariableFont_opsz,wght.ttf")
WEIGHT, OPSZ = 520, 72   # Medium-ish, display optical size

CREAM = (255, 246, 224, 255)
INK = (24, 30, 48, 255)

SUN = Image.open(os.path.join(DL, "BirdGame7.png")).convert("RGB")      # bird silhouette in the sun, 1068x600
SUN = SUN.crop((34, 30, SUN.width - 34, SUN.height - 70))               # trim the dark vignette border
SUN_INSET = (34, 30)
FLIGHT = Image.open(os.path.join(DL, "birdgame1.png")).convert("RGB")   # psychedelic flight, 2322x1275
SUN_BIRD = (527 - SUN_INSET[0], 234 - SUN_INSET[1])  # where the bird sits in SUN
FLIGHT_BIRD = (1306, 750)  # where the bird sits in FLIGHT


def crop_cover(img, size, focus):
    """Scale img to cover size, then crop so focus (x,y in img px) lands as near centre as possible."""
    tw, th = size
    s = max(tw / img.width, th / img.height)
    w, h = round(img.width * s), round(img.height * s)
    big = img.resize((w, h), Image.LANCZOS)
    fx, fy = focus[0] * s, focus[1] * s
    left = min(max(0, fx - tw / 2), w - tw)
    top = min(max(0, fy - th / 2), h - th)
    return big.crop((round(left), round(top), round(left) + tw, round(top) + th))


def logo(lines, height):
    """Title as a (text, shadow) pair of L masks, `height` px tall. No outline: the letters are
    laid over the art (see place), with only a wide soft shadow to lift them off busy areas."""
    size = 400
    font = ImageFont.truetype(FONT, size)
    font.set_variation_by_axes([WEIGHT, OPSZ])
    boxes = [font.getbbox(l) for l in lines]
    widths = [b[2] - b[0] for b in boxes]
    heights = [b[3] - b[1] for b in boxes]
    gap = size // 7
    W, H = max(widths), sum(heights) + gap * (len(lines) - 1)
    pad = size // 3
    text = Image.new("L", (W + pad * 2, H + pad * 2), 0)
    d = ImageDraw.Draw(text)
    y = pad
    for l, b, w, h in zip(lines, boxes, widths, heights):
        d.text((pad + (W - w) // 2 - b[0], y - b[1]), l, font=font, fill=255)
        y += h + gap
    shadow = text.filter(ImageFilter.GaussianBlur(size // 7))
    shadow = ImageChops.lighter(shadow, text.filter(ImageFilter.GaussianBlur(size // 40)))
    r = height / (H + pad * 2)
    sz = (round(text.width * r), round(text.height * r))
    return text.resize(sz, Image.LANCZOS), shadow.resize(sz, Image.LANCZOS)


def scrim(img, where, strength=0.6):
    """Darken one edge with a gradient so the title stays readable."""
    w, h = img.size
    g = Image.new("L", (1, 256))
    for i in range(256):
        g.putpixel((0, i), int(255 * strength * (i / 255) ** 1.6))
    if where == "bottom":
        mask = g.resize((w, h))
    elif where == "top":
        mask = g.transpose(Image.FLIP_TOP_BOTTOM).resize((w, h))
    elif where == "left":
        mask = g.rotate(-90, expand=True).transpose(Image.FLIP_LEFT_RIGHT).resize((w, h))
    else:
        mask = g.rotate(-90, expand=True).resize((w, h))
    dark = Image.new("RGB", img.size, (8, 10, 22))
    return Image.composite(dark, img, mask)


def place(base, lg, anchor, margin, opacity=0.92, shade=0.45):
    """Lay the title over the art: a soft dark bloom underneath, then the letters screened on
    in warm cream so a little of the art's colour shows through them."""
    text, shadow = lg
    base = base.convert("RGB")
    w, h = base.size
    x = {"l": margin, "c": (w - text.width) // 2, "r": w - text.width - margin}[anchor[1]]
    y = {"t": margin, "m": (h - text.height) // 2, "b": h - text.height - margin}[anchor[0]]
    full = lambda m: (lambda c: (c.paste(m, (x, y)), c)[1])(Image.new("L", base.size, 0))
    sh, tx = full(shadow), full(text)
    base = Image.composite(Image.new("RGB", base.size, (12, 8, 20)), base, sh.point(lambda a: int(a * shade)))
    lit = ImageChops.screen(base, Image.new("RGB", base.size, CREAM[:3]))
    lit = Image.blend(lit, Image.new("RGB", base.size, CREAM[:3]), 0.55)
    return Image.composite(lit, base, tx.point(lambda a: int(a * opacity)))


def save(img, name):
    os.makedirs(OUT, exist_ok=True)
    p = os.path.join(OUT, name)
    img.save(p)
    print(name, img.size)


one_line = ["Be! A! Bird!"]
stacked = ["Be! A!", "Bird!"]

# Store: header capsule 920x430 — sun bird on the right, title on the left
art = crop_cover(SUN, (920, 430), (SUN_BIRD[0] - 180, SUN_BIRD[1]))
save(place(scrim(art, "left", 0.55), logo(stacked, 300), "ml", 20), "header_capsule_920x430.png")

# Store: small capsule 462x174 — mostly title
art = crop_cover(SUN, (462, 174), SUN_BIRD).filter(ImageFilter.GaussianBlur(1.5))
art = Image.blend(art, Image.new("RGB", art.size, (20, 10, 10)), 0.35)
save(place(art, logo(one_line, 132), "mc", 0), "small_capsule_462x174.png")

# Store: main capsule 1232x706 — flight art, title bottom-left
art = crop_cover(FLIGHT, (1232, 706), FLIGHT_BIRD)
save(place(scrim(art, "bottom", 0.7), logo(one_line, 205), "bl", 18), "main_capsule_1232x706.png")

# Store: vertical capsule 748x896 — flight art, stacked title at the top
art = crop_cover(FLIGHT, (748, 896), (FLIGHT_BIRD[0], FLIGHT_BIRD[1] + 120))
save(place(scrim(art, "top", 0.65), logo(stacked, 430), "tc", 6), "vertical_capsule_748x896.png")

# Library: capsule 600x900 — sun bird, stacked title at the bottom
art = crop_cover(SUN, (600, 900), (SUN_BIRD[0], SUN_BIRD[1] + 60))
save(place(scrim(art, "bottom", 0.7), logo(stacked, 410), "bc", 4), "library_capsule_600x900.png")

# Library: header 920x430 — same art as the store header
save(Image.open(os.path.join(OUT, "header_capsule_920x430.png")), "library_header_920x430.png")

# Library: hero 3840x1240 — flight art, no text
save(crop_cover(FLIGHT, (3840, 1240), (FLIGHT_BIRD[0] + 300, FLIGHT_BIRD[1])), "library_hero_3840x1240.png")

# Library: logo 1280x720 — title alone on transparent (cream letters, soft shadow)
text, shadow = logo(stacked, 640)
if text.width > 1200:
    k = 1200 / text.width
    text, shadow = (m.resize((1200, round(m.height * k)), Image.LANCZOS) for m in (text, shadow))
canvas = Image.new("RGBA", (1280, 720), (0, 0, 0, 0))
ox, oy = (1280 - text.width) // 2, (720 - text.height) // 2
sh = Image.new("RGBA", text.size, (12, 8, 20, 0)); sh.putalpha(shadow.point(lambda a: int(a * 0.5)))
tx = Image.new("RGBA", text.size, CREAM[:3] + (0,)); tx.putalpha(text.point(lambda a: int(a * 0.95)))
canvas.alpha_composite(Image.alpha_composite(sh, tx), (ox, oy))
canvas.save(os.path.join(OUT, "library_logo_1280x720.png"))
print("library_logo_1280x720.png", canvas.size)
