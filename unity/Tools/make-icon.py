# Draws the app icon from a frame of the game (art-source/icon/action-shot.png,
# a 540x540 crop of gameplay) into unity/Assets/PewPewSquad/Art:
# icon.png (all platforms) and the two layers of Android's adaptive icon.
#   python3 unity/Tools/make-icon.py      (needs Pillow: pip install pillow)
import os
from PIL import Image, ImageDraw

root = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
shot = Image.open(os.path.join(root, 'art-source', 'icon', 'action-shot.png')).convert('RGBA')
out = os.path.join(root, 'unity', 'Assets', 'PewPewSquad', 'Art')
os.makedirs(out, exist_ok=True)
S = 1024

def background():
    # Vertical gradient like the lane (the adaptive icon's back layer)
    bg = Image.new('RGBA', (S, S))
    d = ImageDraw.Draw(bg)
    top, bottom = (0x7d, 0x9b, 0xc9), (0x2f, 0x3f, 0x63)
    for y in range(S):
        t = y / (S - 1)
        d.line([(0, y), (S, y)], fill=tuple(int(a + (b - a) * t) for a, b in zip(top, bottom)) + (255,))
    return bg

icon = shot.resize((S, S), Image.LANCZOS)
icon.save(os.path.join(out, 'icon.png'))
background().save(os.path.join(out, 'icon-background.png'))
icon.save(os.path.join(out, 'icon-foreground.png'))  # adaptive icons crop to the centre 66%
print('icons ->', out)
