"""본게임 배경 생성기 (#21). docs/art-style-guide.md 의 픽셀아트·색 규칙을 따른다.

실행: python Tools/make_game_backgrounds.py
  → Assets/Sprites/Backgrounds/bg_countertop.png   (672×450, 파티쉐 작업대 탑뷰. 플레이 배경. 가운데 480×270이 16:9 화면)
  → Assets/Sprites/Backgrounds/bg_countertop_tile_above.png, _below.png (672×90, 배경 위·아래에 이어 붙이는 나무)
  → Assets/Sprites/Backgrounds/tray.png            (180×236, 오븐에 넣기 전 쟁반 탑뷰. 판 크기)
  → Assets/Sprites/Backgrounds/bg_interior.png     (480×270, 베이커리 내부. 모드 선택 배경)
  → Screenshots/bg-*-1920x1080.png                 (4배로 키운 미리보기)

- 도트 크기는 UI·조각과 같다: 1080p에서 도트 하나 = 4px, 월드 1유닛 = 22.5도트 (카메라 Orthographic Size 6).
  임포트는 Pixels Per Unit 22.5, Point 필터 (AgentScripts/SetupBackgrounds.cs).
- 판(Container)은 월드 x -4..4, y -5.5..5 (벽 두께 0.5). 쟁반은 이 상자를 그대로 덮고, 테두리 11도트가 벽이다.
  배경에서 쟁반 자리는 x 150..330, y 22..258 도트.
- UI가 놓이는 곳(왼쪽 위 점수·하트, 왼쪽 주문 카드, 오른쪽 위 NEXT·버튼)은 비워 두거나 흐린 것만 둔다.
- 빛은 왼쪽 위, 그림자는 오른쪽 아래. 외곽선은 물체 색의 어두운 톤.
"""
import os
import random

from pixel_kit import (Canvas, alpha, bbox, drop_shadow, dust, edge_of, ellipse, fill, fill_shaded, mix,
                       outline_only, polygon, rect, rgb, ring, scale_up, thick_line)

ROOT = os.path.join(os.path.dirname(__file__), "..")
OUT = os.path.join(ROOT, "Assets", "Sprites", "Backgrounds")
SHOTS = os.path.join(ROOT, "Screenshots")

W, H = 480, 270
TRAY_W, TRAY_H, RIM = 180, 236, 11
TRAY_X, TRAY_Y = 150, 22  # 배경에서 쟁반 왼쪽 위
# 실제 플레이 배경은 위 480×270을 가운데 두고 둘레를 넓힌 그림이다 (#26).
# 3440×1440(21:9) 너비와 5:4 높이에 카메라 흔들림 여유를 더해 덮는다. 높이는 나무판 세 장(90도트)의 배수.
# 그보다 넓게 보면(세로 화면 등) CameraFit이 나무만 있는 타일(TILE_H 높이)을 둘레에 이어 붙인다.
WIDE_W, WIDE_H = 672, 450
TILE_H = 90  # 나무판 세 장 = 색 순서 한 바퀴. 위·아래 타일은 배경 가장자리와 이어지게 같은 나무에서 잘라 낸다
WIDE_X, WIDE_Y = (WIDE_W - W) // 2, (WIDE_H - H) // 2

# UI 팔레트
TEXT = rgb("#3B3030")
WHITE = rgb("#FFFFFF")
BG = rgb("#EDE6DA")
BOARD = rgb("#E2D8C8")
WALL = rgb("#B9A58C")
PRIMARY = rgb("#6E9C8F")
DANGER = rgb("#C8553D")
GAUGE = rgb("#D9A441")
SHADOW = alpha(TEXT, 70)

# 나무 (작업대)
WOOD = [rgb("#D4B089"), rgb("#CFAA81"), rgb("#D8B68F")]
WOOD_DARK = rgb("#A57D58")
WOOD_SEAM = rgb("#8C6646")
WOOD_LIGHT = rgb("#E3C7A2")

# 금속 (쟁반·쿠키틀·식힘망)
METAL_OUT = rgb("#4E4543")
METAL_DARK = rgb("#7A706B")
METAL = rgb("#A39A93")
METAL_LIGHT = rgb("#C9C1B9")
METAL_HI = rgb("#E7E1D9")

# 유산지
PAPER = rgb("#F2E9D8")
PAPER_SHADE = rgb("#E4D8C2")
PAPER_LIGHT = rgb("#FAF5EA")

# 구운 빵 (크루아상) — 머핀·파이 조각 색 계열
BAKE = rgb("#D8934E")
BAKE_LIGHT = rgb("#F3CB8B")
BAKE_SHADE = rgb("#AE683B")
BAKE_OUT = rgb("#5C2D1B")

CHOCO = rgb("#7F432E")
CHOCO_DARK = rgb("#54271D")
CHOCO_LIGHT = rgb("#9F6145")
CHOCO_OUT = rgb("#4E2C26")

CERAMIC = rgb("#F6F1E7")
CERAMIC_SHADE = rgb("#DCD3C4")
CERAMIC_OUT = rgb("#9C8F80")


# ── 쟁반 ─────────────────────────────────────────────────────────

