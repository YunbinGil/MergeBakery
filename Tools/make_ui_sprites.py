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


if __name__ == "__main__":
    main()
