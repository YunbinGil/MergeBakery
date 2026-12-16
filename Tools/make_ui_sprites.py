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
    save(box(16, 16, mix(WALL, TEXT, 0.25), lip=2, lip_color=mix(WALL, TEXT, 0.5), outline=mix(OUTLINE, WALL, 0.3)),
         "ui_button_disabled")
    # 게이지 틀 (8×8 도트, 테두리 2): 판 안쪽색 바탕. 채움은 ui_gauge_fill(흰색, 코드에서 칠함).
    save(box(8, 8, BOARD), "ui_gauge_frame")
    save(Image.new("RGBA", (4, 4), WHITE), "ui_gauge_fill")
    heart()


if __name__ == "__main__":
    main()
