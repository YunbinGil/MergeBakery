"""배경 생성기들이 함께 쓰는 도트 그리기 도우미.

- 색은 (r, g, b, a) 튜플. rgb("#RRGGBB")로 만든다.
- 도형은 점 집합(mask)으로 만들고, fill_shaded로 칠한다: 왼쪽 위 빛 → 하이라이트, 오른쪽 아래 → 그림자,
  가장자리 → 외곽선 (art-style-guide: 외곽선은 그 물체 색의 어두운 톤, 검은 선 아님).
"""
import math
import random

from PIL import Image, ImageDraw


def rgb(h, a=255):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (a,)


def mix(a, b, t):
    return tuple(round(x + (y - x) * t) for x, y in zip(a, b))


def alpha(c, a):
    return c[:3] + (a,)


class Canvas:
    def __init__(self, w, h, fill=(0, 0, 0, 0)):
        self.w, self.h = w, h
        self.img = Image.new("RGBA", (w, h), fill)
        self.px = self.img.load()

    def inside(self, x, y):
        return 0 <= x < self.w and 0 <= y < self.h

    def put(self, x, y, c):
        """알파가 255 미만이면 아래 색과 섞는다."""
        x, y = int(x), int(y)
        if not self.inside(x, y):
            return
        if c[3] >= 255:
            self.px[x, y] = c
            return
        if c[3] <= 0:
            return
        under = self.px[x, y]
        t = c[3] / 255
        out_a = under[3] + (255 - under[3]) * t
        if out_a <= 0:
            return
        rgbv = tuple(round((c[i] * c[3] + under[i] * under[3] * (1 - t)) / out_a) for i in range(3))
        self.px[x, y] = rgbv + (round(out_a),)

    def get(self, x, y):
        return self.px[int(x), int(y)]

    def save(self, path):
        self.img.save(path)


# ── 도형 (점 집합) ────────────────────────────────────────────────

def _mask(w, h, draw_fn):
    m = Image.new("L", (w, h), 0)
    draw_fn(ImageDraw.Draw(m))
    px = m.load()
    return {(x, y) for y in range(h) for x in range(w) if px[x, y] > 127}


def ellipse(cx, cy, rx, ry):
    pts = set()
    for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
        for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
            if ((x + 0.5 - cx) / rx) ** 2 + ((y + 0.5 - cy) / ry) ** 2 <= 1.0:
                pts.add((x, y))
    return pts


def rect(x0, y0, x1, y1, cut=0):
    """[x0, x1] × [y0, y1] (포함). cut: 모서리를 계단으로 깎는 도트 수."""
    pts = set()
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            dx = min(x - x0, x1 - x)
            dy = min(y - y0, y1 - y)
            if dx + dy < cut:
                continue
            pts.add((x, y))
    return pts


def polygon(points, w=600, h=400):
    return _mask(w, h, lambda d: d.polygon(points, fill=255))


def thick_line(x0, y0, x1, y1, width):
    """두께 있는 선분 (끝이 둥글다)."""
    pts = set()
    r = width / 2
    minx, maxx = int(min(x0, x1) - r) - 1, int(max(x0, x1) + r) + 2
    miny, maxy = int(min(y0, y1) - r) - 1, int(max(y0, y1) + r) + 2
    dx, dy = x1 - x0, y1 - y0
    ll = dx * dx + dy * dy
    for y in range(miny, maxy):
        for x in range(minx, maxx):
            px, py = x + 0.5, y + 0.5
            t = 0 if ll == 0 else max(0, min(1, ((px - x0) * dx + (py - y0) * dy) / ll))
            qx, qy = x0 + t * dx, y0 + t * dy
            if (px - qx) ** 2 + (py - qy) ** 2 <= r * r:
                pts.add((x, y))
    return pts


def edge_of(pts):
    """4방향 이웃 중 하나라도 밖이면 가장자리."""
    return {(x, y) for (x, y) in pts
            if (x - 1, y) not in pts or (x + 1, y) not in pts or (x, y - 1) not in pts or (x, y + 1) not in pts}


def bbox(pts):
    xs = [p[0] for p in pts]
    ys = [p[1] for p in pts]
    return min(xs), min(ys), max(xs), max(ys)


# ── 칠하기 ───────────────────────────────────────────────────────

def fill(cv, pts, c):
    for x, y in pts:
        cv.put(x, y, c)


def fill_shaded(cv, pts, base, light=None, shade=None, outline=None, hi=None,
                light_at=0.45, shade_at=-0.4, hi_at=0.8):
    """둥근 물체처럼 칠한다. 도형 상자 안의 위치로 빛을 정한다 (왼쪽 위가 밝음)."""
    if not pts:
        return
    x0, y0, x1, y1 = bbox(pts)
    cx, cy = (x0 + x1 + 1) / 2, (y0 + y1 + 1) / 2
    rx, ry = max(1, (x1 - x0 + 1) / 2), max(1, (y1 - y0 + 1) / 2)
    edge = edge_of(pts) if outline else set()
    for x, y in pts:
        if (x, y) in edge:
            cv.put(x, y, outline)
            continue
        u, v = (x + 0.5 - cx) / rx, (y + 0.5 - cy) / ry
        l = -(u * 0.7 + v * 0.7)
        c = base
        if hi is not None and l > hi_at:
            c = hi
        elif light is not None and l > light_at:
            c = light
        elif shade is not None and l < shade_at:
            c = shade
        cv.put(x, y, c)


def outline_only(cv, pts, c):
    fill(cv, edge_of(pts), c)


def drop_shadow(cv, pts, dx=2, dy=2, c=(59, 48, 48, 60)):
    for x, y in pts:
        q = (x + dx, y + dy)
        if q not in pts:
            cv.put(q[0], q[1], c)


def ring(cx, cy, r_out, r_in, ry_scale=1.0):
    return ellipse(cx, cy, r_out, r_out * ry_scale) - ellipse(cx, cy, r_in, r_in * ry_scale)


def dust(cv, rng, cx, cy, sx, sy, count, c=(250, 248, 242, 255), amin=70, amax=190):
    """밀가루 가루: 정규분포로 흩뿌린 반투명 흰 점."""
    for _ in range(count):
        x = round(rng.gauss(cx, sx))
        y = round(rng.gauss(cy, sy))
        cv.put(x, y, alpha(c, rng.randint(amin, amax)))


def scale_up(img, k):
    return img.resize((img.width * k, img.height * k), Image.NEAREST)


__all__ = [n for n in dir() if not n.startswith("_")] + ["math", "random"]
