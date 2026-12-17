"""특수 이벤트(#79, #89) 그림 생성기. 도트 하나 = 조각 도트 (Pixels Per Unit 22.5, Point 필터).

    python Tools/make_event_sprites.py   # Assets/Sprites/Events/ 에 PNG 쓰기

- oven.png        (56×64) 판 오른쪽 옆에 놓는 오븐. 앞에서 본 모습. 굴뚝에서 연기가 난다 (연기는 파티클).
- bellows.png     (28×20) 오븐 예열 때 오븐 옆에 나타나는 풀무 (#93). 왼쪽이 노즐(오븐 쪽), 오른쪽이 손잡이.
- oven_open_1/2.png (56×64) 조각을 끌고 오븐 위에 올렸을 때 문이 반쯤/활짝 열린 모습 (#103). 닫힌 그림과 실루엣이 같다.
- oven_bubble.png (64×34) 오븐 고장 말풍선 바탕. 흰 바탕, #3B3030 외곽선, 아래 그림자, 왼쪽 아래로 꼬리. 안은 비워 둔다 (그림·글자는 씬에서 얹는다).

색은 docs/art-style-guide.md의 UI 팔레트와 구운 색 계열. 외곽선은 검정이 아니라 그 면의 어두운 톤.
"""
import os

from pixel_kit import Canvas, alpha, fill, mix, outline_only, polygon, rect, rgb

ROOT = os.path.normpath(os.path.join(os.path.dirname(__file__), ".."))
OUT = os.path.join(ROOT, "Assets", "Sprites", "Events")

INK = rgb("#3B3030")        # UI 외곽선·텍스트색
WALL = rgb("#B9A58C")       # 판 벽
BODY = rgb("#E2D8C8")       # 판 안쪽 (오븐 몸통 바탕)
BODY_LIGHT = rgb("#F3ECDF")
BODY_SHADE = rgb("#CDBFA9")
OUTLINE = rgb("#5C4538")    # 오븐 외곽선 (몸통색의 어두운 톤)
RED = rgb("#C8553D")
GOLD = rgb("#D9A441")
MINT = rgb("#6E9C8F")
EMBER_LOW = rgb("#C8553D")
EMBER_MID = rgb("#E88F3A")
EMBER_HIGH = rgb("#F5C26B")


def draw_open_door(cv, level):
    """문이 아래로 젖혀지며 열린다 (앞에서 보면 문이 눕는 만큼 납작해진다). 안은 어두운 칸에 바닥 쪽 불빛과 선반."""
    cavity = rect(9, 28, 46, 53)
    fill(cv, cavity, INK)
    fill(cv, rect(10, 29, 45, 52), mix(INK, EMBER_LOW, 0.3))
    fill(cv, rect(10, 40, 45, 52), mix(INK, EMBER_LOW, 0.75))
    fill(cv, rect(10, 46, 45, 52), EMBER_MID)
    fill(cv, rect(10, 50, 45, 52), EMBER_HIGH)
    for x in range(10, 46):                       # 선반 줄
        cv.put(x, 41, mix(WALL, INK, 0.45))
    for y in range(28, 54):                       # 안쪽 가장자리 그늘
        cv.put(9, y, OUTLINE)
        cv.put(46, y, OUTLINE)
    for x in range(9, 47):
        cv.put(x, 28, OUTLINE)
    # 문: 아래 가장자리(경첩)에 붙어 납작해진다
    top = 41 if level == 1 else 51
    door = rect(7, top, 48, 54, cut=2 if level == 1 else 1)
    fill(cv, door, BODY_SHADE)
    for (x, y) in door:
        if (x - 1, y) not in door or (x + 1, y) not in door or (x, y - 1) not in door or (x, y + 1) not in door:
            cv.put(x, y, OUTLINE)
    # 손잡이 막대는 문 윗가장자리를 따라 내려온다
    hy = top + 2 if level == 1 else top + 1
    fill(cv, rect(11, hy, 44, hy + (2 if level == 1 else 1)), WALL)
    fill(cv, rect(11, hy, 44, hy), mix(WALL, BODY_LIGHT, 0.5))
    if level == 1:                                 # 반쯤 열린 문의 유리창 (납작)
        fill(cv, rect(12, top + 6, 43, top + 9), INK)
        for x in range(12, 44):
            cv.put(x, top + 5, mix(WALL, INK, 0.2))


