"""UI 패널·버튼·게이지·하트 픽셀 스프라이트 생성기. docs/art-style-guide.md "UI 팔레트" 기준.

실행: python Tools/make_ui_sprites.py  →  Assets/Sprites/UI/*.png 를 다시 쓴다.

- 1픽셀 = 도트 하나로 저장한다. 임포트 설정(AgentScripts/SetupUiSprites.cs)에서 Pixels Per Unit 25,
  Point 필터로 두어 1920×1080 기준 캔버스에서 도트 하나가 4단위로 보인다. Ramche 폰트(12px 격자)를
  48pt로 쓰면 글자 도트와 UI 도트 크기가 같다.
- 패널·버튼·게이지 틀은 9-slice로 늘린다. 모서리는 도트 하나를 깎아 둥글게 하고, 외곽선은 #3B3030.
- 빛은 왼쪽 위: 버튼 윗줄을 밝게, 아랫부분은 어두운 턱(누르면 사라짐)으로 입체를 준다.
- .meta는 건드리지 않으므로 다시 실행해도 GUID와 임포트 설정이 유지된다.
"""
import os

from PIL import Image

OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "Sprites", "UI")

CLEAR = (0, 0, 0, 0)


def rgb(h, a=255):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (a,)


def mix(a, b, t):
    return tuple(round(x + (y - x) * t) for x, y in zip(a, b))


# UI 팔레트 (가이드 "UI 팔레트: C. 차분한 뮤트 톤")
BG = rgb("#EDE6DA")
BOARD = rgb("#E2D8C8")
WALL = rgb("#B9A58C")
PANEL = rgb("#FFFFFF")
TEXT = rgb("#3B3030")
PRIMARY = rgb("#6E9C8F")
DANGER = rgb("#C8553D")
GAUGE = rgb("#D9A441")
OUTLINE = rgb("#3B3030")
WHITE = rgb("#FFFFFF")


def box(w, h, fill, lip=0, lip_color=None, top_light=None, shadow=0, top_gap=0, outline=OUTLINE):
    """둥근 모서리(도트 하나 깎음) 상자. lip: 아래 어두운 턱 줄 수, shadow: 상자 아래 그림자 줄 수,
    top_gap: 위를 비워 두는 줄 수 (눌린 버튼이 아래로 내려간 모양)."""
    img = Image.new("RGBA", (w, h), CLEAR)
    px = img.load()
    y0, y1 = top_gap, h - 1 - shadow  # 상자 위·아래 줄 (포함)
    for y in range(y0, y1 + 1):
        for x in range(w):
            corner = (x in (0, w - 1)) and (y in (y0, y1))
            if corner:
                continue
            edge = x in (0, w - 1) or y in (y0, y1)
            if edge:
                px[x, y] = outline
            elif y > y1 - 1 - lip:
                px[x, y] = lip_color
            elif top_light is not None and y == y0 + 1:
                px[x, y] = top_light
            else:
                px[x, y] = fill
    # 안쪽 모서리 도트를 외곽선으로 채워 계단 모양 모서리를 만든다.
    for (x, y) in ((1, y0 + 1), (w - 2, y0 + 1), (1, y1 - 1), (w - 2, y1 - 1)):
        px[x, y] = outline
    for s in range(shadow):
        y = y1 + 1 + s
        for x in range(2, w - 1):
            px[x, y] = TEXT[:3] + (64,)
    return img


def save(img, name):
    os.makedirs(OUT, exist_ok=True)
    img.save(os.path.join(OUT, name + ".png"))


def button_set(name, fill, lip_color, light):
    """normal / highlighted / pressed 세 장. 16×16 도트, 9-slice 테두리 L/R/T 3, B 5."""
    save(box(16, 16, fill, lip=2, lip_color=lip_color, top_light=light), f"{name}")
    # 마우스를 올리면 밝게. 흰 버튼은 더 밝아질 수 없어 판 안쪽색 쪽으로 살짝 물들인다.
    toward = BOARD if fill == PANEL else WHITE
    hover = mix(fill, toward, 0.18 if toward == WHITE else 0.5)
    save(box(16, 16, hover, lip=2, lip_color=lip_color, top_light=mix(light, toward, 0.18 if toward == WHITE else 0.5)),
         f"{name}_highlighted")
    save(box(16, 16, mix(fill, lip_color, 0.25), lip=0, lip_color=lip_color, top_gap=2), f"{name}_pressed")


