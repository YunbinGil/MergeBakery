"""조각 저해상도(모자이크) 스프라이트 생성기. 원본은 Assets/Sources/PixelPieces/ (손대지 않음).

실행: python Tools/make_lowres_pieces.py  →  Assets/Sprites/PiecesLowRes/*.png 를 다시 쓴다.

UI와 도트 크기를 맞춘다: UI 도트는 1920×1080에서 4px. 카메라 Orthographic Size 6 → 화면 세로 12 유닛 = 1080px,
1 유닛 = 90px = 22.5도트. 그래서 조각 지름(도트) = 2 × 반지름 × 22.5 (가장 작은 스프링클 11도트 ~ 웨딩케이크 55도트).

만드는 순서:
1. 원본 캔버스 전체를 지름 도트 수 × 같은 수로 평균 내 줄인다 (모자이크, 알파는 곱해서 평균).
2. 알파는 반 이상이면 불투명, 아니면 투명 (가장자리 반투명 없이 도트로 끊는다).
3. 색 수를 줄인다 (크기에 따라 8~16색).
4. 가장자리 도트(4방향 이웃 중 투명이 있는 도트)는 가이드 단계별 표의 외곽선 색으로 칠한다. 도넛 구멍도 같다.
스프링클(0)만 예외로 도트를 직접 그린다 (SPRINKLE_DOTS).

임포트 설정(AgentScripts/SetupLowResPieces.cs): Point 필터, 무압축, Pixels Per Unit 22.5.
게임은 반지름에 맞춰 스케일하므로(PieceTierConfig.ScaleFor) PPU와 상관없이 크기는 그대로다.
"""
import os

from PIL import Image

ROOT = os.path.join(os.path.dirname(__file__), "..")
SRC = os.path.join(ROOT, "Assets", "Sources", "PixelPieces")
OUT = os.path.join(ROOT, "Assets", "Sprites", "PiecesLowRes")

DOTS_PER_UNIT = 22.5  # 1080px / 12유닛 / 4px

# 파일, 크기를 정하는 반지름(PieceTierConfig.asset), 외곽선 색(docs/art-style-guide.md 단계별 조각 색)
# 휘핑크림은 whipCreamSizeTier 2(마카롱 크기), 반죽은 드롭 가능 최대 단계 3(쿠키 크기).
PIECES = [
    ("0sprinkle", 0.25, "#A98E42"),
    ("1chocolateChips", 0.33, "#4E2C26"),
    ("2macaron", 0.42, "#BE5569"),
    ("3cookie", 0.52, "#844F3A"),
    ("4donut", 0.63, "#874933"),
    ("5muffin", 0.76, "#5C2D1B"),
    ("6pie", 0.90, "#80371F"),
    ("7cake", 1.05, "#8A2B2E"),
    ("8weddingCake", 1.22, "#B47D83"),
    ("whippedCream", 0.42, "#A79AB2"),
    ("dough", 0.52, "#B48D72"),
]


def rgb(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def lowres(src, dots, outline):
    # 1. 모자이크: 알파를 곱한 채로 평균 내야 투명 바깥의 색이 섞여 들지 않는다.
    small = src.convert("RGBa").resize((dots, dots), Image.BOX).convert("RGBA")
    # 2. 알파 끊기
    alpha = small.getchannel("A").point(lambda a: 255 if a >= 128 else 0)
    # 3. 색 줄이기 (불투명 도트만 의미 있음)
    colors = 8 if dots < 20 else 12 if dots < 36 else 16
    quant = small.convert("RGB").quantize(colors=colors, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE)
    out = quant.convert("RGB").convert("RGBA")
    out.putalpha(alpha)
    # 4. 가장자리 외곽선
    px = out.load()
    a = alpha.load()
    edge_color = rgb(outline) + (255,)
    edges = []
    for y in range(dots):
        for x in range(dots):
            if a[x, y] == 0:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if not (0 <= nx < dots and 0 <= ny < dots) or a[nx, ny] == 0:
                    edges.append((x, y))
                    break
    for x, y in edges:
        px[x, y] = edge_color
    return out


# 스프링클(0)은 11도트라 모자이크로 줄이면 스프링클 무늬가 평균에 묻혀 노란 원이 된다.
# 그래서 가이드 "스프링클·초코칩 수정"대로 도트로 직접 그린다: 레몬 노랑 바탕에 반지름의 55~75% 길이(3~4도트)
# 굵은 스프링클 몇 개, 3색(분홍·민트·흰색). 외곽선·그림자(오른쪽 아래)·하이라이트(왼쪽 위)는 다른 조각과 같은 규칙.
SPRINKLE_DOTS = [
    "...OOOOO...",
    "..OHHYYYO..",
    ".OHYYYYMYO.",
    "OHPPPPYMYSO",
    "OHYYYYYMYSO",
    "OYYYWYYMYSO",
    "OYYYYWYYPSO",
    "OYYYYYWYPSO",
    ".OYMMMYYPO.",
    "..OSSSSSO..",
    "...OOOOO...",
]
SPRINKLE_COLORS = {
    "O": "#A98E42",  # 외곽선
    "Y": "#F5E06E",  # 레몬 노랑 몸통
    "H": "#FAF1BE",  # 하이라이트
    "S": "#E2C05A",  # 그림자
    "P": "#F16886",  # 분홍 스프링클
    "M": "#9BC4B0",  # 민트 스프링클
    "W": "#FFFFFF",  # 흰 스프링클
}


def draw_dots(rows, colors):
    img = Image.new("RGBA", (len(rows[0]), len(rows)), (0, 0, 0, 0))
    for y, row in enumerate(rows):
        for x, c in enumerate(row):
            if c in colors:
                img.putpixel((x, y), rgb(colors[c]) + (255,))
    return img


HAND_DRAWN = {"0sprinkle": (SPRINKLE_DOTS, SPRINKLE_COLORS)}


def main():
    os.makedirs(OUT, exist_ok=True)
    for name, radius, outline in PIECES:
        dots = round(2 * radius * DOTS_PER_UNIT)
        if name in HAND_DRAWN:
            rows, colors = HAND_DRAWN[name]
            assert len(rows) == dots and all(len(r) == dots for r in rows), name
            draw_dots(rows, colors).save(os.path.join(OUT, name + ".png"))
        else:
            src = Image.open(os.path.join(SRC, name + ".png")).convert("RGBA")
            lowres(src, dots, outline).save(os.path.join(OUT, name + ".png"))
        print(f"{name}: {dots}x{dots}")


if __name__ == "__main__":
    main()
