"""룰지(#55) 그림: 실제 게임 화면 캡처에서 항목 옆에 둘 부분을 잘라 낸다.

실행: python Tools/make_rulebook_captures.py <캡처 폴더>  →  Assets/Sprites/Rulebook/*.png 를 다시 쓴다.

캡처 만들기 (Play Mode, 1920×1080):
  1. AgentScripts/Shot55_Classic.cs  → classic.png
  2. AgentScripts/Shot55_Shop.cs     → shop.png
  3. AgentScripts/Shot55_Selling.cs  → selling.png
  4. AgentScripts/Shot64_CloseShop.cs → close.png (#64)
  각 스크립트가 판을 차려 두고 에디터를 일시정지하면
  `unity command capture game_view --width 1920 --height 1080 --output-path <캡처 폴더>/<이름>.png`로 찍는다.

- 1080p 화면은 UI·조각 도트 하나가 4px이라, 자르는 상자를 4px 격자에 맞춰 도트가 잘리지 않게 한다.
- 빨간 동그라미·화살표는 그림에 굽지 않는다. 룰지가 PixelMarks로 픽셀 선을 덧그린다
  (자리는 AgentScripts/SetupRulebook55.cs의 항목 데이터, 이 표와 같은 화면 좌표).
- 임포트 설정(Point 필터, 무압축, Pixels Per Unit 100)은 SetupRulebook55.cs가 맞춘다.
"""
import os
import sys

from PIL import Image

OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "Sprites", "Rulebook")

# 이름: (캡처, 왼쪽, 위, 오른쪽, 아래)  — 1920×1080 화면 좌표
CROPS = {
    "rule_classic_drop": ("classic", 1140, 80, 1560, 340),
    "rule_classic_merge": ("classic", 652, 880, 992, 1000),
    "rule_classic_dough": ("classic", 1112, 888, 1240, 1000),
    "rule_deadline": ("classic", 632, 172, 1292, 340),
    "rule_shop_score": ("shop", 20, 20, 308, 164),
    "rule_shop_hearts": ("shop", 848, 8, 1072, 84),
    "rule_shop_card": ("shop", 160, 284, 580, 504),
    "rule_shop_whip": ("shop", 928, 900, 1028, 996),
    "rule_shop_cake": ("shop", 660, 760, 860, 992),
    "rule_shop_delivery": ("shop", 1600, 116, 1900, 392),
    "rule_selling_card": ("selling", 160, 284, 580, 504),
    "rule_selling_board": ("selling", 648, 600, 1272, 996),
    "rule_shop_close": ("close", 1320, 900, 1760, 1052),
}


def snap(v):
    return int(round(v / 4)) * 4


def main():
    if len(sys.argv) < 2:
        sys.exit("사용법: python Tools/make_rulebook_captures.py <캡처 폴더>")
    src = sys.argv[1]
    os.makedirs(OUT, exist_ok=True)
    shots = {}
    for name, (shot, x0, y0, x1, y1) in CROPS.items():
        path = os.path.join(src, shot + ".png")
        if shot not in shots and not os.path.exists(path):
            print(name, "건너뜀:", shot + ".png 없음 (기존 그림 유지)")
            continue
        if shot not in shots:
            img = Image.open(path).convert("RGBA")
            if img.size != (1920, 1080):
                sys.exit(f"{shot}.png 크기 {img.size}: 1920×1080 캡처가 필요하다")
            shots[shot] = img
        box = tuple(snap(v) for v in (x0, y0, x1, y1))
        shots[shot].crop(box).save(os.path.join(OUT, name + ".png"))
        print(name, box)


if __name__ == "__main__":
    main()