def make_tray():
    cv = Canvas(TRAY_W, TRAY_H)
    rng = random.Random(21)
    w, h = TRAY_W, TRAY_H
    outer = rect(0, 0, w - 1, h - 1, cut=3)
    fill(cv, outer, METAL)
    # 둥글게 말린 테두리(4도트): 위·왼쪽은 밝게, 아래·오른쪽은 어둡게.
    for x, y in outer:
        d = min(x, y, w - 1 - x, h - 1 - y)
        if d >= RIM:
            continue
        top_left = (x < w - 1 - x and x <= y) or (y < h - 1 - y and y < x) if False else None
        near_left_or_top = min(x, y) <= min(w - 1 - x, h - 1 - y)
        if d <= 4:
            # 말린 테: 가운데 줄이 빛난다
            if d == 2:
                c = METAL_HI if near_left_or_top else METAL_LIGHT
            elif d in (1, 3):
                c = METAL_LIGHT if near_left_or_top else METAL
            else:
                c = METAL if near_left_or_top else METAL_DARK
        else:
            # 안쪽 비탈: 왼쪽·위 비탈은 빛을 등져 어둡고, 오른쪽·아래 비탈은 빛을 받아 밝다
            facing_light = (w - 1 - x == d) or (h - 1 - y == d) or min(w - 1 - x, h - 1 - y) < min(x, y)
            base = METAL_LIGHT if facing_light else METAL_DARK
            c = mix(base, METAL, (d - 5) / 8)
        cv.put(x, y, c)
    outline_only(cv, outer, METAL_OUT)
    # 비탈과 바닥 사이 경계선
    floor = rect(RIM, RIM, w - 1 - RIM, h - 1 - RIM)
    fill(cv, floor, METAL_LIGHT)
    for x, y in edge_of(floor):
        cv.put(x, y, mix(METAL_DARK, METAL_OUT, 0.3))

    # 유산지: 바닥보다 1도트 안쪽, 가장자리가 살짝 울퉁불퉁하다.
    px0, py0, px1, py1 = RIM + 2, RIM + 2, w - 1 - RIM - 2, h - 1 - RIM - 2
    paper = set()
    for y in range(py0, py1 + 1):
        for x in range(px0, px1 + 1):
            wob = 0
            if x in (px0, px1) and rng.random() < 0.25:
                wob = 1
            if y in (py0, py1) and rng.random() < 0.25:
                wob = 1
            if not wob:
                paper.add((x, y))
    drop_shadow(cv, paper, 1, 1, alpha(METAL_OUT, 90))
    fill(cv, paper, PAPER)
    # 구김: 대각선으로 흐르는 옅은 접힌 자국 몇 줄 (밝은 줄 + 아래 어두운 줄)
    for _ in range(9):
        x = rng.randint(px0, px1)
        y = rng.randint(py0, py1)
        length = rng.randint(14, 40)
        dx, dy = rng.choice([(1, 1), (1, -1), (1, 0), (0, 1)])
        for i in range(length):
            if (x, y) in paper and (x, y + 1) in paper:
                cv.put(x, y, PAPER_LIGHT)
                cv.put(x, y + 1, alpha(PAPER_SHADE, 200))
            x += dx
            y += dy
            if rng.random() < 0.3:
                x += rng.choice((-1, 1)) * (dy != 0)
                y += rng.choice((-1, 1)) * (dx != 0) * (dy == 0) * (rng.random() < 0.5)
    # 유산지 가장자리: 오른쪽·아래는 그늘, 왼쪽·위는 밝게
    for x, y in edge_of(paper):
        cv.put(x, y, PAPER_SHADE if (x > (px0 + px1) / 2 and x >= px1 - 1) or y >= py1 - 1 else PAPER_LIGHT)
    # 옅은 밀가루 몇 점
    for _ in range(60):
        x, y = rng.randint(px0, px1), rng.randint(py0, py1)
        if (x, y) in paper:
            cv.put(x, y, alpha(WHITE, rng.randint(90, 180)))
    return cv


# ── 작업대 소품 ───────────────────────────────────────────────────