def heart():
    """13×12 도트 하트. 실제 색(#C8553D)으로 그리고, 빈 하트는 코드에서 반투명으로 칠한다."""
    shape = [
        "..XXX...XXX..",
        ".XHHFX.XFFFX.",
        "XHHFFFXFFFFFX",
        "XHFFFFFFFFFFX",
        "XFFFFFFFFFFSX",
        "XFFFFFFFFFFSX",
        ".XFFFFFFFFSX.",
        "..XFFFFFFSX..",
        "...XFFFFSX...",
        "....XFFSX....",
        ".....XSX.....",
        "......X......",
    ]
    colors = {
        "X": mix(DANGER, TEXT, 0.55),   # 외곽선: 하트 색의 어두운 톤
        "F": DANGER,
        "S": mix(DANGER, TEXT, 0.3),    # 오른쪽 아래 그림자
        "H": mix(DANGER, WHITE, 0.55),  # 왼쪽 위 하이라이트
    }
    img = Image.new("RGBA", (13, 12), CLEAR)
    for y, row in enumerate(shape):
        for x, c in enumerate(row):
            if c in colors:
                img.putpixel((x, y), colors[c])
    save(img, "ui_heart")


def star():
    """11×11 도트 별 (주문 카드 보상 점수 앞). 게이지색(#D9A441), 외곽선은 그 어두운 톤."""
    shape = [
        ".....X.....",
        "....XHX....",
        "....XHX....",
        "XXXXHFFXXXX",
        "XHHHFFFFFSX",
        ".XFFFFFFSX.",
        "..XFFFFFX..",
        "..XFFXFFX..",
        ".XFFX.XFSX.",
        ".XFX...XSX.",
        ".XX.....XX.",
    ]
    colors = {
        "X": mix(GAUGE, TEXT, 0.55),
        "F": GAUGE,
        "S": mix(GAUGE, TEXT, 0.25),
        "H": mix(GAUGE, WHITE, 0.55),
    }
    img = Image.new("RGBA", (11, 11), CLEAR)
    for y, row in enumerate(shape):
        for x, c in enumerate(row):
            if c in colors:
                img.putpixel((x, y), colors[c])
    save(img, "ui_star")


def check():
    """11×11 도트 체크 배지 (주문 카드에서 판매할 조각으로 고른 품목). 주 버튼색 원, 흰 체크, 외곽선 #3B3030."""
    shape = [
        "...XXXXX...",
        "..XGGGGGX..",
        ".XGGGGGGSX.",
        "XGGGGGGWGSX",
        "XGGGGGWWGSX",
        "XGWGGWWGGSX",
        "XGWWWWGGGSX",
        "XGGWWGGGGSX",
        ".XGGGGGGSX.",
        "..XSSSSSX..",
        "...XXXXX...",
    ]
    colors = {"X": OUTLINE, "G": PRIMARY, "S": mix(PRIMARY, TEXT, 0.35), "W": WHITE}
    img = Image.new("RGBA", (11, 11), CLEAR)
    for y, row in enumerate(shape):
        for x, c in enumerate(row):
            if c in colors:
                img.putpixel((x, y), colors[c])
    save(img, "ui_check")


def slider_handle():
    """7×11 도트 슬라이더 손잡이 (일시정지 음량). 보조 버튼처럼 흰 바탕, 벽색 턱, 외곽선 #3B3030."""
    shape = [
        ".XXXXX.",
        "XWWWWWX",
        "XWWWWWX",
        "XWWWWWX",
        "XWWWWWX",
        "XWWWWWX",
        "XWWWWWX",
        "XWWWWWX",
        "XLLLLLX",
        "XLLLLLX",
        ".XXXXX.",
    ]
    colors = {"X": OUTLINE, "W": PANEL, "L": WALL}
    img = Image.new("RGBA", (7, 11), CLEAR)
    for y, row in enumerate(shape):
        for x, c in enumerate(row):
            if c in colors:
                img.putpixel((x, y), colors[c])
    save(img, "ui_slider_handle")


