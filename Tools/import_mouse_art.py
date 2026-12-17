"""받은 생쥐 그림(Tools/source/mouse_sheet.webp, 3×2 칸)을 게임용 도트 그림으로 줄인다 (#91).

    python Tools/import_mouse_art.py   # Assets/Sprites/Events/mouse_run_0~3.png, mouse_flee.png 쓰기

칸마다: 배경(크림색)·바닥 그림자·먼지를 지우고(채도가 낮은 것은 지움) 생쥐만 남겨 → 상자에 맞춰 도트 격자(1도트 = 조각 도트, PPU 22.5)로 줄이고
→ 알파 끊기 → 색 줄이기 → 가장자리에 몸색의 어두운 외곽선 한 줄. 달리기 4장은 윗줄 왼쪽·가운데, 아랫줄 왼쪽·가운데.
놀란 그림(mouse_flee)은 윗줄 오른쪽(뛰어오른 몸)에 놀란 얼굴(커진 눈·치켜 올라간 눈썹·벌린 입)을 도트로 고쳐 그린다.
"""
import os

from collections import deque

from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.normpath(os.path.join(os.path.dirname(__file__), ".."))
SRC = os.path.join(ROOT, "Tools", "source", "mouse_sheet.webp")
OUT = os.path.join(ROOT, "Assets", "Sprites", "Events")
DOTS_W = 72          # 꼬리까지 포함한 가로 도트 수 (가장 긴 그림 기준)
COLORS = 14
OUTLINE = (92, 52, 28, 255)
WHITE = (255, 255, 255, 255)
INK = (42, 26, 18, 255)


def cut_mouse(cell):
    """칸 그림에서 생쥐만 남긴 RGBA. 바닥 그림자·먼지는 채도가 낮아 지워진다."""
    rgb = cell.convert("RGB")
    hsv = rgb.convert("HSV")
    mask = Image.new("L", cell.size, 0)
    mp, hp, rp = mask.load(), hsv.load(), rgb.load()
    for y in range(cell.height):
        for x in range(cell.width):
            h, s, v = hp[x, y]
            r, g, b = rp[x, y]
            if s > 60 or v < 120:     # 갈색·분홍·연한 배(채도 60+), 눈동자·외곽선(어두움)
                mp[x, y] = 255
    # 작은 틈을 메우고(닫기), 속 구멍을 채우고, 가장 큰 덩어리(생쥐)만 남긴다 (먼지 점 제거)
    mask = mask.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(5))
    bg = mask.copy()
    ImageDraw.floodfill(bg, (0, 0), 128)
    mp = mask.load()
    bp = bg.load()
    w, h = cell.size
    m = [[mp[x, y] > 0 or bp[x, y] != 128 for x in range(w)] for y in range(h)]
    seen = [[False] * w for _ in range(h)]
    best = []
    for y0 in range(h):
        for x0 in range(w):
            if not m[y0][x0] or seen[y0][x0]:
                continue
            comp, q = [], deque([(x0, y0)])
            seen[y0][x0] = True
            while q:
                x, y = q.popleft()
                comp.append((x, y))
                for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                    if 0 <= nx < w and 0 <= ny < h and m[ny][nx] and not seen[ny][nx]:
                        seen[ny][nx] = True
                        q.append((nx, ny))
            if len(comp) > len(best):
                best = comp
    keep = set(best)
    m = [[(x, y) in keep for x in range(w)] for y in range(h)]
    out = rgb.convert("RGBA")
    op = out.load()
    for y in range(cell.height):
        for x in range(cell.width):
            if not m[y][x]:
                op[x, y] = (0, 0, 0, 0)
    return out


