"""Draws RCXD/icon.png: the Possessed RC Car (the same pixel car as the item card) under a glowing pentagram, on a 32x32
grid scaled 4x to 128x128. Run: python make_icon.py <out.png>   (needs Pillow)"""
import math, sys
from PIL import Image

N = 32
img = Image.new("RGBA", (N, N), (0, 0, 0, 0))
px = img.load()

BLACK = (18, 14, 16, 255)
DARK = (46, 38, 42, 255)
GREY = (96, 92, 96, 255)
LIGHT = (170, 166, 170, 255)
RED = (150, 18, 24, 255)
RED_DARK = (92, 8, 14, 255)
RED_LIGHT = (212, 52, 44, 255)
EYE = (255, 214, 64, 255)
GLOW = (255, 120, 40, 255)

def put(x, y, c):
    if 0 <= x < N and 0 <= y < N:
        px[x, y] = c

# Pentagram, top: a glowing ring and star
cx, cy, r = 16, 9.5, 8
for i in range(720):
    a = 2 * math.pi * i / 720
    put(int(cx + r * math.cos(a)), int(cy + r * math.sin(a)), GLOW)
pts = [(cx + (r - 0.5) * math.cos(math.radians(-90 + 144 * k)), cy + (r - 0.5) * math.sin(math.radians(-90 + 144 * k))) for k in range(6)]
for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
    for s in range(60):
        t = s / 59
        put(int(x0 + (x1 - x0) * t), int(y0 + (y1 - y0) * t), GLOW)

# The car, 24 x 13 at the bottom, drawn like the card (rows counted up from its bottom)
ox, oy = 4, 30
def R(x0, y0, x1, y1, c):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            put(ox + x, oy - y, c)
R(1, 4, 22, 7, RED); R(1, 7, 22, 7, RED_LIGHT); R(1, 4, 22, 4, RED_DARK); R(0, 5, 0, 6, RED_DARK); R(23, 5, 23, 6, RED_DARK)
R(6, 8, 15, 10, RED); R(7, 9, 9, 10, DARK); R(11, 9, 14, 10, DARK); R(6, 10, 15, 10, RED_LIGHT)
R(7, 11, 7, 12, LIGHT); R(14, 11, 14, 12, LIGHT); R(6, 12, 6, 12, LIGHT); R(15, 12, 15, 12, LIGHT)
R(3, 8, 3, 12, GREY); R(3, 12, 3, 12, RED_LIGHT)
R(21, 5, 22, 6, EYE)
for wx in (5.5, 18.5):
    for y in range(N):
        for x in range(N):
            d = math.hypot(x + 0.5 - (ox + wx), (oy - y) + 0.5 - 3)
            if d <= 2.6:
                px[x, y] = GREY if d <= 1.0 else BLACK

img.resize((N * 4, N * 4), Image.NEAREST).save(sys.argv[1] if len(sys.argv) > 1 else "icon.png")
