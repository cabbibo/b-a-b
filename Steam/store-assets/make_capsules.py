"""Builds Steam store + library art for Be! A! Bird! from the birdgame screenshots.

Run: python -I make_capsules.py   (reads ~/Downloads/birdgame*.png, writes ./capsules/)
"""
import os
from PIL import Image, ImageDraw, ImageFont, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "capsules")
DL = os.path.expanduser("~/Downloads")
FONT = os.path.join(HERE, "..", "..", "Assets", "Plugins", "Curves", "Resources", "fonts", "AbrilFatface-Regular.ttf")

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
    """Title as an RGBA image `height` px tall: cream letters, ink outline, soft shadow."""
    size = 400
    font = ImageFont.truetype(FONT, size)
    stroke = size // 14
    gap = size // 12
    boxes = [font.getbbox(l, stroke_width=stroke) for l in lines]
    widths = [b[2] - b[0] for b in boxes]
    heights = [b[3] - b[1] for b in boxes]
    W = max(widths) + stroke * 4
    H = sum(heights) + gap * (len(lines) - 1) + stroke * 4
    pad = size // 5
    canvas = Image.new("RGBA", (W + pad * 2, H + pad * 2), (0, 0, 0, 0))
    d = ImageDraw.Draw(canvas)
    y = pad + stroke
    for l, b, w, h in zip(lines, boxes, widths, heights):
        x = pad + (W - w) // 2 - b[0]
        d.text((x, y - b[1]), l, font=font, fill=CREAM, stroke_width=stroke, stroke_fill=INK)
        y += h + gap
    shadow = canvas.split()[3].filter(ImageFilter.GaussianBlur(size // 10))
    shadow_img = Image.new("RGBA", canvas.size, (10, 12, 24, 0))
    shadow_img.putalpha(shadow.point(lambda a: int(a * 0.75)))
    out = Image.alpha_composite(shadow_img, canvas)
    out = out.crop(out.getbbox())
    r = height / out.height
    return out.resize((round(out.width * r), height), Image.LANCZOS)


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


def place(base, lg, anchor, margin):
    base = base.convert("RGBA")
    w, h = base.size
    x = {"l": margin, "c": (w - lg.width) // 2, "r": w - lg.width - margin}[anchor[1]]
    y = {"t": margin, "m": (h - lg.height) // 2, "b": h - lg.height - margin}[anchor[0]]
    base.alpha_composite(lg, (x, y))
    return base.convert("RGB")


def save(img, name):
    os.makedirs(OUT, exist_ok=True)
    p = os.path.join(OUT, name)
    img.save(p)
    print(name, img.size)


one_line = ["Be! A! Bird!"]
stacked = ["Be! A!", "Bird!"]

# Store: header capsule 920x430 — sun bird on the right, title on the left
art = crop_cover(SUN, (920, 430), (SUN_BIRD[0] - 180, SUN_BIRD[1]))
save(place(scrim(art, "left", 0.55), logo(stacked, 250), "ml", 44), "header_capsule_920x430.png")

# Store: small capsule 462x174 — mostly title
art = crop_cover(SUN, (462, 174), SUN_BIRD).filter(ImageFilter.GaussianBlur(1.5))
art = Image.blend(art, Image.new("RGB", art.size, (20, 10, 10)), 0.35)
save(place(art, logo(one_line, 104), "mc", 0), "small_capsule_462x174.png")

# Store: main capsule 1232x706 — flight art, title bottom-left
art = crop_cover(FLIGHT, (1232, 706), FLIGHT_BIRD)
save(place(scrim(art, "bottom", 0.7), logo(one_line, 150), "bl", 48), "main_capsule_1232x706.png")

# Store: vertical capsule 748x896 — flight art, stacked title at the top
art = crop_cover(FLIGHT, (748, 896), (FLIGHT_BIRD[0], FLIGHT_BIRD[1] + 120))
save(place(scrim(art, "top", 0.65), logo(stacked, 330), "tc", 46), "vertical_capsule_748x896.png")

# Library: capsule 600x900 — sun bird, stacked title at the bottom
art = crop_cover(SUN, (600, 900), (SUN_BIRD[0], SUN_BIRD[1] + 60))
save(place(scrim(art, "bottom", 0.7), logo(stacked, 300), "bc", 44), "library_capsule_600x900.png")

# Library: header 920x430 — same art as the store header
save(Image.open(os.path.join(OUT, "header_capsule_920x430.png")), "library_header_920x430.png")

# Library: hero 3840x1240 — flight art, no text
save(crop_cover(FLIGHT, (3840, 1240), (FLIGHT_BIRD[0] + 300, FLIGHT_BIRD[1])), "library_hero_3840x1240.png")

# Library: logo 1280x720 — title alone on transparent
lg = logo(stacked, 600)
canvas = Image.new("RGBA", (1280, 720), (0, 0, 0, 0))
if lg.width > 1200:
    lg = lg.resize((1200, round(lg.height * 1200 / lg.width)), Image.LANCZOS)
canvas.alpha_composite(lg, ((1280 - lg.width) // 2, (720 - lg.height) // 2))
canvas.save(os.path.join(OUT, "library_logo_1280x720.png"))
print("library_logo_1280x720.png", canvas.size)
