"""생쥐 출몰 이벤트(#91) 생쥐 그림 생성기. 도트 하나 = 조각 도트 (Pixels Per Unit 22.5, Point 필터).

    python Tools/make_mouse_sprites.py   # Assets/Sprites/Events/ 에 PNG 쓰기

참고 이미지의 만화 생쥐(갈색 몸, 연한 배, 큰 분홍 귀, 커다란 눈, 가는 꼬리)를 따르되 픽셀아트로 새로 그린다.
모두 오른쪽을 보고 있다 (왼쪽 가장자리로 나갈 땐 게임에서 좌우로 뒤집는다). 피벗은 그림 가운데.

- mouse_run_0.png (44×38) 달리기 1: 앞발을 뻗어 조각을 물고(잡고) 뒷발은 뒤로 찬다.
- mouse_run_1.png (44×38) 달리기 2: 다리가 엇갈려 모인 모습. 0과 번갈아 보여 달리는 느낌.
- mouse_flee.png  (44×38) 쫓겨남: 놀라 눈이 커지고 앞발을 들어 올리고 뛰어오른다.

색은 art-style-guide.md "특수 이벤트"의 생쥐 색 (조각 색 계열의 갈색 + UI 외곽선처럼 몸색의 어두운 톤).
"""
import os

from pixel_kit import Canvas, alpha, ellipse, fill, fill_shaded, mix, outline_only, rgb, thick_line

ROOT = os.path.normpath(os.path.join(os.path.dirname(__file__), ".."))
OUT = os.path.join(ROOT, "Assets", "Sprites", "Events")

FUR = rgb("#C07A36")
FUR_LIGHT = rgb("#D99A52")
FUR_SHADE = rgb("#9A5A28")
LINE = rgb("#4E2C18")
BELLY = rgb("#F3D79B")
BELLY_SHADE = rgb("#DDB878")
EAR_IN = rgb("#F2A9A0")
EAR_IN_SHADE = rgb("#D98585")
TAIL = rgb("#D98F7A")
WHITE = rgb("#FFFFFF")
INK = rgb("#2A1A12")
NOSE = rgb("#7A3A3A")
W, H = 44, 38


def part(cv, pts, base, light=None, shade=None):
    fill_shaded(cv, pts, base, light=light, shade=shade, outline=LINE)


def draw_arms(cv, arms, lift):
    for (x0, y0, x1, y1) in arms:
        arm = thick_line(x0, y0 + lift, x1, y1 + lift, 4)
        hand = ellipse(x1, y1 + lift, 3, 2.8)
        shape = arm | hand
        fill(cv, shape, FUR)
        outline_only(cv, shape, LINE)
        fill(cv, {(x, y) for (x, y) in hand if (x, y) not in {q for q in shape if False}} - set(), FUR_LIGHT)
        outline_only(cv, hand, LINE)