def to_dots(img, scale):
    """상자 가장자리까지 자른 뒤 scale배로 줄이고 알파를 끊고 색을 줄인다."""
    box = img.getbbox()
    img = img.crop(box)
    w = max(1, round(img.width * scale))
    h = max(1, round(img.height * scale))
    small = img.resize((w, h), Image.BOX)
    px = small.load()
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            px[x, y] = (r, g, b, 255 if a >= 140 else 0)
    solid = Image.new("RGB", small.size)
    sp, dp = small.load(), solid.load()
    for y in range(h):
        for x in range(w):
            dp[x, y] = sp[x, y][:3]
    q = solid.quantize(colors=COLORS, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert("RGB")
    qp = q.load()
    for y in range(h):
        for x in range(w):
            if sp[x, y][3] == 0:
                sp[x, y] = (0, 0, 0, 0)
            else:
                sp[x, y] = qp[x, y] + (255,)
    # 가장자리에 외곽선 한 줄 (안쪽으로)
    edge = []
    for y in range(h):
        for x in range(w):
            if sp[x, y][3] == 0:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if not (0 <= nx < w and 0 <= ny < h) or sp[nx, ny][3] == 0:
                    edge.append((x, y))
                    break
    for x, y in edge:
        sp[x, y] = OUTLINE
    return small


def on_canvas(img, w, h):
    cv = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    cv.alpha_composite(img, ((w - img.width) // 2, (h - img.height) // 2))
    return cv


def main():
    sheet = Image.open(SRC)
    cw, ch = sheet.width // 3, sheet.height // 2
    cells = {(c, r): sheet.crop((c * cw, r * ch, (c + 1) * cw, (r + 1) * ch)) for c in range(3) for r in range(2)}
    mice = {k: cut_mouse(v) for k, v in cells.items()}
    # 모든 그림에 같은 배율: 가장 넓은 그림이 DOTS_W가 되게
    scale = DOTS_W / max(m.getbbox()[2] - m.getbbox()[0] for m in mice.values())
    dots = {k: to_dots(m, scale) for k, m in mice.items()}
    cw_dots = max(d.width for d in dots.values())
    ch_dots = max(d.height for d in dots.values())
    os.makedirs(OUT, exist_ok=True)
    order = [(0, 0), (1, 0), (0, 1), (1, 1)]
    for i, k in enumerate(order):
        on_canvas(dots[k], cw_dots, ch_dots).save(os.path.join(OUT, f"mouse_run_{i}.png"))
    flee = on_canvas(dots[(2, 0)], cw_dots, ch_dots)
    startle(flee)
    flee.save(os.path.join(OUT, "mouse_flee.png"))
    print("→", OUT, cw_dots, "x", ch_dots)


def startle(img):
    """뛰어오른 그림의 얼굴을 놀란 표정으로 고친다: 커진 눈(작은 눈동자), 벌린 입, 머리 위 느낌표. 자리는 이 그림(72×42)의 도트 좌표."""
    px = img.load()

    def put(x, y, c, force=False):
        if 0 <= x < img.width and 0 <= y < img.height and (force or px[x, y][3] > 0):
            px[x, y] = c

    # 큰 눈: 흰자 + 외곽선 한 겹, 가운데 작은 눈동자 (놀라면 눈동자가 작아진다)
    cx, cy, rx, ry = 58.0, 17.0, 4.6, 5.2
    white = set()
    ring = set()
    for y in range(8, 28):
        for x in range(50, 68):
            d = ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2
            if d <= 1.0:
                white.add((x, y))
            elif d <= 1.55:
                ring.add((x, y))
    for (x, y) in ring:
        put(x, y, OUTLINE)
    for (x, y) in white:
        put(x, y, WHITE)
    for (x, y) in ((58, 16), (59, 16), (58, 17), (59, 17), (58, 18), (59, 18)):
        put(x, y, INK)
    put(58, 16, (255, 255, 255, 255))   # 눈동자 반짝

    # 벌린 입: 주둥이 아래, 어두운 입안 + 혀
    for y in range(27, 30):
        for x in range(61, 66):
            put(x, y, (98, 40, 40, 255))
    for x in (62, 63, 64):
        put(x, 29, (232, 143, 143, 255))

    # 머리 위 느낌표 (위기 빨강)
    red = (200, 85, 61, 255)
    for y in range(3, 10):
        for x in (66, 67):
            put(x, y, red, force=True)
    for y in (11, 12):
        for x in (66, 67):
            put(x, y, red, force=True)


if __name__ == "__main__":
    main()
