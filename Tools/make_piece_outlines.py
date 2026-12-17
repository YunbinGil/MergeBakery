"""판매 가능 조각 발광용 외곽선 스프라이트 생성기 (#75). 원본은 Assets/Sprites/PiecesLowRes/ 의 단계 그림.

실행: python Tools/make_piece_outlines.py  →  Assets/Sprites/PiecesLowRes/Outline/<이름>/<이름>_outline_<두께>.png 를 다시 쓴다.
(조각 그림을 다시 만들었으면 python Tools/make_lowres_pieces.py 뒤에 다시 실행한다.)

- 두께 1 ~ MAX_THICKNESS도트마다 한 장씩 만든다. 게임에서는 PieceTierConfig의 발광 두께(인스펙터)에 맞는 장을 고른다.
- 조각 실루엣 바깥으로 두께만큼 도트 고리를 그린다: 붙은 쪽부터 진하고 바깥으로 갈수록 반투명해져 픽셀아트로 번진다 (ring_alphas).
  안쪽(조각 자리)은 비워 둔다. 색은 흰색으로 두고 게임에서 칠한다 (Piece의 발광 색).
- 캔버스는 원본보다 사방 두께만큼 크다 (크기 홀짝이 같아 가운데 피벗이 원본과 겹친다).
- 임포트 설정(AgentScripts/SetupSellGlow75.cs): 원본과 같이 Point 필터, 무압축, Pixels Per Unit 22.5.
  조각 그림 자식으로 붙여 같은 스케일을 받으므로 도트 크기가 원본과 같다.
- 이웃은 8방향으로 본다 (대각선 모서리도 둥글게 이어지게).
"""
import os

from PIL import Image

ROOT = os.path.join(os.path.dirname(__file__), "..")
SRC = os.path.join(ROOT, "Assets", "Sprites", "PiecesLowRes")
OUT = os.path.join(SRC, "Outline")

# 판매할 수 있는 일반 조각 단계만 (휘핑크림·반죽은 팔 수 없다)
NAMES = ["0sprinkle", "1chocolateChips", "2macaron", "3cookie", "4donut",
         "5muffin", "6pie", "7cake", "8weddingCake"]

# 만드는 가장 두꺼운 외곽선 (PieceTierConfig.MaxGlowThickness와 같게)
MAX_THICKNESS = 8
ALPHA_CUT = 128


def ring_alphas(thickness):
    """붙은 고리부터 바깥 고리까지의 알파: 안쪽은 거의 불투명, 바깥 끝으로 갈수록 빠르게 옅어진다."""
    return [round(255 * (1 - (i / thickness) ** 2)) for i in range(thickness)]


def dilate(mask, w, h):
    """8방향으로 한 도트 넓힌 마스크."""
    out = [[False] * w for _ in range(h)]
    for y in range(h):
        for x in range(w):
            if mask[y][x]:
                for dy in (-1, 0, 1):
                    for dx in (-1, 0, 1):
                        nx, ny = x + dx, y + dy
                        if 0 <= nx < w and 0 <= ny < h:
                            out[ny][nx] = True
    return out


def outline(name, thickness):
    pad = thickness
    src = Image.open(os.path.join(SRC, name + ".png")).convert("RGBA")
    w, h = src.width + pad * 2, src.height + pad * 2
    body = [[False] * w for _ in range(h)]
    for y in range(src.height):
        for x in range(src.width):
            if src.getpixel((x, y))[3] >= ALPHA_CUT:
                body[y + pad][x + pad] = True
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    inside = body
    for alpha in ring_alphas(thickness):
        grown = dilate(inside, w, h)
        for y in range(h):
            for x in range(w):
                if grown[y][x] and not inside[y][x]:
                    img.putpixel((x, y), (255, 255, 255, alpha))
        inside = grown
    folder = os.path.join(OUT, name)
    os.makedirs(folder, exist_ok=True)
    img.save(os.path.join(folder, f"{name}_outline_{thickness}.png"))
    return img.size


def main():
    for name in NAMES:
        sizes = [outline(name, t)[0] for t in range(1, MAX_THICKNESS + 1)]
        print(name, sizes)


if __name__ == "__main__":
    main()
