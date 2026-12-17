"""받은 생쥐 그림을 게임용 도트 그림으로 줄인다 (#91).

    python Tools/import_mouse_art.py   # Assets/Sprites/Events/mouse_run_0~5.png, mouse_flee.png, mouse_squash.png 쓰기

- Tools/source/mouse_sheet_v2.webp (3×2 칸, 달리는 생쥐 6장): 칸마다 배경(흰색)·바닥 그림자·먼지를 지우고(채도가 낮은 것은 지움) 생쥐만 남겨 → 같은 배율로
  도트 격자(가장 넓은 그림이 96도트)에 줄이고 → 알파 끊기 → 색 줄이기 → 가장자리에 몸색의 어두운 외곽선 한 줄.
  달리기 6장은 윗줄 왼·가운데·오른쪽, 아랫줄 왼·가운데·오른쪽 순서 (걷는 칸과 뛰어오른 칸이 번갈아).
- 얼굴: 눈 자리(흰자 덩어리)를 찾아 신나는 표정으로 다시 그린다 (happy: 크고 동그란 눈·반짝이는 눈동자·치켜올린 눈썹·크게 웃는 입과 혀).
  놀란 그림(mouse_flee)은 윗줄 오른쪽(뛰어오른 몸)의 얼굴을 놀란 표정(startle: 커진 눈·작은 눈동자·벌린 입·머리 위 느낌표)으로 고친다.
- Tools/source/mouse_squash.webp (서 있는 정면 생쥐): 세로로 눌러 납작하게 하고 색을 달리기 그림 팔레트에 맞춰 → mouse_squash (강아지 발에 맞은 모습).
"""
import colorsys
import math
import os

from collections import deque

from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.normpath(os.path.join(os.path.dirname(__file__), ".."))
OUT = os.path.join(ROOT, "Assets", "Sprites", "Events")
DOTS_W = 96          # 꼬리까지 포함한 가로 도트 수 (가장 긴 그림 기준)
COLORS = 14
OUTLINE = (92, 52, 28, 255)
WHITE = (255, 255, 255, 255)
INK = (42, 26, 18, 255)


def find_eye(rgb, m):
    """생쥐 안의 흰자(거의 흰색, 채도 낮음)에서 가장 큰 덩어리의 상자 (x0, y0, x1, y1). 없으면 None."""
    w, h = rgb.size
    px = rgb.load()
    white = [[m[y][x] and min(px[x, y]) > 215 and max(px[x, y]) - min(px[x, y]) < 40 for x in range(w)] for y in range(h)]
    seen = [[False] * w for _ in range(h)]
    best = []
    for y0 in range(h):
        for x0 in range(w):
            if not white[y0][x0] or seen[y0][x0]:
                continue
            comp, q = [], deque([(x0, y0)])
            seen[y0][x0] = True
            while q:
                x, y = q.popleft()
                comp.append((x, y))
                for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                    if 0 <= nx < w and 0 <= ny < h and white[ny][nx] and not seen[ny][nx]:
                        seen[ny][nx] = True
                        q.append((nx, ny))
            if len(comp) > len(best):
                best = comp
    if len(best) < 40:
        return None
    xs = [p[0] for p in best]
    ys = [p[1] for p in best]
    return (min(xs), min(ys), max(xs) + 1, max(ys) + 1)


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
    eye = find_eye(rgb, m)
    out = rgb.convert("RGBA")
    op = out.load()
    for y in range(cell.height):
        for x in range(cell.width):
            if not m[y][x]:
                op[x, y] = (0, 0, 0, 0)
    return out, eye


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


SHEET = os.path.join(ROOT, "Tools", "source", "mouse_sheet_v2.webp")
SQUASH = os.path.join(ROOT, "Tools", "source", "mouse_squash.webp")
COLS = (0, 520, 1020, 1536)   # 칸 경계 (가로)
ROWS = (0, 512, 1024)


