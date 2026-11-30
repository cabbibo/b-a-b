"""Steam community app icon (184x184 jpg) + client shortcut icon (.ico) from the sun-bird frame.
Run: python -I make_icons.py
"""
import os
from PIL import Image, ImageEnhance
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "capsules")
src = Image.open(os.path.expanduser("~/Downloads/BirdGame7.png")).convert("RGB")
bx, by = 527, 234           # bird in the sun
half = 115                  # tight crop so the bird reads at small sizes
sq = src.crop((bx - half, by - half, bx + half, by + half))
sq = ImageEnhance.Contrast(sq).enhance(1.15)
big = sq.resize((512, 512), Image.LANCZOS)
big.resize((184, 184), Image.LANCZOS).save(os.path.join(OUT, "app_icon_184x184.jpg"), quality=95)
big.resize((256, 256), Image.LANCZOS).save(os.path.join(OUT, "shortcut_icon.ico"),
    sizes=[(16, 16), (24, 24), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)])
big.resize((32, 32), Image.LANCZOS).convert("RGBA").save(os.path.join(OUT, "client_icon_32x32.tga"))
# preview strip
strip = Image.new("RGB", (184 + 64 + 32 + 16 + 50, 184), (40, 40, 40))
x = 0
for s in (184, 64, 32, 16):
    strip.paste(big.resize((s, s), Image.LANCZOS), (x, (184 - s) // 2)); x += s + 10
strip.save(os.path.join(HERE, "icons_preview.png"))
print("ok")