def make_oven(open_level=0):
    """open_level 0 = 닫힘(oven.png), 1 = 문이 반쯤 열림(oven_open_1), 2 = 활짝 열림(oven_open_2). 같은 56×64 캔버스."""
    cv = Canvas(56, 64)

    # 굴뚝 (위 오른쪽)
    chimney = rect(38, 0, 49, 12)
    fill(cv, chimney, WALL)
    fill(cv, rect(38, 0, 49, 1), mix(WALL, INK, 0.35))        # 굴뚝 입구 그늘
    fill(cv, rect(38, 2, 39, 12), mix(WALL, BODY_LIGHT, 0.4))  # 왼쪽 빛
    fill(cv, rect(48, 2, 49, 12), mix(WALL, INK, 0.25))        # 오른쪽 그늘

    # 몸통
    body = rect(2, 10, 53, 58, cut=3)
    fill(cv, body, BODY)
    fill(cv, rect(4, 12, 6, 54), BODY_LIGHT)                   # 왼쪽 빛
    fill(cv, rect(49, 12, 51, 54), BODY_SHADE)                 # 오른쪽 그늘
    fill(cv, rect(4, 56, 51, 57), BODY_SHADE)                  # 아래 그늘
    # 외곽선: 몸통 가장자리
    for (x, y) in body:
        if (x - 1, y) not in body or (x + 1, y) not in body or (x, y - 1) not in body or (x, y + 1) not in body:
            cv.put(x, y, OUTLINE)
    # 굴뚝 외곽선
    for y in range(0, 11):
        cv.put(38, y, OUTLINE)
        cv.put(49, y, OUTLINE)
    for x in range(38, 50):
        cv.put(x, 0, OUTLINE)

    # 윗 조작판: 벽색 띠 + 손잡이 세 개
    fill(cv, rect(5, 13, 50, 21), WALL)
    fill(cv, rect(5, 13, 50, 13), mix(WALL, BODY_LIGHT, 0.45))  # 윗줄 빛
    fill(cv, rect(5, 21, 50, 21), mix(WALL, INK, 0.3))          # 아랫줄 그늘
    for cx, color in ((13, RED), (22, GOLD), (31, MINT)):
        fill(cv, rect(cx - 2, 15, cx + 2, 19, cut=2), mix(color, INK, 0.0))
        fill(cv, rect(cx - 2, 15, cx - 1, 16), mix(color, BODY_LIGHT, 0.45))  # 반짝
        for (x, y) in rect(cx - 2, 15, cx + 2, 19, cut=2):
            if x in (cx - 2, cx + 2) or y in (15, 19):
                cv.put(x, y, mix(color, INK, 0.5))
    # 온도 표시 불빛
    fill(cv, rect(43, 15, 48, 19, cut=2), mix(EMBER_HIGH, INK, 0.0))
    for (x, y) in rect(43, 15, 48, 19, cut=2):
        if x in (43, 48) or y in (15, 19):
            cv.put(x, y, mix(EMBER_MID, INK, 0.5))

    if open_level == 0:
        # 문 손잡이 (문 위 가로 막대)
        fill(cv, rect(11, 24, 44, 26), WALL)
        fill(cv, rect(11, 24, 44, 24), mix(WALL, BODY_LIGHT, 0.5))
        fill(cv, rect(11, 26, 44, 26), mix(WALL, INK, 0.35))

        # 문과 유리창
        door = rect(7, 28, 48, 54, cut=2)
        fill(cv, door, BODY_SHADE)
        for (x, y) in door:
            if (x - 1, y) not in door or (x + 1, y) not in door or (x, y - 1) not in door or (x, y + 1) not in door:
                cv.put(x, y, OUTLINE)
        window = rect(12, 32, 43, 49)
        fill(cv, window, INK)
        # 안쪽 불빛: 아래가 밝다 (3단 계단)
        fill(cv, rect(13, 33, 42, 48), mix(INK, EMBER_LOW, 0.35))
        fill(cv, rect(13, 40, 42, 48), mix(INK, EMBER_LOW, 0.8))
        fill(cv, rect(13, 44, 42, 48), EMBER_MID)
        fill(cv, rect(13, 47, 42, 48), EMBER_HIGH)
        # 유리 반사 (왼쪽 위 대각선 두 줄)
        for i in range(5):
            cv.put(15 + i, 38 - i, alpha(rgb("#FFFFFF"), 150))
        for i in range(3):
            cv.put(21 + i, 38 - i, alpha(rgb("#FFFFFF"), 110))
        # 창틀
        for x in range(12, 44):
            cv.put(x, 32, mix(WALL, INK, 0.2))
        for y in range(32, 50):
            cv.put(12, y, mix(WALL, INK, 0.2))
            cv.put(43, y, mix(WALL, INK, 0.2))
        for x in range(12, 44):
            cv.put(x, 49, mix(WALL, INK, 0.2))

    else:
        draw_open_door(cv, open_level)

    # 발
    for x0 in (6, 43):
        foot = rect(x0, 58, x0 + 6, 62, cut=1)
        fill(cv, foot, OUTLINE)
        fill(cv, rect(x0 + 1, 58, x0 + 5, 60), mix(OUTLINE, WALL, 0.35))
    return cv