def wood_counter(cv, rng, oy=0):
    """oy: 판 이음새를 맞출 기준 (넓힌 배경에서 가운데 원래 그림의 위쪽 y)."""
    W, H = cv.w, cv.h
    plank_h = 30
    first = (oy - 8) - plank_h * ((oy - 8 + plank_h - 1) // plank_h)
    for top in range(first, H, plank_h):
        k = ((top - oy) // plank_h) % 3
        base = WOOD[k]
        joint = rng.randint(40, W - 40)
        phase = rng.random() * 6
        for y in range(max(0, top), min(H, top + plank_h)):
            for x in range(W):
                cv.put(x, y, base)
        # 나뭇결: 물결치는 어두운 줄
        for g in range(5):
            gy = top + 4 + g * 5 + rng.randint(-1, 1)
            amp = rng.uniform(0.6, 1.8)
            freq = rng.uniform(18, 40)
            dark = mix(base, WOOD_DARK, rng.uniform(0.16, 0.3))
            x = 0
            while x < W:
                run = rng.randint(10, 60)
                for i in range(run):
                    yy = gy + round(amp * __import__("math").sin((x + i) / freq + phase + g))
                    if top < yy < top + plank_h - 1:
                        cv.put(x + i, yy, dark)
                x += run + rng.randint(4, 30)
        # 옹이
        if rng.random() < 0.6:
            kx, ky = rng.randint(20, W - 20), top + plank_h // 2
            fill(cv, ring(kx, ky, 4, 2.5, 0.6), mix(base, WOOD_DARK, 0.45))
            fill(cv, ellipse(kx, ky, 2, 1.2), mix(base, WOOD_DARK, 0.65))
        # 판 이음새: 위 어두운 줄 + 아래 밝은 줄
        if 0 <= top < H:
            for x in range(W):
                cv.put(x, top, WOOD_SEAM)
                cv.put(x, top + 1, WOOD_LIGHT)
        for y in range(max(0, top + 2), min(H, top + plank_h)):
            cv.put(joint, y, WOOD_SEAM)
            cv.put(joint + 1, y, WOOD_LIGHT)


def flour_bowl(cv, rng, cx, cy, r):
    import math
    bowl = ellipse(cx, cy, r, r)
    drop_shadow(cv, bowl, 3, 3, SHADOW)
    fill_shaded(cv, bowl, CERAMIC, light=WHITE, shade=CERAMIC_SHADE, outline=CERAMIC_OUT)
    # 그릇 안쪽 벽: 빛이 왼쪽 위에서 오므로 안쪽 왼쪽 위가 그늘, 오른쪽 아래가 밝다.
    inner = ellipse(cx, cy, r - 4, r - 4)
    for x, y in inner:
        u, v = (x + 0.5 - cx) / (r - 4), (y + 0.5 - cy) / (r - 4)
        cv.put(x, y, CERAMIC_SHADE if u + v < 0 else CERAMIC)
    for x, y in edge_of(inner):
        cv.put(x, y, CERAMIC_OUT if x + y < cx + cy else CERAMIC_SHADE)
    # 밀가루 더미: 가운데가 솟은 둥근 더미
    flour = ellipse(cx + 1, cy + 1, r - 7, r - 7)
    fill_shaded(cv, flour, rgb("#F4EFE4"), light=WHITE, shade=rgb("#DED4C3"), light_at=0.25, shade_at=-0.3)
    # 숟가락으로 판 소용돌이 자국
    for i in range(90):
        t = i / 90 * 4 * math.pi
        rr = 1.5 + t / (4 * math.pi) * (r - 10)
        cv.put(round(cx + 1 + rr * math.cos(t)), round(cy + 1 + rr * math.sin(t)), rgb("#D6CBB8"))
    dust(cv, rng, cx - r - 4, cy + r - 2, 7, 5, 70)


def rolling_pin(cv, x0, y0, x1, y1):
    import math
    body = thick_line(x0, y0, x1, y1, 10)
    dx, dy = x1 - x0, y1 - y0
    ln = math.hypot(dx, dy)
    ux, uy = dx / ln, dy / ln
    h1 = thick_line(x0 - ux * 13, y0 - uy * 13, x0 - ux * 2, y0 - uy * 2, 5)
    h2 = thick_line(x1 + ux * 2, y1 + uy * 2, x1 + ux * 13, y1 + uy * 13, 5)
    allp = body | h1 | h2
    drop_shadow(cv, allp, 3, 3, SHADOW)
    for part in (h1, h2):
        fill_shaded(cv, part, rgb("#C99866"), light=rgb("#E2B987"), shade=rgb("#A57345"), outline=rgb("#6E4A30"))
    # 몸통: 축에 수직인 방향으로 빛
    nx, ny = -uy, ux
    edge = edge_of(body)
    for x, y in body:
        if (x, y) in edge:
            cv.put(x, y, rgb("#8A6142"))
            continue
        s = ((x + 0.5 - x0) * nx + (y + 0.5 - y0) * ny)  # -5..5
        if ny > 0:
            s = -s
        c = rgb("#E3C08E")
        if s > 2:
            c = rgb("#F4DDB5")
        elif s < -2:
            c = rgb("#C49A68")
        cv.put(x, y, c)


def egg(cv, cx, cy):
    e = ellipse(cx, cy, 5.5, 7)
    drop_shadow(cv, e, 1, 1, alpha(rgb("#3E2A18"), 120))
    fill_shaded(cv, e, rgb("#EBC6A0"), light=rgb("#F7E2CB"), shade=rgb("#D2A57D"), outline=rgb("#9A6B4C"),
                hi=rgb("#FFF4E6"), hi_at=0.75)


def egg_basket(cv, cx, cy, r):
    outer = ellipse(cx, cy, r, r * 0.92)
    drop_shadow(cv, outer, 3, 3, SHADOW)
    fill_shaded(cv, outer, rgb("#B98A55"), light=rgb("#D4A86F"), shade=rgb("#94683C"), outline=rgb("#5E3F24"))
    # 엮은 무늬
    for x, y in outer:
        if (x + y) % 6 == 0 or (x - y) % 6 == 0:
            if (x, y) not in edge_of(outer):
                cv.put(x, y, alpha(rgb("#6E4A2A"), 120))
    inner = ellipse(cx, cy, r - 4, (r - 4) * 0.9)
    fill(cv, inner, rgb("#7A5432"))
    for ex, ey in [(-8, -5), (5, -8), (-4, 8), (9, 5)]:
        egg(cv, cx + ex, cy + ey)


def croissant(cv, cx, cy, flip=False):
    """초승달: 다섯 마디의 타원을 활처럼 늘어놓는다."""
    import math
    segs = []
    for i, (ang, rr) in enumerate([(-70, 4), (-35, 6), (0, 7.5), (35, 6), (70, 4)]):
        a = math.radians(ang + (180 if flip else 0))
        sx = cx + math.sin(a) * 11
        sy = cy - math.cos(a) * 6 * (-1 if flip else 1) + 4
        segs.append(ellipse(sx, sy, rr, rr * 0.8))
    allp = set().union(*segs)
    drop_shadow(cv, allp, 2, 2, SHADOW)
    fill(cv, allp, BAKE_OUT)
    for s in segs:
        fill_shaded(cv, s - edge_of(allp), BAKE, light=BAKE_LIGHT, shade=BAKE_SHADE, outline=None)
        for x, y in edge_of(s):
            if (x, y) not in edge_of(allp) and (x + 1, y) in allp:
                cv.put(x, y, BAKE_SHADE)


def cooling_rack(cv, x0, y0, x1, y1):
    frame = rect(x0, y0, x1, y1)
    drop_shadow(cv, edge_of(frame) | {(x, y) for (x, y) in frame if (x - x0) % 6 == 0 or (y - y0) % 6 == 0}, 2, 2,
                alpha(TEXT, 50))
    for x, y in frame:
        if x in (x0, x1) or y in (y0, y1) or x in (x0 + 1, x1 - 1) or y in (y0 + 1, y1 - 1):
            cv.put(x, y, METAL_DARK if (x >= x1 - 1 or y >= y1 - 1) else METAL_LIGHT)
        elif (x - x0) % 6 == 0 or (y - y0) % 6 == 0:
            cv.put(x, y, METAL if (x - x0) % 6 == 0 else METAL_LIGHT)


def choco_bowl(cv, rng, cx, cy, r):
    bowl = ellipse(cx, cy, r, r)
    drop_shadow(cv, bowl, 3, 3, SHADOW)
    fill_shaded(cv, bowl, CERAMIC, light=WHITE, shade=CERAMIC_SHADE, outline=CERAMIC_OUT)
    fill(cv, ellipse(cx, cy, r - 3, r - 3), CERAMIC_SHADE)
    spots = [(-4, -4), (2, -5), (-6, 1), (0, 0), (5, 1), (-2, 5), (4, 6), (6, -3)]
    for dx, dy in spots:
        sq = rect(cx + dx - 2, cy + dy - 2, cx + dx + 1, cy + dy + 1)
        if all((x - cx) ** 2 + (y - cy) ** 2 < (r - 3) ** 2 for x, y in sq):
            fill_shaded(cv, sq, CHOCO, light=CHOCO_LIGHT, shade=CHOCO_DARK, outline=CHOCO_OUT, light_at=0.3)
    # 바깥에 떨어진 조각 하나
    sq = rect(cx + r + 3, cy + r - 6, cx + r + 6, cy + r - 3)
    drop_shadow(cv, sq, 1, 1, SHADOW)
    fill_shaded(cv, sq, CHOCO, light=CHOCO_LIGHT, shade=CHOCO_DARK, outline=CHOCO_OUT, light_at=0.3)


def coffee_cup(cv, cx, cy):
    saucer = ellipse(cx, cy, 13, 13)
    drop_shadow(cv, saucer, 3, 3, SHADOW)
    fill_shaded(cv, saucer, CERAMIC, light=WHITE, shade=CERAMIC_SHADE, outline=CERAMIC_OUT)
    handle = thick_line(cx + 7, cy + 2, cx + 12, cy + 5, 4)
    fill_shaded(cv, handle, CERAMIC, shade=CERAMIC_SHADE, outline=CERAMIC_OUT)
    cup = ellipse(cx, cy, 8.5, 8.5)
    fill_shaded(cv, cup, WHITE, shade=CERAMIC_SHADE, outline=CERAMIC_OUT)
    coffee = ellipse(cx, cy, 6, 6)
    fill(cv, coffee, rgb("#5A3424"))
    fill(cv, ellipse(cx - 2, cy - 2, 2, 1.5), rgb("#8A5A3E"))


def cookie_cutter_star(cv, cx, cy, r):
    import math
    pts = []
    for i in range(10):
        a = math.radians(-90 + i * 36)
        rr = r if i % 2 == 0 else r * 0.48
        pts.append((cx + math.cos(a) * rr, cy + math.sin(a) * rr))
    outer = polygon(pts, W, H)
    inner = outer - edge_of(outer)
    inner = inner - edge_of(inner)
    band = outer - inner
    drop_shadow(cv, band, 2, 2, SHADOW)
    for x, y in band:
        cv.put(x, y, METAL_LIGHT if (x < cx and y < cy) else METAL)
    outline_only(cv, outer, METAL_OUT)
    for x, y in edge_of(inner):
        cv.put(x, y, METAL_OUT)


def cookie_cutter_flower(cv, cx, cy, r):
    import math
    shape = set()
    for i in range(5):
        a = math.radians(-90 + i * 72)
        shape |= ellipse(cx + math.cos(a) * r * 0.62, cy + math.sin(a) * r * 0.62, r * 0.42, r * 0.42)
    shape |= ellipse(cx, cy, r * 0.5, r * 0.5)
    inner = shape - edge_of(shape)
    inner = inner - edge_of(inner)
    band = shape - inner
    drop_shadow(cv, band, 2, 2, SHADOW)
    for x, y in band:
        cv.put(x, y, METAL_LIGHT if (x < cx and y < cy) else METAL)
    outline_only(cv, shape, METAL_OUT)
    for x, y in edge_of(inner):
        cv.put(x, y, METAL_OUT)


def recipe_book(cv, x0, y0, w, h):
    cover = rect(x0, y0, x0 + w - 1, y0 + h - 1, cut=1)
    drop_shadow(cv, cover, 3, 3, SHADOW)
    fill(cv, cover, rgb("#9E4A3C"))
    outline_only(cv, cover, rgb("#5C2A22"))
    half = w // 2
    for side in (0, 1):
        px0 = x0 + 2 + side * (half - 1)
        page = rect(px0, y0 + 2, px0 + half - 3, y0 + h - 3)
        fill_shaded(cv, page, rgb("#F5EEDD"), shade=rgb("#E5DAC4"), light=WHITE, light_at=0.6, shade_at=-0.5)
        # 글줄
        for ly in range(y0 + 6, y0 + h - 5, 3):
            if side == 0 and ly < y0 + 16:
                continue
            for lx in range(px0 + 3, px0 + half - 6):
                if (lx * 7 + ly) % 11 != 0:
                    cv.put(lx, ly, alpha(TEXT, 70))
    # 왼쪽 쪽 빵 그림
    loaf = ellipse(x0 + 12, y0 + 10, 7, 4)
    fill_shaded(cv, loaf, BAKE, light=BAKE_LIGHT, shade=BAKE_SHADE, outline=BAKE_OUT)
    for x in range(x0 + 8, x0 + 17, 3):
        cv.put(x, y0 + 9, BAKE_SHADE)
    # 가운데 접힘
    for y in range(y0 + 2, y0 + h - 2):
        cv.put(x0 + half, y, rgb("#C9BBA2"))


def tea_towel(cv, x0, y0, x1, y1):
    cloth = rect(x0, y0, x1, y1)
    drop_shadow(cv, cloth, 2, 2, SHADOW)
    for x, y in cloth:
        stripe_x = (x - x0) % 10 in (0, 1)
        stripe_y = (y - y0) % 10 in (0, 1)
        c = rgb("#F4EEE2")
        if stripe_x and stripe_y:
            c = rgb("#A07458")
        elif stripe_x or stripe_y:
            c = rgb("#C9AA90")
        cv.put(x, y, c)
    for x, y in edge_of(cloth):
        cv.put(x, y, rgb("#8F7766"))
    # 접힌 선
    for x in range(x0, x1 + 1):
        cv.put(x, y0 + (y1 - y0) // 2, alpha(TEXT, 60))


def pastry_brush(cv, x0, y0, x1, y1):
    handle = thick_line(x0, y0, x1, y1, 4)
    drop_shadow(cv, handle, 2, 2, SHADOW)
    fill_shaded(cv, handle, rgb("#E3C08E"), light=rgb("#F4DDB5"), shade=rgb("#C49A68"), outline=rgb("#8A6142"))
    import math
    dx, dy = x1 - x0, y1 - y0
    ln = math.hypot(dx, dy)
    ux, uy = dx / ln, dy / ln
    ferrule = thick_line(x1, y1, x1 + ux * 4, y1 + uy * 4, 6)
    fill_shaded(cv, ferrule, METAL, light=METAL_HI, shade=METAL_DARK, outline=METAL_OUT)
    bristle = thick_line(x1 + ux * 5, y1 + uy * 5, x1 + ux * 11, y1 + uy * 11, 7)
    fill_shaded(cv, bristle, rgb("#F1D9A6"), light=rgb("#FBEFD2"), shade=rgb("#D7B478"), outline=rgb("#9C7A45"))


def make_countertop(wide=False):
    """wide=False: 480×270 (16:9 화면). wide=True: (배경 672×450, 위 타일, 아래 타일).
    넓힌 배경의 가운데 480×270은 같은 그림이고 둘레는 판 이음새를 맞춘 나무로 넓힌다.
    원래 가장자리에서 잘리던 소품은 이어서 그린다 (#26)."""
    rng = random.Random(7)
    center = Canvas(W, H, WOOD[0])
    wood_counter(center, rng)
    if not wide:
        cv = center
    else:
        margin_rng = random.Random(26)
        # 위·아래 타일까지 한 장에 그린 뒤 잘라 내서, 배경 가장자리에서 나뭇결이 이어지게 한다.
        big = Canvas(WIDE_W, WIDE_H + 2 * TILE_H, WOOD[0])
        oy = TILE_H + WIDE_Y
        wood_counter(big, margin_rng, oy=oy)
        dust(big, margin_rng, 40, TILE_H + 30, 30, 6, 80)
        dust(big, margin_rng, 630, TILE_H + 420, 26, 8, 80)
        dust(big, margin_rng, 640, TILE_H + 50, 10, 20, 60)
        dust(big, margin_rng, 50, TILE_H + 400, 12, 18, 60)
        big.img.alpha_composite(center.img, (WIDE_X, oy))
        cv = Shifted(big, WIDE_X, oy)

    # 쟁반 그림자 (쟁반은 따로 그리는 스프라이트라 그림자만 배경에 둔다)
    tray_box = rect(TRAY_X, TRAY_Y, TRAY_X + TRAY_W - 1, TRAY_Y + TRAY_H - 1, cut=3)
    for x, y in tray_box:
        for d in (4, 3):
            cv.put(x + d, y + d, alpha(TEXT, 28))

    # 왼쪽 (주문 카드 왼편 빈 띠와 아래)
    choco_bowl(cv, rng, 30, 116, 15)
    pastry_brush(cv, 18, 150, 40, 176)
    coffee_cup(cv, 32, 210)
    cooling_rack(cv, 4, 232, 112, 290)
    croissant(cv, 30, 246)
    croissant(cv, 76, 250, flip=True)
    tea_towel(cv, 116, 240, 142, 275)

    # 오른쪽 (NEXT·버튼 아래)
    recipe_book(cv, 400, 70, 68, 38)
    flour_bowl(cv, rng, 430, 140, 25)
    rolling_pin(cv, 362, 210, 432, 180)
    egg_basket(cv, 452, 247, 24)
    cookie_cutter_star(cv, 362, 248, 11)
    cookie_cutter_flower(cv, 398, 252, 12)

    # 밀가루 가루
    dust(cv, rng, 395, 200, 22, 12, 260)
    dust(cv, rng, 140, 120, 6, 40, 120)
    dust(cv, rng, 340, 140, 6, 50, 140)
    dust(cv, rng, 90, 210, 18, 8, 90)
    dust(cv, rng, 240, 12, 50, 4, 120)
    if not wide:
        return cv
    img = cv.base.img
    crop = lambda top, h: Canvas.from_image(img.crop((0, top, WIDE_W, top + h)))
    return crop(TILE_H, WIDE_H), crop(0, TILE_H), crop(TILE_H + WIDE_H, TILE_H)


def _canvas_from_image(img):
    cv = Canvas(img.width, img.height)
    cv.img = img
    cv.px = img.load()
    return cv


Canvas.from_image = staticmethod(_canvas_from_image)


class Shifted:
    """좌표를 (dx, dy)만큼 옮겨 그리는 캔버스. 소품 함수는 cv.put만 쓴다."""
    def __init__(self, base, dx, dy):
        self.base, self.dx, self.dy = base, dx, dy
        self.w, self.h = W, H

    def put(self, x, y, c):
        self.base.put(int(x) + self.dx, int(y) + self.dy, c)



# ── 베이커리 내부 (정면) ───────────────────────────────────────────

INT_WALL = rgb("#F0E6D4")
INT_WALL_STRIPE = rgb("#E8DCC7")
INT_WAINSCOT = rgb("#C9A47C")
INT_WAINSCOT_DARK = rgb("#A8825C")
INT_WAINSCOT_LIGHT = rgb("#DDBD96")
INT_WOOD = rgb("#B98A5E")
INT_WOOD_DARK = rgb("#8C6142")
INT_WOOD_LIGHT = rgb("#D6AA7C")
INT_WOOD_OUT = rgb("#5E4030")
LEAF = rgb("#8DB07A")
LEAF_DARK = rgb("#5F8A5A")
LEAF_LIGHT = rgb("#B6CF96")
LEAF_OUT = rgb("#3F6142")
GLASS = rgb("#E9E4D6")


def plank_shelf(cv, x0, x1, y):
    board = rect(x0, y, x1, y + 4)
    drop_shadow(cv, board, 0, 3, alpha(TEXT, 45))
    fill_shaded(cv, board, INT_WOOD, light=INT_WOOD_LIGHT, shade=INT_WOOD_DARK, outline=INT_WOOD_OUT)
    for bx in (x0 + 8, x1 - 10):
        br = polygon([(bx, y + 5), (bx + 4, y + 5), (bx + 4, y + 14), (bx, y + 6)], W, H)
        fill_shaded(cv, br, INT_WOOD, shade=INT_WOOD_DARK, outline=INT_WOOD_OUT)


def jar(cv, x, bottom, w, h, content):
    body = rect(x, bottom - h, x + w - 1, bottom, cut=2)
    lid = rect(x + 1, bottom - h - 4, x + w - 2, bottom - h - 1, cut=1)
    fill_shaded(cv, body, GLASS, light=WHITE, shade=rgb("#CFC8B8"), outline=rgb("#9A9083"))
    fill_shaded(cv, rect(x + 2, bottom - h * 2 // 3, x + w - 3, bottom - 2), content,
                light=mix(content, WHITE, 0.3), shade=mix(content, TEXT, 0.15))
    fill_shaded(cv, lid, INT_WOOD, light=INT_WOOD_LIGHT, shade=INT_WOOD_DARK, outline=INT_WOOD_OUT)
    for y in range(bottom - h + 2, bottom - 3):
        cv.put(x + 2, y, alpha(WHITE, 200))


def arched_window(cv, rng, x0, y0, x1, y1):
    import math
    cx = (x0 + x1) / 2
    r = (x1 - x0) / 2
    shape = rect(x0, int(y0 + r), x1, y1) | {(x, y) for (x, y) in ellipse(cx, y0 + r, r, r) if y <= y0 + r}
    frame = shape
    inner = {(x, y) for (x, y) in shape
             if all((x + dx, y + dy) in shape for dx in range(-5, 6, 5) for dy in range(-5, 6, 5))}
    fill_shaded(cv, frame, INT_WOOD, light=INT_WOOD_LIGHT, shade=INT_WOOD_DARK, outline=INT_WOOD_OUT)
    # 바깥 정원: 위는 밝은 하늘빛 노랑, 아래로 초록
    for x, y in inner:
        t = (y - y0) / (y1 - y0)
        cv.put(x, y, mix(rgb("#F5F0CF"), rgb("#CFE0AE"), t))
    for _ in range(26):
        bx = rng.uniform(x0 + 6, x1 - 6)
        by = rng.uniform(y0 + r * 0.8, y1 - 4)
        rr = rng.uniform(5, 10)
        blob = {p for p in ellipse(bx, by, rr, rr * 0.8) if p in inner}
        fill_shaded(cv, blob, alpha(LEAF_LIGHT, 200), light=alpha(rgb("#D3E3B2"), 200),
                    shade=alpha(LEAF, 200))
    # 햇살
    for i in range(3):
        for t in range(60):
            x = x0 + 14 + i * 22 + t * 0.6
            y = y0 + 10 + t
            if (int(x), int(y)) in inner:
                cv.put(x, y, alpha(WHITE, 90))
    # 창살
    mid = int(cx)
    for y in range(y0, y1):
        for x in (mid - 1, mid, mid + 1):
            if (x, y) in inner:
                cv.put(x, y, INT_WOOD_LIGHT if x == mid - 1 else INT_WOOD if x == mid else INT_WOOD_DARK)
    for yy in (int(y0 + r), int(y0 + r + (y1 - y0 - r) / 2)):
        for x in range(x0, x1 + 1):
            for y, c in ((yy - 1, INT_WOOD_LIGHT), (yy, INT_WOOD), (yy + 1, INT_WOOD_DARK)):
                if (x, y) in inner:
                    cv.put(x, y, c)
    # 창턱
    sill = rect(x0 - 5, y1, x1 + 5, y1 + 5, cut=1)
    drop_shadow(cv, sill, 0, 3, alpha(TEXT, 45))
    fill_shaded(cv, sill, INT_WOOD, light=INT_WOOD_LIGHT, shade=INT_WOOD_DARK, outline=INT_WOOD_OUT)


def hanging_lamp(cv, cx, top, cord):
    for y in range(top, top + cord):
        cv.put(cx, y, INT_WOOD_OUT)
    shade = {(x, y) for (x, y) in ellipse(cx, top + cord + 12, 16, 12) if y <= top + cord + 12}
    # 불빛
    for x, y in ellipse(cx, top + cord + 18, 30, 22):
        if y > top + cord + 12:
            d = ((x - cx) / 30) ** 2 + ((y - top - cord - 18) / 22) ** 2
            cv.put(x, y, alpha(rgb("#FFF3C8"), int(70 * (1 - d))))
    fill_shaded(cv, shade, PRIMARY, light=mix(PRIMARY, WHITE, 0.35), shade=mix(PRIMARY, TEXT, 0.3),
                outline=mix(PRIMARY, TEXT, 0.6))
    fill(cv, rect(cx - 15, top + cord + 12, cx + 15, top + cord + 13), mix(PRIMARY, TEXT, 0.45))
    bulb = ellipse(cx, top + cord + 15, 5, 3.5)
    fill_shaded(cv, bulb, rgb("#FFF3C8"), light=WHITE, outline=rgb("#E2B85C"))


def potted_plant(cv, rng, cx, bottom, hanging=False):
    pot = rect(cx - 8, bottom - 12, cx + 8, bottom, cut=2)
    fill_shaded(cv, pot, rgb("#C98A63"), light=rgb("#DFA67F"), shade=rgb("#A56A48"), outline=rgb("#6E3F2A"))
    leaves = []
    count = 14 if not hanging else 20
    for i in range(count):
        if hanging:
            lx = cx + rng.uniform(-18, 18)
            ly = bottom + rng.uniform(-6, 40) * (1 if abs(lx - cx) > 6 else 0.4)
        else:
            lx = cx + rng.uniform(-14, 14)
            ly = bottom - 12 - rng.uniform(0, 20)
        leaves.append(ellipse(lx, ly, 4, 3))
    for leaf in leaves:
        fill_shaded(cv, leaf, LEAF, light=LEAF_LIGHT, shade=LEAF_DARK, outline=LEAF_OUT)
    if hanging:
        fill_shaded(cv, pot, rgb("#C98A63"), light=rgb("#DFA67F"), shade=rgb("#A56A48"), outline=rgb("#6E3F2A"))


def chalkboard(cv, x0, y0, x1, y1):
    frame = rect(x0, y0, x1, y1, cut=1)
    drop_shadow(cv, frame, 2, 3, alpha(TEXT, 50))
    fill_shaded(cv, frame, INT_WOOD, light=INT_WOOD_LIGHT, shade=INT_WOOD_DARK, outline=INT_WOOD_OUT)
    board = rect(x0 + 4, y0 + 4, x1 - 4, y1 - 4)
    fill(cv, board, rgb("#4E524A"))
    chalk = alpha(rgb("#E9E4D6"), 200)
    cx = (x0 + x1) // 2
    cy = (y0 + y1) // 2
    # 컵케이크 선그림
    for x, y in edge_of(ellipse(cx, cy - 4, 11, 7)):
        if y <= cy - 1:
            cv.put(x, y, chalk)
    for x in range(cx - 11, cx + 12):
        cv.put(x, cy - 1, chalk)
    for t in range(12):
        cv.put(cx - 10 + t // 3, cy + t, chalk)
        cv.put(cx + 10 - t // 3, cy + t, chalk)
    for x in range(cx - 6, cx + 7):
        cv.put(x, cy + 11, chalk)
    for x in range(cx - 7, cx + 8, 3):
        for t in range(10):
            cv.put(x, cy + t, alpha(chalk, 110))
    fill(cv, ellipse(cx, cy - 13, 2, 2), chalk)


def bread_loaf(cv, cx, cy, w, h):
    loaf = ellipse(cx, cy, w, h)
    fill_shaded(cv, loaf, BAKE, light=BAKE_LIGHT, shade=BAKE_SHADE, outline=BAKE_OUT)
    for i in range(-1, 2):
        for t in range(-2, 3):
            cv.put(cx + i * (w // 2) + t, cy - 1 - t // 2, BAKE_SHADE)


def donut(cv, cx, cy, glaze):
    d = ellipse(cx, cy, 10, 6)
    fill_shaded(cv, d, rgb("#CC773F"), light=rgb("#E0995C"), shade=rgb("#A35A2C"), outline=rgb("#874933"))
    g = {p for p in ellipse(cx, cy - 1, 8.5, 4.5)}
    fill_shaded(cv, g, glaze, light=mix(glaze, WHITE, 0.35), shade=mix(glaze, TEXT, 0.15))
    fill(cv, ellipse(cx, cy - 1, 3, 1.5), rgb("#874933"))
    for dx, dy, c in ((-5, -2, LEAF_LIGHT), (4, -3, WHITE), (6, 0, rgb("#F5E06E")), (-3, 1, WHITE)):
        cv.put(cx + dx, cy + dy, c)


def cinnamon_roll(cv, cx, cy):
    r = ellipse(cx, cy, 10, 6.5)
    fill_shaded(cv, r, BAKE, light=BAKE_LIGHT, shade=BAKE_SHADE, outline=BAKE_OUT)
    import math
    for i in range(40):
        t = i / 40 * 3 * math.pi
        rr = 1 + t * 0.8
        cv.put(round(cx + rr * math.cos(t)), round(cy + rr * 0.6 * math.sin(t)), BAKE_SHADE)


def display_case(cv, rng, x0, y0, x1, y1):
    # 아래 나무 받침
    base = rect(x0, y0 + 46, x1, y1)
    fill(cv, base, INT_WOOD)
    outline_only(cv, base, INT_WOOD_OUT)
    for x in range(x0 + 20, x1, 28):
        for y in range(y0 + 50, y1 - 2):
            cv.put(x, y, INT_WOOD_DARK)
            cv.put(x + 1, y, INT_WOOD_LIGHT)
    # 유리 진열장
    glass = rect(x0 + 2, y0, x1 - 2, y0 + 45, cut=3)
    fill(cv, glass, alpha(rgb("#F4F1E6"), 255))
    outline_only(cv, glass, rgb("#9A9083"))
    shelf_y = y0 + 22
    for x in range(x0 + 4, x1 - 3):
        cv.put(x, shelf_y, rgb("#D8CFBF"))
        cv.put(x, shelf_y + 1, rgb("#BFB5A5"))
        cv.put(x, y0 + 44, rgb("#BFB5A5"))
    # 위 칸: 도넛, 아래 칸: 시나몬롤·크루아상 (빵)
    x = x0 + 16
    glazes = [rgb("#F597A1"), rgb("#F597A1"), rgb("#7F432E"), rgb("#F597A1"), rgb("#F1E6D4")]
    i = 0
    while x < x1 - 10:
        donut(cv, x, shelf_y - 6, glazes[i % len(glazes)])
        x += 23
        i += 1
    x = x0 + 16
    i = 0
    while x < x1 - 10:
        if i % 2 == 0:
            cinnamon_roll(cv, x, y0 + 37)
        else:
            bread_loaf(cv, x, y0 + 37, 10, 5)
        x += 23
        i += 1
    # 유리 반사
    for k in range(3):
        for t in range(18):
            cv.put(x0 + 10 + k * 40 + t, y0 + 2 + t, alpha(WHITE, 120))


def cake_dome(cv, cx, bottom):
    stand = rect(cx - 22, bottom - 4, cx + 22, bottom, cut=1)
    leg = rect(cx - 3, bottom + 1, cx + 3, bottom + 10)
    fill_shaded(cv, leg, INT_WOOD, light=INT_WOOD_LIGHT, shade=INT_WOOD_DARK, outline=INT_WOOD_OUT)
    fill_shaded(cv, stand, INT_WOOD, light=INT_WOOD_LIGHT, shade=INT_WOOD_DARK, outline=INT_WOOD_OUT)
    # 컵케이크 둘
    for dx in (-9, 9):
        cup = polygon([(cx + dx - 7, bottom - 14), (cx + dx + 7, bottom - 14), (cx + dx + 5, bottom - 5),
                       (cx + dx - 5, bottom - 5)], W, H)
        fill_shaded(cv, cup, rgb("#E2C291"), shade=rgb("#C7A06A"), outline=rgb("#8A6A3E"))
        cream = ellipse(cx + dx, bottom - 17, 8, 5)
        fill_shaded(cv, cream, rgb("#F1E6D4"), light=WHITE, shade=rgb("#D8CBB8"), outline=rgb("#A79AB2"))
        fill_shaded(cv, ellipse(cx + dx, bottom - 23, 2.5, 2.5), DANGER, light=mix(DANGER, WHITE, 0.4),
                    outline=mix(DANGER, TEXT, 0.5))
    # 유리 뚜껑
    dome = {(x, y) for (x, y) in ellipse(cx, bottom - 5, 22, 28) if y <= bottom - 5}
    for x, y in dome:
        cv.put(x, y, alpha(rgb("#EEF4F0"), 70))
    for x, y in edge_of(dome):
        if y < bottom - 5:
            cv.put(x, y, alpha(rgb("#9AA8A0"), 200))
    for t in range(14):
        cv.put(cx - 14 + t // 3, bottom - 24 + t, alpha(WHITE, 200))
    fill_shaded(cv, ellipse(cx, bottom - 34, 3, 2.5), INT_WOOD, light=INT_WOOD_LIGHT, outline=INT_WOOD_OUT)


def flower_vase(cv, rng, cx, bottom):
    vase = rect(cx - 7, bottom - 18, cx + 7, bottom, cut=3)
    fill_shaded(cv, vase, CERAMIC, light=WHITE, shade=CERAMIC_SHADE, outline=CERAMIC_OUT)
    for i in range(9):
        fx = cx + rng.uniform(-13, 13)
        fy = bottom - 22 - rng.uniform(0, 14)
        for t in range(int(bottom - 18 - fy)):
            cv.put(round(cx + (fx - cx) * t / max(1, bottom - 18 - fy) * 0.3), bottom - 18 - t, LEAF_DARK)
        petal = ellipse(fx, fy, 3.2, 3.2)
        fill_shaded(cv, petal, WHITE, shade=rgb("#E8E0D0"), outline=rgb("#B5A894"))
        cv.put(round(fx), round(fy), rgb("#F5E06E"))


def make_interior():
    rng = random.Random(3)
    cv = Canvas(W, H, INT_WALL)
    # 벽지 세로 줄
    for x in range(0, W, 12):
        for y in range(0, 180):
            cv.put(x, y, INT_WALL_STRIPE)
            cv.put(x + 1, y, INT_WALL_STRIPE)
    # 징두리 판벽
    for y in range(180, H):
        for x in range(W):
            cv.put(x, y, INT_WAINSCOT)
    for x in range(W):
        cv.put(x, 179, INT_WOOD_OUT)
        cv.put(x, 180, INT_WAINSCOT_LIGHT)
        cv.put(x, 181, INT_WAINSCOT_LIGHT)
    for x in range(0, W, 30):
        for y in range(184, H):
            cv.put(x, y, INT_WAINSCOT_DARK)
            cv.put(x + 1, y, INT_WAINSCOT_LIGHT)
    # 천장 들보
    beam = rect(0, 0, W - 1, 8)
    fill_shaded(cv, beam, INT_WOOD, light=INT_WOOD_LIGHT, shade=INT_WOOD_DARK)
    for x in range(W):
        cv.put(x, 8, INT_WOOD_OUT)

    arched_window(cv, rng, 18, 30, 118, 168)
    flower_vase(cv, rng, 100, 168)
    hanging_lamp(cv, 160, 9, 28)
    hanging_lamp(cv, 320, 9, 20)

    # 가운데 선반 (빵 바구니)
    plank_shelf(cv, 186, 294, 70)
    for i, bx in enumerate((204, 240, 276)):
        bread_loaf(cv, bx, 63, 14, 7)

    # 오른쪽 선반과 병
    plank_shelf(cv, 340, 470, 58)
    for i, (jx, jw, jh, c) in enumerate([(348, 16, 22, rgb("#F7F3EA")), (370, 14, 18, rgb("#E9D6B0")),
                                          (390, 16, 24, rgb("#7F432E")), (432, 14, 18, rgb("#F5E06E"))]):
        jar(cv, jx, 57, jw, jh, c)
    potted_plant(cv, rng, 458, 57)
    plank_shelf(cv, 340, 470, 106)
    for jx, jw, jh, c in [(350, 18, 20, rgb("#FDB5BB")), (374, 14, 16, rgb("#F7F3EA")),
                          (394, 16, 22, rgb("#E9D6B0"))]:
        jar(cv, jx, 105, jw, jh, c)
    potted_plant(cv, rng, 440, 105)
    chalkboard(cv, 378, 118, 450, 172)

    # 아래: 왼쪽 테이블과 케이크 돔, 오른쪽 진열장
    table = rect(0, 214, 132, 222, cut=0)
    fill_shaded(cv, table, INT_WOOD, light=INT_WOOD_LIGHT, shade=INT_WOOD_DARK, outline=INT_WOOD_OUT)
    for y in range(223, H):
        for x in range(0, 132):
            c = rgb("#EDE6DA") if ((x // 8) + (y // 8)) % 2 == 0 else rgb("#B9CDBF")
            cv.put(x, y, c)
    for y in range(223, H):
        cv.put(131, y, INT_WOOD_OUT)
    cake_dome(cv, 50, 213)
    display_case(cv, rng, 300, 186, 480, 280)
    return cv


def main():
    os.makedirs(OUT, exist_ok=True)
    tray = make_tray()
    tray.save(os.path.join(OUT, "tray.png"))
    counter = make_countertop()
    wide, tile_above, tile_below = make_countertop(wide=True)
    wide.save(os.path.join(OUT, "bg_countertop.png"))
    tile_above.save(os.path.join(OUT, "bg_countertop_tile_above.png"))
    tile_below.save(os.path.join(OUT, "bg_countertop_tile_below.png"))
    interior = make_interior()
    interior.save(os.path.join(OUT, "bg_interior.png"))

    # 미리보기: 작업대 위에 쟁반을 얹어 4배
    preview = counter.img.copy()
    preview.alpha_composite(tray.img, (TRAY_X, TRAY_Y))
    scale_up(preview, 4).save(os.path.join(SHOTS, "bg-countertop-1920x1080.png"))
    scale_up(interior.img, 4).save(os.path.join(SHOTS, "bg-interior-1920x1080.png"))


if __name__ == "__main__":
    main()