def courier():
    """웨딩케이크 배달 버튼 위 그림: 빨간 헬멧을 쓴 흰 강아지(타이틀의 파티쉐)가 케이크 상자를 싣고 레몬색 스쿠터를 탄다.
    오른쪽을 보고 달린다. 44×32 도트. 부품마다 칠하고 외곽선은 그 부품 색의 어두운 톤(Tools/pixel_kit.py)."""
    import sys
    sys.path.insert(0, os.path.dirname(__file__))
    from pixel_kit import Canvas, ellipse, rect, polygon, thick_line, fill, fill_shaded, edge_of

    cv = Canvas(44, 32)
    lemon, lemon_shade, lemon_light, lemon_out = rgb("#F5E06E"), rgb("#E2C05A"), rgb("#FAF1BE"), rgb("#A98E42")
    fur, fur_shade, fur_out = WHITE, rgb("#DCD3C4"), mix(TEXT, WALL, 0.2)
    red_out = mix(DANGER, TEXT, 0.55)
    pink, pink_dark = rgb("#F16886"), rgb("#C24C68")

    def part(pts, base, light=None, shade=None, outline=None):
        fill_shaded(cv, pts, base, light=light, shade=shade, outline=outline)

    # 속도선
    for x0, y, n in ((0, 21, 5), (1, 25, 4)):
        for x in range(x0, x0 + n):
            cv.put(x, y, WHITE[:3] + (200,))
    # 바퀴
    for cx in (11.5, 36.5):
        part(ellipse(cx, 27, 4.4, 4.4), TEXT)
        fill(cv, ellipse(cx, 27, 2, 2), WALL)
        cv.put(int(cx) - 1, 26, mix(WALL, WHITE, 0.5))
    # 뒤 짐받이와 케이크 상자 (흰 상자, 분홍 리본)
    fill(cv, rect(4, 19, 17, 19), lemon_out)
    part(rect(4, 8, 15, 18), WHITE, shade=fur_shade, outline=rgb("#B47D83"))
    for y in range(9, 18):
        cv.put(9, y, pink); cv.put(10, y, pink)
    for x in range(5, 15):
        cv.put(x, 13, pink)
    for x, y in ((7, 6), (8, 7), (11, 7), (12, 6), (7, 7), (12, 7)):
        cv.put(x, y, pink)
    cv.put(9, 7, pink_dark); cv.put(10, 7, pink_dark)
    # 스쿠터 몸통: 뒤쪽 둥근 덮개 + 발판 + 앞 가림판
    body = ellipse(15, 23, 10, 4.8) | rect(17, 23, 35, 26) | polygon([(32, 26.5), (33, 13), (37.5, 13), (38.5, 26.5)], 44, 32)
    part(body, lemon, light=lemon_light, shade=lemon_shade, outline=lemon_out)
    part({p for p in ellipse(36.5, 26.5, 5.6, 4.2) if p[1] <= 25}, lemon, light=lemon_light, outline=lemon_out)
    # 핸들 기둥과 손잡이, 전조등
    fill(cv, thick_line(35, 13, 34.5, 8, 2), TEXT)
    fill(cv, rect(31, 8, 36, 9), TEXT)
    for y in (15, 16, 17):
        cv.put(38, y, rgb("#FFF3C8"))
    # 안장
    part(rect(12, 17, 23, 18, cut=1), rgb("#6E4A30"), outline=rgb("#4A3020"))
    # 강아지 한 덩어리(머리·주둥이·몸통·팔·다리)로 칠해 외곽선이 바깥에만 생기게 한다.
    head = ellipse(24.5, 6.5, 5.5, 4.6) | ellipse(29.5, 7.6, 3.4, 2.5)
    torso = rect(19, 10, 26, 18, cut=2)
    arm = thick_line(24, 12.5, 32, 9.5, 3.2)
    leg = thick_line(21, 17, 28, 18.5, 4) | thick_line(28, 18.5, 29, 23, 3.6)
    dog = head | torso | arm | leg
    part(dog, fur, shade=fur_shade, outline=fur_out)
    inner = dog - edge_of(dog)
    # 빨간 스카프 (타이틀 강아지와 같음). 버튼 바탕이 민트라 민트 앞치마는 묻혀서 뺀다.
    for x, y in torso & inner:
        if y in (10, 11) and (x, y) not in arm:
            cv.put(x, y, DANGER if y == 10 else mix(DANGER, TEXT, 0.25))
    # 팔 아랫선, 허벅지와 몸 사이 선
    for x, y in edge_of(arm) & inner:
        if y >= 11 and x > 25:
            cv.put(x, y, fur_shade)
    # 신발
    part(rect(27, 23, 32, 24, cut=1), TEXT)
    # 늘어진 귀 (얼굴 왼쪽, 그늘색)
    ear = ellipse(21, 8, 1.8, 3)
    for x, y in ear & inner:
        cv.put(x, y, fur_shade)
    for x, y in edge_of(ear) & inner:
        if x <= 21:
            cv.put(x, y, mix(fur_shade, fur_out, 0.5))
    for x, y in ((32, 6), (33, 6), (32, 7), (33, 7)):
        cv.put(x, y, TEXT)                                         # 코
    cv.put(27, 5, TEXT); cv.put(27, 6, TEXT)                      # 눈
    cv.put(30, 10, pink); cv.put(31, 10, pink)                    # 혀
    # 빨간 헬멧 (머리 위 반원 + 앞챙)
    helmet = {p for p in ellipse(24.5, 5.5, 6.2, 5) if p[1] <= 4}
    part(helmet, DANGER, light=mix(DANGER, WHITE, 0.45), shade=mix(DANGER, TEXT, 0.25), outline=red_out)
    fill(cv, rect(22, 4, 32, 4), red_out)
    save(cv.img, "ui_courier")