def main():
    sheet = Image.open(SHEET)
    cells = {(c, r): sheet.crop((COLS[c], ROWS[r], COLS[c + 1], ROWS[r + 1])) for c in range(3) for r in range(2)}
    cut = {k: cut_mouse(v) for k, v in cells.items()}
    # 모든 그림에 같은 배율: 가장 넓은 그림이 DOTS_W가 되게
    scale = DOTS_W / max(m.getbbox()[2] - m.getbbox()[0] for m, _ in cut.values())
    dots = {}
    for k, (m, eye) in cut.items():
        box = m.getbbox()
        small = to_dots(m, scale)
        e = None if eye is None else tuple(round(v) for v in (
            (eye[0] - box[0]) * scale, (eye[1] - box[1]) * scale, (eye[2] - box[0]) * scale, (eye[3] - box[1]) * scale))
        dots[k] = (small, e)
    cw_dots = max(d.width for d, _ in dots.values())
    ch_dots = max(d.height for d, _ in dots.values())
    os.makedirs(OUT, exist_ok=True)

    def frame_of(k):
        small, e = dots[k]
        ox, oy = (cw_dots - small.width) // 2, (ch_dots - small.height) // 2
        cv = Image.new("RGBA", (cw_dots, ch_dots), (0, 0, 0, 0))
        cv.alpha_composite(small, (ox, oy))
        return cv, (None if e is None else (e[0] + ox, e[1] + oy, e[2] + ox, e[3] + oy))

    # 달리기 6장: 걷는 듯한 칸과 뛰어오른 칸이 번갈아 (윗줄 왼·가운데·오른, 아랫줄 왼·가운데·오른)
    order = [(0, 0), (1, 0), (2, 0), (0, 1), (1, 1), (2, 1)]
    for i, k in enumerate(order):
        cv, e = frame_of(k)
        if e:
            happy(cv, e)
        cv.save(os.path.join(OUT, f"mouse_run_{i}.png"))
    cv, e = frame_of((2, 0))
    if e:
        startle(cv, e)
    cv.save(os.path.join(OUT, "mouse_flee.png"))
    squash_img().save(os.path.join(OUT, "mouse_squash.png"))
    print("→", OUT, cw_dots, "x", ch_dots, "eyes:", [dots[k][1] for k in order])


def squash_img():
    """강아지 발에 짓밟힌 모습: 서 있는 정면 생쥐(받은 그림)를 납작하게 눌러 가로로 퍼뜨린다."""
    img, _ = cut_mouse(Image.open(SQUASH).convert("RGB"))
    img = img.crop(img.getbbox())
    small = to_dots(img.resize((img.width, round(img.height * 0.42)), Image.BOX), 84 / img.width)
    return match_palette(small, palette_of(os.path.join(OUT, "mouse_run_0.png")))


def palette_of(path):
    """달리기 그림에 쓰인 색들 (많이 쓴 순, 불투명한 것만)."""
    im = Image.open(path).convert("RGBA")
    counts = {}
    for p in im.getdata():
        if p[3] > 0:
            counts[p[:3]] = counts.get(p[:3], 0) + 1
    return [c for c, n in sorted(counts.items(), key=lambda kv: -kv[1]) if n >= 6]


def match_palette(img, palette):
    """그림의 모든 색을 달리기 그림 팔레트의 가장 가까운 색으로 바꿔 색감을 맞춘다. 눈 흰색·눈동자는 그대로 둔다."""
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = px[x, y]
            if a == 0:
                continue
            if min(r, g, b) > 225 or max(r, g, b) < 70:   # 흰자·눈동자·코
                continue
            h, sat, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if 0.03 < h < 0.16 and sat < 0.7 and v < 0.9:      # 털(주황 계열)은 달리기 그림만큼 진하게
                sat = min(0.8, sat * 1.8 + 0.05)
                v = v * 0.93
                r, g, b = (round(c * 255) for c in colorsys.hsv_to_rgb(h, sat, v))
            best = min(palette, key=lambda c: (c[0] - r) ** 2 * 0.9 + (c[1] - g) ** 2 * 1.2 + (c[2] - b) ** 2 * 0.9)
            px[x, y] = best + (255,)
    return img


def _px(img):
    px = img.load()

    def put(x, y, c, force=False):
        if 0 <= x < img.width and 0 <= y < img.height and (force or px[x, y][3] > 0):
            px[x, y] = c
    return px, put


def _eye_shape(eye):
    ex0, ey0, ex1, ey1 = eye
    cx, cy = (ex0 + ex1) / 2, (ey0 + ey1) / 2
    return cx, cy, max(2.0, (ex1 - ex0) / 2), max(2.5, (ey1 - ey0) / 2)