def make_mouse(frame):
    cv = Canvas(W, H)
    flee = frame == "flee"
    # 달리기 0: 뒷발이 뒤로 쭉, 1: 다리가 모임, flee: 뛰어올라 몸이 떠 있음
    lift = 0 if flee else 3   # 달리는 몸은 아래쪽, 뛰어오른 몸은 위쪽

    # 꼬리: 몸 뒤에서 위로 휘어 오른다
    tail_pts = []
    for (x0, y0, x1, y1) in ((11, 22, 6, 21), (6, 21, 3, 17), (3, 17, 2, 11)) if not flee else \
            ((11, 21, 6, 19), (6, 19, 3, 14), (3, 14, 3, 8)):
        tail_pts += list(thick_line(x0, y0 + lift, x1, y1 + lift, 2))
    tail = set(tail_pts)
    fill(cv, tail, TAIL)
    outline_only(cv, tail, LINE)
    fill(cv, tail, TAIL)  # 꼬리는 얇아서 외곽선이 안쪽 색을 덮지 않게 다시 칠한다
    for (x, y) in tail:
        if (x - 1, y) not in tail and (x, y - 1) not in tail:
            cv.put(x, y, mix(TAIL, LINE, 0.55))

    # 뒷다리 (몸 뒤에 깔린다)
    if frame == 0:
        legs = [((15, 28, 9, 32), 4), ((19, 29, 22, 33), 4)]
    elif frame == 1:
        legs = [((16, 29, 14, 33), 4), ((19, 29, 24, 31), 4)]
    else:
        legs = [((15, 26, 7, 28), 4), ((18, 27, 11, 31), 4)]
    for (x0, y0, x1, y1), wd in legs:
        leg = thick_line(x0, y0 + lift, x1, y1 + lift, wd)
        part(cv, leg, FUR_SHADE)
        foot = ellipse(x1, y1 + lift, 3.2, 2.2)
        part(cv, foot, BELLY, shade=BELLY_SHADE)

    # 몸통: 둥근 밤톨 모양 (왼쪽이 크고 머리 쪽이 좁다)
    body = ellipse(21, 23 + lift, 11, 8.5)
    part(cv, body, FUR, light=FUR_LIGHT, shade=FUR_SHADE)
    belly = ellipse(24, 26 + lift, 6, 5)
    fill_shaded(cv, belly, BELLY, shade=BELLY_SHADE)

    # 귀: 머리 뒤쪽 위에 커다란 둥근 귀. 안쪽은 분홍
    ear = ellipse(25, 8 + lift, 7.5, 8.5)
    part(cv, ear, FUR, light=FUR_LIGHT)
    ear_in = ellipse(25.5, 9.5 + lift, 4.8, 6.2)
    fill_shaded(cv, ear_in, EAR_IN, shade=EAR_IN_SHADE)

    if flee:  # 번쩍 든 팔은 머리 뒤에서 솟는다
        draw_arms(cv, [(29, 20, 37, 5), (32, 21, 41, 9)], lift)

    # 머리
    head = ellipse(31, 16 + lift, 9.5, 8)
    part(cv, head, FUR, light=FUR_LIGHT, shade=FUR_SHADE)
    # 주둥이 (연한 색, 앞으로 튀어나옴)
    muzzle = ellipse(37, 19 + lift, 5.5, 4.5)
    fill_shaded(cv, muzzle, BELLY, shade=BELLY_SHADE, outline=LINE)
    # 코
    nose = ellipse(41, 17.5 + lift, 2, 1.8)
    fill(cv, nose, INK)
    cv.put(40, 16 + lift, rgb("#8A6A6A"))
    # 입꼬리
    for x in range(36, 40):
        cv.put(x, 21 + lift, LINE)

    # 눈: 크고 길쭉한 흰자 + 눈동자
    eye_ry = 4.6 if flee else 3.8
    eye = ellipse(33.5, 12.5 + lift, 3.2, eye_ry)
    fill(cv, eye, WHITE)
    outline_only(cv, eye, LINE)
    pupil = ellipse(34.5, 13.5 + lift, 1.4, 2.0 if not flee else 1.2)
    fill(cv, pupil, INK)
    cv.put(34, 12 + lift, WHITE)
    # 눈썹/속눈썹
    cv.put(31, 8 + lift, LINE)
    cv.put(32, 7 + lift, LINE)
    cv.put(34, 7 + lift, LINE)

    # 수염: 주둥이에서 앞으로 세 가닥
    for dy, ln in ((-1, 5), (1, 5), (3, 4)):
        for i in range(ln):
            cv.put(40 + i, 19 + dy + (i // 3) * (1 if dy >= 1 else -1) + lift, mix(LINE, WHITE, 0.25))

    # 앞발: 조각을 붙잡는 두 팔을 주둥이 앞으로 뻗는다 (flee는 놀라 번쩍 든다)
    if not flee:
        draw_arms(cv, [(28, 25, 38, 26), (30, 28, 39, 29)], lift)
    return cv


def main():
    os.makedirs(OUT, exist_ok=True)
    make_mouse(0).save(os.path.join(OUT, "mouse_run_0.png"))
    make_mouse(1).save(os.path.join(OUT, "mouse_run_1.png"))
    make_mouse("flee").save(os.path.join(OUT, "mouse_flee.png"))
    print("→", OUT)


if __name__ == "__main__":
    main()
