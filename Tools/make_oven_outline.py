"""오븐 드롭 안내 발광용 외곽선 스프라이트 생성기 (#103). 원본은 Assets/Sprites/Events/oven.png.

실행: python Tools/make_oven_outline.py  →  Assets/Sprites/Events/oven_outline.png 를 다시 쓴다.
조각 외곽선(make_piece_outlines.py)과 같은 방식·같은 두께(THICKNESS = PieceTierConfig 발광 두께 기본값)로 만든다.
색은 흰색으로 두고 게임에서 칠한다 (OvenView의 발광 색).
"""
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
from PIL import Image

import make_piece_outlines as mpo

ROOT = os.path.join(os.path.dirname(__file__), "..")
SRC = os.path.join(ROOT, "Assets", "Sprites", "Events", "oven.png")
OUT = os.path.join(ROOT, "Assets", "Sprites", "Events", "oven_outline.png")
THICKNESS = 4


def main():
    src = Image.open(SRC).convert("RGBA")
    pad = THICKNESS
    w, h = src.width + pad * 2, src.height + pad * 2
    inside = [[False] * w for _ in range(h)]
    for y in range(src.height):
        for x in range(src.width):
            if src.getpixel((x, y))[3] >= mpo.ALPHA_CUT:
                inside[y + pad][x + pad] = True
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    for alpha in mpo.ring_alphas(THICKNESS):
        grown = mpo.dilate(inside, w, h)
        for y in range(h):
            for x in range(w):
                if grown[y][x] and not inside[y][x]:
                    img.putpixel((x, y), (255, 255, 255, alpha))
        inside = grown
    img.save(OUT)
    print(OUT, img.size)


if __name__ == "__main__":
    main()