def happy(img, eye):
    """얼굴을 신나는 표정으로: 크고 동그란 눈(앞으로 반짝이는 눈동자), 활짝 치켜올린 눈썹, 크게 벌려 웃는 입(혀)."""
    px, put = _px(img)
    cx, cy, rx, ry = _eye_shape(eye)
    fur = (200, 120, 52, 255)
    # 원래 그림의 눈썹·속눈썹 자국을 털색으로 덮는다 (실루엣 가장자리는 그대로)
    for y in range(int(cy - ry) - 8, int(cy - ry)):
        for x in range(int(cx - rx) - 4, int(cx + rx) + 5):
            if 0 <= x < img.width and 0 <= y < img.height and px[x, y][3] > 0 and sum(px[x, y][:3]) < 330:
                edge = any(not (0 <= x + dx < img.width and 0 <= y + dy < img.height) or px[x + dx, y + dy][3] == 0
                           for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
                if not edge:
                    px[x, y] = fur
    # 흰자: 크고 동그란 눈
    rx, ry = rx + 0.6, ry + 0.4
    for y in range(int(cy - ry) - 3, int(cy + ry) + 4):
        for x in range(int(cx - rx) - 3, int(cx + rx) + 4):
            d = ((x + 0.5 - cx) / rx) ** 2 + ((y + 0.5 - cy) / ry) ** 2
            if d <= 1.0:
                put(x, y, WHITE)
            elif d <= 1.45:
                put(x, y, OUTLINE)
    # 눈동자: 앞(오른쪽) 위쪽으로 쏠린 큰 점 + 반짝
    qx, qy = int(cx + rx * 0.15), int(cy - ry * 0.15)
    for dy in range(4):
        for dx in range(3):
            put(qx + dx, qy + dy, INK)
    put(qx, qy, WHITE)
    # 눈썹: 눈 위로 높이 둥글게 치켜올림
    n = int(2 * rx) + 3
    for i in range(n):
        t = i / max(1, n - 1)
        y = int(cy - ry - 3.2 - 1.6 * (1 - (2 * t - 1) ** 2))
        put(int(cx - rx) - 1 + i, y, INK)

    # 크게 벌려 웃는 입: 눈 앞쪽 아래에서 입꼬리가 올라간 D자 모양, 안은 어두운 빨강, 아래에 혀
    mx, my = int(cx + rx * 0.3), int(cy + ry + 3)
    width = 9
    dark = (120, 36, 40, 255)
    tongue = (236, 120, 128, 255)
    for i in range(width):
        depth = int(round(1 + 3.6 * math.sin(math.pi * (i + 0.5) / width)))
        for j in range(depth):
            put(mx + i, my + j, dark)
        put(mx + i, my + depth, OUTLINE)
        if depth >= 3 and 2 <= i <= width - 3:
            put(mx + i, my + depth - 1, tongue)
    put(mx - 1, my - 1, OUTLINE)
    put(mx + width, my - 1, OUTLINE)
    # 위 앞니 하나
    put(mx + width // 2, my, WHITE)
    put(mx + width // 2 + 1, my, WHITE)
    return img


def startle(img, eye):
    """뛰어오른 그림의 얼굴을 놀란 표정으로: 커진 눈(작은 눈동자), 벌린 입, 머리 위 느낌표."""
    px, put = _px(img)
    cx, cy, rx, ry = _eye_shape(eye)
    rx, ry = rx + 1.2, ry + 1.2
    for y in range(int(cy - ry) - 3, int(cy + ry) + 4):
        for x in range(int(cx - rx) - 3, int(cx + rx) + 4):
            d = ((x + 0.5 - cx) / rx) ** 2 + ((y + 0.5 - cy) / ry) ** 2
            if d <= 1.0:
                put(x, y, WHITE)
            elif d <= 1.5:
                put(x, y, OUTLINE)
    for dy in range(3):
        for dx in range(2):
            put(int(cx) + dx - 1, int(cy) + dy - 1, INK)
    put(int(cx) - 1, int(cy) - 1, WHITE)
    mx, my = int(cx + rx), int(cy + ry + 3)
    for y in range(my, my + 3):
        for x in range(mx, mx + 5):
            put(x, y, (98, 40, 40, 255))
    for x in (mx + 1, mx + 2, mx + 3):
        put(x, my + 2, (232, 143, 143, 255))
    red = (200, 85, 61, 255)
    bx, by = int(cx + rx) + 2, max(0, int(cy - ry) - 12)
    for y in range(by, by + 6):
        for x in (bx, bx + 1):
            put(x, y, red, force=True)
    for y in (by + 8, by + 9):
        for x in (bx, bx + 1):
            put(x, y, red, force=True)
    return img


if __name__ == "__main__":
    main()