def make_bubble():
    w, h = 64, 34   # 쿠키 그림(23도트)과 글자를 나란히 담을 수 있게 넓다 (#90)
    cv = Canvas(w, h)
    box = rect(0, 0, w - 1, 25, cut=3)
    # 아래 그림자 한 줄
    for (x, y) in rect(1, 1, w - 2, 26, cut=3):
        if (x, y) not in box:
            cv.put(x, y, mix(INK, rgb("#FFFFFF"), 0.75))
    fill(cv, box, rgb("#FFFFFF"))
    for (x, y) in box:
        if (x - 1, y) not in box or (x + 1, y) not in box or (x, y - 1) not in box or (x, y + 1) not in box:
            cv.put(x, y, INK)
    # 꼬리: 왼쪽 아래로 (오븐 쪽)
    tail = polygon([(8, 25), (20, 25), (9, 33)], w, h)
    fill(cv, tail, rgb("#FFFFFF"))
    for (x, y) in tail:
        if (x - 1, y) not in tail or (x + 1, y) not in tail or (x, y + 1) not in tail:
            cv.put(x, y, INK)
    # 꼬리 밑동은 판과 이어지게 흰색으로 덮는다 (외곽선 끊김)
    for x in range(10, 20):
        cv.put(x, 25, rgb("#FFFFFF"))
    return cv


def make_bellows():
    leather_dark = rgb("#864123")
    leather = rgb("#AE683B")
    leather_light = rgb("#D8934E")
    wood = rgb("#7E3E25")
    wood_light = rgb("#9F6145")
    line = rgb("#5C2D1B")
    cv = Canvas(28, 20)

    # 노즐 (왼쪽): 판 벽색 쇠 대롱
    nozzle = rect(0, 8, 7, 11)
    fill(cv, nozzle, WALL)
    fill(cv, rect(0, 8, 7, 8), mix(WALL, BODY_LIGHT, 0.45))
    fill(cv, rect(0, 11, 7, 11), mix(WALL, INK, 0.3))
    outline_only(cv, nozzle, line)

    # 주름 몸통: 노즐 쪽이 좁고 손잡이 쪽이 넓은 사다리꼴
    body = polygon([(7, 6), (21, 1), (21, 18), (7, 13)], 28, 20)
    fill(cv, body, leather)
    for (x, y) in body:
        if y <= 6 + (x - 7) * -5 / 14 + 1.5:
            cv.put(x, y, leather_light)          # 윗줄 빛
        elif y >= 13 + (x - 7) * 5 / 14 - 1.5:
            cv.put(x, y, leather_dark)           # 아랫줄 그늘
    for x in (10, 13, 16, 19):                   # 주름 홈
        for (px, py) in body:
            if px == x:
                cv.put(px, py, leather_dark)
    outline_only(cv, body, line)

    # 손잡이 (오른쪽): 나무 판 + 손잡이 막대
    plate = rect(21, 0, 23, 19)
    fill(cv, plate, wood)
    fill(cv, rect(21, 1, 21, 18), wood_light)
    outline_only(cv, plate, line)
    grip = rect(24, 7, 27, 12)
    fill(cv, grip, wood)
    fill(cv, rect(24, 8, 27, 8), wood_light)
    outline_only(cv, grip, line)
    return cv


def main():
    os.makedirs(OUT, exist_ok=True)
    make_oven().save(os.path.join(OUT, "oven.png"))
    make_oven(1).save(os.path.join(OUT, "oven_open_1.png"))
    make_oven(2).save(os.path.join(OUT, "oven_open_2.png"))
    make_bubble().save(os.path.join(OUT, "oven_bubble.png"))
    make_bellows().save(os.path.join(OUT, "bellows.png"))
    print("→", OUT)


if __name__ == "__main__":
    main()