PAW_W, PAW_HAND, PAW_H = 70, 92, 120  # 너비, 발(9-slice 위 테두리) 높이, 전체 높이 (도트)


def paw():
    """웨딩케이크 배달 연출의 흰 강아지 앞발 (#46). 발등(털) 쪽에서 본 모습: 다리보다 조금 넓은 발에
    길쭉한 발가락 4개(가운데 둘이 길고 앞으로, 바깥 둘은 짧고 뒤로)가 깊은 홈으로 나뉘고, 끝에 뾰족한 발톱이 보인다.
    발 안쪽(왼쪽) 위에 며느리발톱이 툭 튀어나와 강아지 발로 읽히게 한다. 발바닥 젤리는 보이지 않는다.
    아래 다리 부분(y >= PAW_HAND)은 모든 줄이 같아서 9-slice(위 테두리 PAW_HAND)로 세로로 늘려도 도트가 깨지지 않는다.
    털·그늘·외곽선은 ui_courier 강아지와 같은 색. 빛은 왼쪽 위라 오른쪽 가장자리 안쪽에 그늘 띠를 둔다."""
    import sys
    sys.path.insert(0, os.path.dirname(__file__))
    from pixel_kit import Canvas, ellipse, rect, polygon, edge_of

    cv = Canvas(PAW_W, PAW_H)
    fur, fur_shade, fur_out = WHITE, rgb("#DCD3C4"), mix(TEXT, WALL, 0.2)
    fur_light = rgb("#FFFDF8")
    fur_deep = mix(fur_shade, fur_out, 0.4)
    nail, nail_shade, nail_out = rgb("#C9A496"), rgb("#A98274"), rgb("#6E5048")

    leg_x0, leg_x1 = 9, PAW_W - 10
    # 발가락 (가운데 둘이 길고 앞으로). (cx, cy, rx, ry)
    toes = [(13.5, 34, 7.2, 12), (27.5, 22, 7.6, 15.5), (42.5, 22, 7.6, 15.5), (56.5, 34, 7.2, 12)]
    toe_pts = [ellipse(cx, cy, rx, ry) for cx, cy, rx, ry in toes]
    body = ellipse(35, 46, 32, 18) | polygon(
        [(4, 44), (PAW_W - 4, 44), (leg_x1 + 1, 74), (leg_x1 + 1, PAW_HAND), (leg_x0, PAW_HAND), (leg_x0, 74)], PAW_W, PAW_H)
    dew = ellipse(leg_x0 - 0.5, 79, 3.2, 4.5)  # 며느리발톱 혹 (발 안쪽 위)
    hand = body | dew
    for t in toe_pts:
        hand |= t
    hand = {p for p in hand if p[1] < PAW_HAND}
    leg = rect(leg_x0, PAW_HAND, leg_x1, PAW_H - 1)
    shape = hand | leg

    def inside(x, y):
        return (x, y) in shape or y >= PAW_H

    # 발톱: 발가락 끝에서 앞으로 뾰족하게 (밑동 3도트 → 끝 1도트). 발보다 먼저 칠해 발가락이 밑동을 덮는다.
    def claw(cx, top, lean=0):
        pts = set()
        widths = (1, 2, 2, 3, 3, 3, 3)
        for i, w in enumerate(widths):
            y = top - len(widths) + 1 + i
            x0 = int(round(cx - w / 2 + lean * (len(widths) - 1 - i) / 4))
            for x in range(x0, x0 + w):
                pts.add((x, y))
        e = edge_of(pts)
        for x, y in pts:
            cv.put(x, y, nail_out if (x, y) in e else (nail if x <= cx - 0.5 else nail_shade))
    for (cx, cy, rx, ry), lean in zip(toes, (-1, 0, 0, 1)):
        claw(cx, int(cy - ry) + 3, lean)
    # 며느리발톱 끝 (혹 왼쪽으로 조금)
    for x, y in ((leg_x0 - 6, 77), (leg_x0 - 7, 78), (leg_x0 - 6, 78), (leg_x0 - 7, 79), (leg_x0 - 6, 80)):
        cv.put(x, y, nail_out)
    cv.put(leg_x0 - 5, 78, nail); cv.put(leg_x0 - 5, 79, nail); cv.put(leg_x0 - 6, 79, nail)

    # 털: 오른쪽 가장자리 안쪽은 그늘, 왼쪽 위 가장자리 안쪽은 밝게. 다리와 발목(아래 12줄)은 가로로만 따진다.
    for x, y in shape:
        flat = y >= PAW_HAND - 12
        shade = any(not inside(x + d, y if flat else y + d // 2) for d in range(1, 8))
        deep = any(not inside(x + d, y if flat else y + d // 2) for d in range(1, 3))
        light = any(not inside(x - d, y if flat else y - d) for d in range(1, 3))
        c = fur_deep if deep else fur_shade if shade else fur_light if light else fur
        cv.put(x, y, c)

    # 발가락마다 오른쪽 안쪽 그늘 (옆 발가락에 가려진 쪽)
    for t, (cx, cy, rx, ry) in zip(toe_pts[:-1], toes[:-1]):
        for x, y in t:
            if y > cy + ry * 0.6 or (x, y) in edge_of(shape):
                continue
            if any((x + d, y) not in t for d in range(1, 4)):
                cv.put(x, y, fur_shade)
    # 발가락 사이 깊은 홈: 발가락이 갈라지는 곳에서 발등 쪽으로 길게, 끝으로 갈수록 옅게
    for (ax, ay, arx, ary), (bx, by, brx, bry) in zip(toes, toes[1:]):
        gx = int((ax + bx) / 2)
        top = max(int(ay - ary), int(by - bry)) + 5
        for i, y in enumerate(range(top, top + 22)):
            if (gx, y) in hand:
                cv.put(gx, y, fur_out if i < 6 else fur_deep if i < 15 else fur_shade)
                if i < 10 and (gx + 1, y) in hand:
                    cv.put(gx + 1, y, fur_shade)
    # 털결: 다리 방향으로 짧은 결 몇 가닥 (발 부분만)
    for x0, y0 in ((20, 54), (33, 60), (46, 53), (26, 70), (40, 72), (52, 66)):
        for i in range(3):
            cv.put(x0, y0 + i, fur_shade)
    # 며느리발톱 혹 아래 주름
    for x, y in ((leg_x0 + 1, 83), (leg_x0 + 2, 84), (leg_x0 + 3, 84)):
        cv.put(x, y, fur_shade)

    # 바깥 외곽선 (다리 아래 끝은 화면 밖이므로 닫지 않는다)
    for x, y in edge_of(shape):
        if y < PAW_H - 1:
            cv.put(x, y, fur_out)
    for x in (leg_x0, leg_x1):
        cv.put(x, PAW_H - 1, fur_out)
    save(cv.img, "ui_paw")


RIBBON_W, RIBBON_H = 84, 22


def ribbon(name="ui_ribbon", color=None):
    """주문 카드 묶음 위 "주문 목록" 리본 (#24). 84×22 도트.
    룰지 제목 리본(#55, ui_ribbon_title)도 같은 모양이다. 가운데 열(18 ~ W-19)은 띠만 있어 가로 9-slice로 늘린다. 가운데 띠(글자 자리) 뒤로 양쪽 꼬리가 V자로 갈라져
    내려오고, 띠와 꼬리가 만나는 아래 모서리는 접힌 면이라 어둡다. 색은 주 버튼 민트 #6E9C8F
    (윗줄 빛은 흰색 쪽으로, 꼬리는 한 톤 어둡게, 접힘은 더 어둡게). 외곽선은 UI 외곽선 #3B3030.
    글자는 씬에서 TMP로 얹는다 (흰 굵은 글자)."""
    W, H = RIBBON_W, RIBBON_H
    color = color or PRIMARY  # 룰지는 탭 색별로 따로 만든다 (#94)
    band = color
    light = mix(color, WHITE, 0.35)
    tail = mix(color, TEXT, 0.18)
    fold = mix(color, TEXT, 0.45)
    img = Image.new("RGBA", (W, H), CLEAR)
    px = img.load()

    def inside(poly, x, y):
        cx, cy, hit = x + 0.5, y + 0.5, False
        for (x1, y1), (x2, y2) in zip(poly, poly[1:] + poly[:1]):
            if (y1 > cy) != (y2 > cy) and cx < x1 + (cy - y1) * (x2 - x1) / (y2 - y1):
                hit = not hit
        return hit

    def paint(poly, fill, top_light=None):
        cells = {(x, y) for y in range(H) for x in range(W) if inside(poly, x, y)}
        for (x, y) in cells:
            edge = any((x + dx, y + dy) not in cells for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            if edge:
                px[x, y] = OUTLINE
            elif top_light is not None and (x, y - 1) in cells and (x, y - 2) not in cells:
                px[x, y] = top_light
            else:
                px[x, y] = fill

    def mirror(poly):
        return [(W - x, y) for x, y in poly]

    left_tail = [(0, 7), (17, 7), (17, 22), (0, 22), (5, 14.5)]
    left_fold = [(9, 15), (17, 15), (17, 22)]
    for poly, fill in ((left_tail, tail), (left_fold, fold)):
        paint(poly, fill)
        paint(mirror(poly), fill)
    paint([(10, 0), (W - 10, 0), (W - 10, 16), (10, 16)], band, top_light=light)
    save(img, name)


def from_rows(rows, colors, name):
    """문자 격자로 그린 작은 그림 저장. colors에 없는 문자는 투명."""
    img = Image.new("RGBA", (len(rows[0]), len(rows)), CLEAR)
    for y, row in enumerate(rows):
        for x, c in enumerate(row):
            if c in colors:
                img.putpixel((x, y), colors[c])
    save(img, name)


ROUND = 22  # 원형 버튼 지름 (도트)


def round_button(fill, lip_color, light, pressed=False):
    """룰지 여는 원형 버튼 (#55). 22×22 도트 원, 외곽선 #3B3030, 아래 2줄 어두운 턱.
    눌린 모양은 턱 없이 2도트 아래로 내려간 원."""
    img = Image.new("RGBA", (ROUND, ROUND), CLEAR)
    px = img.load()
    r = (ROUND - 2) / 2  # 턱 2줄을 뺀 원의 반지름
    cx = ROUND / 2
    top = 2 if pressed else 0
    cy = top + r
    cells = {(x, y) for y in range(ROUND) for x in range(ROUND)
             if (x + 0.5 - cx) ** 2 + (y + 0.5 - cy) ** 2 <= r * r}
    if not pressed:
        # 턱: 원을 2도트 아래로 내린 모양 중 원 밖으로 나온 부분
        lip_cells = {(x, y + 2) for x, y in cells} - cells
        cells_all = cells | lip_cells
    else:
        lip_cells, cells_all = set(), cells
    for (x, y) in cells_all:
        edge = any((x + dx, y + dy) not in cells_all for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
        if edge:
            px[x, y] = OUTLINE
        elif (x, y) in lip_cells:
            px[x, y] = lip_color
        elif (x, y - 1) in cells_all and (x, y - 2) not in cells_all:
            px[x, y] = light
        else:
            px[x, y] = fill
    return img


def round_button_set():
    """보조 버튼 색(흰 바탕, 판 벽색 턱)의 원형 버튼 세 장. 글자 "?"는 씬의 TMP로 얹는다."""
    toward = BOARD
    save(round_button(PANEL, WALL, PANEL), "ui_button_round")
    save(round_button(mix(PANEL, toward, 0.5), WALL, mix(PANEL, toward, 0.5)), "ui_button_round_highlighted")
    save(round_button(mix(PANEL, WALL, 0.25), WALL, mix(PANEL, WALL, 0.25), pressed=True), "ui_button_round_pressed")


AWNING_W, AWNING_H = 24, 30  # 차양 한 칸 (흰 줄 + 민트 줄), 가로로 반복


def awning(name="ui_awning", color=None):
    """룰지 창 위 차양 (#55). 24×30 도트 한 칸을 가로로 이어 붙인다 (Tiled).
    흰 줄(#FFFFFF)과 민트 줄(주 버튼색)이 번갈아 있고, 아래는 줄마다 반원으로 끝난다(물결).
    반원 안에는 반대 색 작은 점 장식. 빛은 왼쪽 위라 줄마다 오른쪽 끝 한 열이 어둡다. 외곽선은 #3B3030."""
    W, H = AWNING_W, AWNING_H
    color = color or PRIMARY  # 룰지는 탭 색별로 따로 만든다 (#94)
    stripe = 12
    band_bottom = 21  # 줄무늬 사각 부분의 마지막 줄
    r = stripe / 2
    img = Image.new("RGBA", (W, H), CLEAR)
    px = img.load()
    cells = {}
    for i, (base, dot) in enumerate(((PANEL, color), (color, PANEL))):
        x0 = i * stripe
        cx, cy = x0 + r, band_bottom
        for y in range(H):
            for x in range(x0, x0 + stripe):
                if y <= band_bottom or (x + 0.5 - cx) ** 2 + (y + 0.5 - cy) ** 2 <= r * r:
                    cells[(x, y)] = (i, base, dot, cx, cy)
    shade = {PANEL: mix(PANEL, WALL, 0.45), color: mix(color, TEXT, 0.25)}
    light = {PANEL: PANEL, color: mix(color, WHITE, 0.35)}
    for (x, y), (i, base, dot, cx, cy) in cells.items():
        # 가로로 이어 붙이므로 좌우 끝은 옆 칸과 이어진다고 본다.
        def filled(nx, ny):
            return (nx % W, ny) in cells and 0 <= ny < H
        if y == 0 or not filled(x, y + 1) or not filled(x + 1, y) and y > band_bottom or not filled(x - 1, y) and y > band_bottom:
            px[x, y] = OUTLINE
        elif y == 1:
            px[x, y] = light[base]
        elif x == i * stripe + stripe - 1:
            px[x, y] = shade[base]
        else:
            px[x, y] = base
        # 반원 안 점 장식 (2×2)
        if int(cx) - 1 <= x <= int(cx) and band_bottom + 1 <= y <= band_bottom + 2:
            px[x, y] = dot
    save(img, name)


def icons():
    """룰지 창 버튼 위 아이콘 (#55). 흰색으로 그리고 코드에서 칠한다: 누를 수 있으면 텍스트색 #3B3030,
    누를 수 없으면(ui_button_disabled 위) 흰색 그대로."""
    ink = {"X": WHITE}
    from_rows([
        "XX.....XX",
        "XXX...XXX",
        ".XXX.XXX.",
        "..XXXXX..",
        "...XXX...",
        "..XXXXX..",
        ".XXX.XXX.",
        "XXX...XXX",
        "XX.....XX",
    ], ink, "ui_icon_close")
    right = [
        "XX......",
        "XXXX....",
        "XXXXXX..",
        "XXXXXXXX",
        "XXXXXX..",
        "XXXX....",
        "XX......",
    ]
    from_rows(right, ink, "ui_icon_arrow_right")
    from_rows([row[::-1] for row in right], ink, "ui_icon_arrow_left")


# 디저트 단계 사다리 그림자 길 (#75): 두께 28도트, 줄 중심 사이 30도트(꺾이는 중심선 반지름 15).
LADDER_HALF = 14
LADDER_TURN_RADIUS = 15
LADDER_FILL = TEXT[:3] + (0x1F,)
LADDER_EDGE = TEXT[:3] + (0x38,)


def ladder_dot(d):
    """길 중심선에서의 거리 d(도트)에 따른 색: 가장자리 한 도트는 조금 진하게."""
    if d > LADDER_HALF:
        return CLEAR
    return LADDER_EDGE if d > LADDER_HALF - 1 else LADDER_FILL


def ladder_path():
    """사다리 길 조각 세 장. 서로 겹치지 않게 맞대어 놓는다 (반투명이라 겹치면 진해짐).
    - ui_ladder_band: 가로 띠 4×28. 가로로 늘린다
    - ui_ladder_turn: 오른쪽으로 꺾이는 반원 29×58. 왼쪽 가장자리 가운데가 중심, 위 팔이 윗줄 띠, 아래 팔이 아랫줄 띠에 이어진다.
      왼쪽으로 꺾일 때는 좌우로 뒤집어 쓴다
    - ui_ladder_cap: 길 시작의 둥근 머리 14×28 (둥근 쪽이 왼쪽). 길 끝은 좌우로 뒤집어 쓴다"""
    h = LADDER_HALF * 2
    band = Image.new("RGBA", (4, h), CLEAR)
    for y in range(h):
        for x in range(4):
            band.putpixel((x, y), ladder_dot(abs(y + 0.5 - LADDER_HALF)))
    save(band, "ui_ladder_band")

    outer = LADDER_TURN_RADIUS + LADDER_HALF
    turn = Image.new("RGBA", (outer, outer * 2), CLEAR)
    for y in range(outer * 2):
        for x in range(outer):
            r = ((x + 0.5) ** 2 + (y + 0.5 - outer) ** 2) ** 0.5
            turn.putpixel((x, y), ladder_dot(abs(r - LADDER_TURN_RADIUS)))
    save(turn, "ui_ladder_turn")

    cap = Image.new("RGBA", (LADDER_HALF, h), CLEAR)
    for y in range(h):
        for x in range(LADDER_HALF):
            r = ((x + 0.5 - LADDER_HALF) ** 2 + (y + 0.5 - LADDER_HALF) ** 2) ** 0.5
            cap.putpixel((x, y), ladder_dot(r))
    save(cap, "ui_ladder_cap")


def index_tab(name, fill):
    """룰지 오른쪽 인덱스 탭 (#94). 44×14 도트: 왼쪽은 종이 위에 얹히는 네모, 오른쪽 끝은 제비꼬리처럼 V로 파인다.
    윗줄은 밝게, 아랫줄은 어둡게, 외곽선은 #3B3030. 색은 UI 팔레트에서 골랐다 (게이지 금색·주 버튼 민트·위험 빨강·판 벽색)."""
    w, h, notch = 44, 14, 5
    img = Image.new("RGBA", (w, h), CLEAR)
    px = img.load()
    light = mix(fill, WHITE, 0.35)
    lip = mix(fill, TEXT, 0.3)
    for y in range(h):
        # V 홈 깊이: 가운데 두 줄이 가장 깊다
        depth = max(0, notch - (abs(y - (h - 1) / 2) - 0.5))
        depth = int(depth)
        x_end = w - 1 - depth
        for x in range(0, x_end + 1):
            if (x in (0, w - 1)) and y in (0, h - 1):
                continue  # 둥근 모서리
            edge = x == 0 or y in (0, h - 1) or x == x_end
            if edge:
                px[x, y] = OUTLINE
            elif y == 1:
                px[x, y] = light
            elif y == h - 2:
                px[x, y] = lip
            else:
                px[x, y] = fill
    save(img, name)


TAB_COLORS = (("classic", GAUGE), ("shop", PRIMARY), ("oven", DANGER), ("mouse", rgb("#CC7735")))


def index_tabs():
    """탭 4장과, 그 탭의 장에서 쓰는 제목 리본·차양 (탭 색으로 줄무늬가 번갈아 나온다)."""
    for key, color in TAB_COLORS:
        index_tab(f"ui_tab_{key}", color)
        ribbon(f"ui_ribbon_title_{key}", color)
        awning(f"ui_awning_{key}", color)


def main():
    # 패널 (주문 카드·창): 흰 바탕, 아래 그림자 1줄. 12×12 도트, 테두리 L/R/T 3, B 4.
    save(box(12, 12, PANEL, lip=1, lip_color=BOARD, shadow=1), "ui_panel")
    # 큰 창 (일시정지·게임오버·모드 선택): 배경색 바탕.
    save(box(12, 12, BG, lip=1, lip_color=BOARD, shadow=1), "ui_window")
    # 주 버튼 (시작·판매·배달·다시 하기·재개)
    button_set("ui_button_primary", PRIMARY, mix(PRIMARY, TEXT, 0.4), mix(PRIMARY, WHITE, 0.35))
    # 보조 버튼 (일시정지·모드 선택 돌아가기)
    button_set("ui_button_secondary", PANEL, WALL, PANEL)
    # 누를 수 없는 버튼: 판 벽색을 어둡게 눌러 흰 글자가 읽히게 하고, 윗줄 빛은 뺀다.
    # 흰 글자와 대비 4.5:1 이상이 되게 충분히 어둡게 (#21: 회색 바탕에 글자가 묻히던 문제).
    save(box(16, 16, mix(WALL, TEXT, 0.55), lip=2, lip_color=mix(WALL, TEXT, 0.8), outline=OUTLINE),
         "ui_button_disabled")
    # 게이지 틀 (8×8 도트, 테두리 2): 판 안쪽색 바탕. 채움은 ui_gauge_fill(흰색, 코드에서 칠함).
    save(box(8, 8, BOARD), "ui_gauge_frame")
    save(Image.new("RGBA", (4, 4), WHITE), "ui_gauge_fill")
    heart()
    star()
    check()
    slider_handle()
    courier()
    paw()
    ribbon()
    # 룰지 (#55)
    ribbon("ui_ribbon_title")
    round_button_set()
    awning()
    icons()
    # 디저트 단계 사다리 (#75)
    ladder_path()
    # 룰지 인덱스 탭 (#94)
    index_tabs()


if __name__ == "__main__":
    main()
