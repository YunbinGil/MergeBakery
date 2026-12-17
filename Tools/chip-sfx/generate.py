"""
칩 효과음·임시 소리 생성기 (sfxr 방식). docs/sound-style-guide.md 기준.

    python Tools/chip-sfx/generate.py                  # Assets/Audio/ 에 WAV 쓰기
    python Tools/chip-sfx/generate.py --preview <폴더>  # 미리듣기용 파일과 index.html도 함께

- 칩 소리(sfx_*)는 모두 이 파일의 같은 합성기, 같은 계열 파형(사각파·삼각파 중심, 필요하면 노이즈)으로 만든다.
  소리마다 파라미터가 아래 SFX 표에 그대로 남아 있어서 다시 만들 수 있다.
- tmp_* 는 임시 파일이다. 실제 소리 자리(드롭·머지 질감, 휘핑크림, 오븐, 판매, 배달)를
  나중에 CC0 파일로 바꿀 때까지 쓴다. BGM은 만들지 않는다 (Assets/Audio/Bgm의 bgm_menu·bgm_play).
- 출력: 모노 44.1kHz 16비트. 결과는 시드 고정이라 매번 같다.
"""
import argparse
import base64
import json
import math
import os
import wave

import numpy as np

SR = 44100
ROOT = os.path.normpath(os.path.join(os.path.dirname(__file__), "..", ".."))
SFX_DIR = os.path.join(ROOT, "Assets", "Audio", "Sfx")


def note(name):
    """'C5' → Hz. 샵만 쓴다 (C#5)."""
    names = {"C": 0, "C#": 1, "D": 2, "D#": 3, "E": 4, "F": 5, "F#": 6, "G": 7, "G#": 8, "A": 9, "A#": 10, "B": 11}
    pitch, octave = name[:-1], int(name[-1])
    midi = 12 * (octave + 1) + names[pitch]
    return 440.0 * 2 ** ((midi - 69) / 12)


# ── 합성기 ─────────────────────────────────────────────

def osc(wave_type, freq, duty=0.5, rng=None):
    """freq: 샘플별 주파수 배열. sfxr처럼 노이즈는 주기마다 값을 새로 뽑는다."""
    phase = np.cumsum(freq / SR) % 1.0
    if wave_type == "square":
        return np.where(phase < duty, 1.0, -1.0)
    if wave_type == "triangle":
        return 1.0 - 4.0 * np.abs(phase - 0.5)
    if wave_type == "sine":
        return np.sin(2 * np.pi * phase)
    if wave_type == "saw":
        return 2.0 * phase - 1.0
    if wave_type == "noise":
        rng = rng or np.random.default_rng(1)
        wraps = np.concatenate([[0], np.cumsum(np.diff(phase) < 0)])
        values = rng.uniform(-1, 1, wraps[-1] + 1)
        return values[wraps]
    raise ValueError(wave_type)


def envelope(n, attack, sustain, decay, punch=0.0):
    """sfxr식 엔벨로프: attack → sustain(punch로 처음에 더 크게) → decay. 초 단위."""
    a, s, d = (max(1, int(x * SR)) for x in (attack, sustain, decay))
    env = np.concatenate([
        np.linspace(0, 1, a, endpoint=False),
        np.ones(s) * 1.0 + punch * np.linspace(1, 0, s),
        np.linspace(1, 0, d) ** 2,
    ])
    if len(env) < n:
        env = np.concatenate([env, np.zeros(n - len(env))])
    return env[:n]


def lowpass(x, cutoff):
    if cutoff is None or cutoff >= SR / 2:
        return x
    alpha = 1 - math.exp(-2 * math.pi * cutoff / SR)
    y = np.empty_like(x)
    acc = 0.0
    for i, v in enumerate(x):
        acc += alpha * (v - acc)
        y[i] = acc
    return y


def highpass(x, cutoff):
    return x - lowpass(x, cutoff)


def tone(p):
    """
    음 하나. 파라미터 (sfxr과 같은 뜻):
      wave, freq(Hz 또는 'C5'), slide(지속 동안 옥타브 변화), duty, duty_slide,
      attack/sustain/decay/punch(초), vib_depth(반음)/vib_speed(Hz),
      arp=[(시각초, 배율), ...], lowpass, highpass, volume, at(시작 시각초)
    """
    dur = p.get("attack", 0.0) + p.get("sustain", 0.05) + p.get("decay", 0.1)
    n = int(dur * SR)
    t = np.arange(n) / SR
    f0 = note(p["freq"]) if isinstance(p["freq"], str) else p["freq"]
    freq = f0 * 2 ** (p.get("slide", 0.0) * t / max(dur, 1e-6))
    if p.get("vib_depth"):
        freq = freq * 2 ** (p["vib_depth"] / 12 * np.sin(2 * np.pi * p.get("vib_speed", 6) * t))
    for at, mult in p.get("arp", []):
        freq = np.where(t >= at, freq * mult, freq)
    duty = p.get("duty", 0.5)
    if p.get("duty_slide"):
        duty = np.clip(duty + p["duty_slide"] * t / dur, 0.05, 0.95)
    x = osc(p.get("wave", "square"), freq, duty, np.random.default_rng(p.get("seed", 7)))
    x = x * envelope(n, p.get("attack", 0.0), p.get("sustain", 0.05), p.get("decay", 0.1), p.get("punch", 0.0))
    x = lowpass(x, p.get("lowpass"))
    if p.get("highpass"):
        x = highpass(x, p["highpass"])
    return x * p.get("volume", 1.0)


def mix(parts, tail=0.0):
    """parts: [(시작 초, 신호)]"""
    end = max(int(at * SR) + len(sig) for at, sig in parts) + int(tail * SR)
    out = np.zeros(end)
    for at, sig in parts:
        i = int(at * SR)
        out[i:i + len(sig)] += sig
    return out


def reverb(x, amount=0.18, room=0.045):
    """짧은 리버브 (가이드: 레트로 느낌만이라 허용). 피드백 딜레이 몇 개."""
    out = np.concatenate([x, np.zeros(int(0.4 * SR))])
    wet = np.zeros_like(out)
    for k, delay in enumerate((room, room * 1.37, room * 1.91)):
        d = int(delay * SR)
        g = 0.5 - 0.08 * k
        buf = out.copy()
        for rep in range(1, 6):
            shift = d * rep
            if shift >= len(out):
                break
            wet[shift:] += buf[:-shift] * (g ** rep)
    return out + wet * amount


def build(spec):
    """spec: {'tones': [tone 파라미터...], 'reverb': 양, 'gain': 정규화 뒤 배율}"""
    parts = [(p.get("at", 0.0), tone(p)) for p in spec["tones"]]
    x = mix(parts)
    if spec.get("reverb"):
        x = reverb(x, spec["reverb"])
    x = trim(x)
    peak = np.max(np.abs(x)) or 1.0
    return x / peak * 0.9 * spec.get("gain", 1.0)


def trim(x, threshold=1e-4):
    idx = np.where(np.abs(x) > threshold)[0]
    end = idx[-1] + 1 if len(idx) else len(x)
    x = x[:end]
    fade = min(len(x), int(0.004 * SR))
    if fade:
        x[-fade:] *= np.linspace(1, 0, fade)
    return x


def write_wav(path, x, channels=1):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    data = np.clip(x, -1, 1)
    pcm = (data * 32767).astype("<i2")
    with wave.open(path, "wb") as w:
        w.setnchannels(channels)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())


# ── 칩 효과음 (파라미터 표) ─────────────────────────────
# 머지는 C5 하나만 만들고, 게임에서 결과 단계마다 장음계로 피치를 올린다 (SoundCatalog.MergePitch).

def arp_tones(notes, step, wave="square", duty=0.25, decay=0.12, sustain=0.03, volume=1.0, start=0.0, **kw):
    return [dict(wave=wave, freq=n, duty=duty, sustain=sustain, decay=decay, at=start + i * step, volume=volume, **kw)
            for i, n in enumerate(notes)]


def bell_strike(freq, at, volume=1.0):
    """작은 놋쇠 종 한 번: 삼각파 기본음 + 종 특유의 어긋난 배음(2.76배, 5.4배)을 사인파로."""
    return [
        dict(wave="triangle", freq=freq, sustain=0.004, decay=0.32, at=at, volume=0.8 * volume),
        dict(wave="sine", freq=freq * 2.76, sustain=0.0, decay=0.16, at=at, volume=0.45 * volume),
        dict(wave="sine", freq=freq * 5.4, sustain=0.0, decay=0.06, at=at, volume=0.25 * volume),
    ]


# 가게 문 종 "딸랑딸랑" (#24): 문에 달린 작은 종 두 개가 번갈아 흔들리며 잦아든다. 영업 시작(문 엶)과 영업 종료(문 닫음)에 같이 쓴다.
SHOP_BELL = [
    part
    for at, freq, v in ((0.0, note("E6"), 1.0), (0.075, note("C#6"), 0.85), (0.15, note("E6"), 0.75),
                        (0.225, note("C#6"), 0.6), (0.31, note("E6"), 0.45), (0.41, note("C#6"), 0.3))
    for part in bell_strike(freq, at, v)
]

SFX = {
    # 조각
    "sfx_drop": dict(tones=[
        dict(wave="square", freq=210, slide=-0.9, duty=0.5, attack=0.0, sustain=0.012, decay=0.06, lowpass=1800),
        dict(wave="triangle", freq=140, slide=-0.6, sustain=0.01, decay=0.07, volume=0.8),
    ]),
    # 충돌: 짧고 둥근 "통". 게임에서 조각 크기에 따라 피치, 세기에 따라 음량을 바꾼다.
    "sfx_impact": dict(tones=[
        # 몸통: 사각파 "통" (작은 스피커에서도 들리게 중음역)
        dict(wave="square", freq=520, slide=-0.9, duty=0.5, sustain=0.01, decay=0.09, punch=0.8, lowpass=3500),
        # 무게: 삼각파 저음
        dict(wave="triangle", freq=260, slide=-0.7, sustain=0.01, decay=0.1, volume=0.8),
        # 어택: 아주 짧은 딸깍
        dict(wave="square", freq=1800, duty=0.5, sustain=0.002, decay=0.008, lowpass=6000, volume=0.6),
    ]),
    "sfx_merge": dict(reverb=0.15, tones=[
        dict(wave="square", freq="C5", duty=0.25, sustain=0.02, decay=0.28, punch=0.6, lowpass=6000),
        dict(wave="triangle", freq="C6", sustain=0.01, decay=0.22, volume=0.6),
        dict(wave="sine", freq="G6", sustain=0.0, decay=0.12, volume=0.25),
    ]),
    "sfx_wedding-fanfare": dict(reverb=0.22, tones=
        arp_tones(["C5", "E5", "G5", "C6"], 0.09, decay=0.1) + [
        dict(wave="square", freq="C6", duty=0.25, at=0.36, sustain=0.45, decay=0.5, vib_depth=0.25, vib_speed=6, volume=0.8),
        dict(wave="square", freq="E6", duty=0.125, at=0.36, sustain=0.45, decay=0.5, vib_depth=0.25, vib_speed=6, volume=0.5),
        dict(wave="triangle", freq="C4", at=0.36, sustain=0.5, decay=0.4, volume=0.8),
        dict(wave="square", freq="G6", duty=0.125, at=0.45, sustain=0.0, decay=0.08, volume=0.35),
        dict(wave="square", freq="C7", duty=0.125, at=0.55, sustain=0.0, decay=0.08, volume=0.3),
    ]),
    "sfx_deadline-warning": dict(gain=0.6, tones=[
        dict(wave="square", freq="D4", duty=0.5, sustain=0.05, decay=0.04, lowpass=2200),
    ]),

    # 오븐 굽기: 부풀기 "뿅" (쿠키 < 도넛 < 머핀 < 파이), 반죽끼리 → 파이
    "sfx_bake-puff-0": dict(gain=0.75, tones=[
        dict(wave="square", freq=380, slide=0.7, duty=0.5, sustain=0.02, decay=0.08, lowpass=4000),
    ]),
    "sfx_bake-puff-1": dict(reverb=0.1, tones=[
        dict(wave="square", freq=420, slide=1.0, duty=0.35, sustain=0.03, decay=0.1),
        dict(wave="triangle", freq="E6", at=0.1, sustain=0.0, decay=0.1, volume=0.5),
    ]),
    "sfx_bake-puff-2": dict(reverb=0.14, tones=[
        dict(wave="square", freq=440, slide=1.0, duty=0.3, sustain=0.03, decay=0.08),
    ] + arp_tones(["E6", "G6"], 0.07, start=0.09, decay=0.12, volume=0.55)),
    "sfx_bake-puff-3": dict(reverb=0.2, tones=[
        dict(wave="square", freq=460, slide=1.2, duty=0.25, sustain=0.03, decay=0.08),
    ] + arp_tones(["C6", "E6", "G6", "C7"], 0.06, start=0.09, decay=0.14, volume=0.55) + [
        dict(wave="square", freq="C7", duty=0.125, at=0.33, sustain=0.08, decay=0.25, vib_depth=0.4, vib_speed=11, volume=0.35),
    ]),
    "sfx_dough-pie": dict(reverb=0.15, tones=[
        dict(wave="triangle", freq=520, slide=-1.0, sustain=0.03, decay=0.08),
        dict(wave="square", freq=300, slide=1.4, duty=0.5, at=0.09, sustain=0.03, decay=0.08, lowpass=3500),
    ] + arp_tones(["G5", "C6", "E6"], 0.07, start=0.18, decay=0.14, volume=0.7)),

    # 손님 주문
    "sfx_new-order": dict(reverb=0.15, tones=
        arp_tones(["E6", "C6"], 0.13, duty=0.25, sustain=0.04, decay=0.2, volume=0.8)),
    # 판매 완료 (#24): 코인 먹는 "띠링". 짧은 낮은 음에서 높은 음으로 뛰어 길게 울린다.
    "sfx_coin": dict(reverb=0.12, tones=[
        dict(wave="square", freq="B5", duty=0.5, sustain=0.055, decay=0.005, lowpass=7000, volume=0.8),
        dict(wave="square", freq="E6", duty=0.5, sustain=0.08, decay=0.32, lowpass=7000, at=0.06, volume=0.8),
        dict(wave="triangle", freq="E5", sustain=0.06, decay=0.25, at=0.06, volume=0.4),
    ]),
    "sfx_order-hurry": dict(gain=0.65, tones=
        arp_tones(["A5", "A5"], 0.09, duty=0.5, sustain=0.035, decay=0.03, lowpass=5000)),
    "sfx_sell-start": dict(gain=0.55, tones=[
        dict(wave="square", freq="G5", arp=[(0.035, 4 / 3)], duty=0.25, sustain=0.05, decay=0.05),
    ]),
    "sfx_sell-cancel": dict(gain=0.55, tones=[
        dict(wave="square", freq="C6", arp=[(0.035, 3 / 4)], duty=0.25, sustain=0.05, decay=0.05),
    ]),
    "sfx_piece-select": dict(gain=0.6, tones=[
        dict(wave="square", freq="E6", duty=0.25, sustain=0.015, decay=0.04),
    ]),
    "sfx_piece-deselect": dict(tones=[
        dict(wave="triangle", freq="B5", slide=-0.3, sustain=0.015, decay=0.05),
    ]),
    "sfx_sell-ready": dict(reverb=0.1, tones=
        arp_tones(["C6", "G6"], 0.06, duty=0.25, sustain=0.03, decay=0.1)),

    # 가게 평판
    "sfx_heart-lost": dict(gain=0.8, tones=
        arp_tones(["E5", "C5"], 0.12, duty=0.5, sustain=0.06, decay=0.14, lowpass=3500)),
    "sfx_heart-gained": dict(reverb=0.1, tones=
        arp_tones(["C5", "E5"], 0.12, duty=0.5, sustain=0.06, decay=0.14, lowpass=3500)),

    # 웨딩케이크 배달: 앞발이 케이크를 탁 잡을 때 강아지 "멍멍" (#46). 짧게 솟았다 떨어지는 사각파 + 거친 떨림,
    # 목소리 질감은 낮게 깎은 노이즈. 두 번째 "멍"은 조금 낮게.
    "sfx_dog-bark": dict(reverb=0.08, tones=[
        tone_part
        for at, k in ((0.0, 1.0), (0.19, 0.88))
        for tone_part in (
            dict(wave="square", freq=300 * k, slide=0.9, duty=0.3, sustain=0.012, decay=0.018, lowpass=2200, at=at),
            dict(wave="square", freq=560 * k, slide=-1.1, duty=0.35, sustain=0.035, decay=0.09, punch=0.5,
                 vib_depth=1.2, vib_speed=32, lowpass=2600, at=at + 0.025),
            dict(wave="triangle", freq=280 * k, slide=-0.9, sustain=0.03, decay=0.08, volume=0.7, at=at + 0.025),
            dict(wave="noise", freq=1400, sustain=0.015, decay=0.06, lowpass=2000, volume=0.3, at=at + 0.02),
        )
    ]),

    # 특수 이벤트 알림 (#89): 화면 중앙 큰 글씨와 함께 나는 소리. docs/sound-style-guide.md "특수 이벤트".
    # 휘핑 소나기 시작: 밝게 올라가는 아르페지오.
    "sfx_event-whip-shower": dict(reverb=0.15, tones=
        arp_tones(["C6", "E6", "G6", "C7"], 0.06, duty=0.25, sustain=0.03, decay=0.12, volume=0.9) + [
        dict(wave="triangle", freq="C7", at=0.24, sustain=0.05, decay=0.3, volume=0.6),
    ]),
    # 오븐 고장 "펑": 낮게 떨어지는 사각파 위에 터지는 노이즈.
    "sfx_event-oven-broken": dict(reverb=0.1, tones=[
        dict(wave="square", freq=180, slide=-1.6, duty=0.5, sustain=0.05, decay=0.28, lowpass=1500, punch=0.8),
        dict(wave="noise", freq=900, sustain=0.03, decay=0.22, lowpass=1800, volume=0.9),
        dict(wave="triangle", freq=90, slide=-0.8, sustain=0.06, decay=0.3, volume=0.8),
    ]),
    # 반죽 소나기 "우르르": 낮게 굴러가는 노이즈에 떨림.
    "sfx_event-dough-shower": dict(reverb=0.1, tones=[
        dict(wave="noise", freq=500, attack=0.05, sustain=0.45, decay=0.4, lowpass=900, vib_depth=3, vib_speed=11, punch=0.3),
        dict(wave="triangle", freq=75, slide=-0.4, attack=0.05, sustain=0.4, decay=0.35, vib_depth=1.5, vib_speed=13, volume=0.8),
        dict(wave="square", freq=120, slide=-0.5, duty=0.4, at=0.15, sustain=0.15, decay=0.3, lowpass=700, volume=0.5),
    ]),
    # 생쥐 등장 "찍찍": 높고 짧은 두 번의 찍.
    "sfx_event-mouse": dict(reverb=0.05, tones=[
        dict(wave="square", freq=1500, slide=0.7, duty=0.3, sustain=0.025, decay=0.05, lowpass=4500, at=0.0),
        dict(wave="square", freq=1750, slide=0.6, duty=0.3, sustain=0.03, decay=0.07, lowpass=4500, at=0.11),
    ]),
    # 오븐 수리 완료 "띵": 작은 종 두 번 (낮은 → 높은).
    "sfx_event-oven-repaired": dict(reverb=0.15, tones=
        bell_strike(note("C6"), 0.0) + bell_strike(note("G6"), 0.12, 0.9)),

    # 게임 종료
    "sfx_game-over": dict(reverb=0.15, tones=
        arp_tones(["G4", "E4", "C4"], 0.16, duty=0.5, sustain=0.08, decay=0.08, lowpass=3000) + [
        dict(wave="square", freq="C4", at=0.48, slide=-1.0, duty=0.5, sustain=0.2, decay=0.35, vib_depth=0.3, vib_speed=7, lowpass=2500),
    ]),
    # 영업 종료: 영업 시작과 같은 문 종(SHOP_BELL) → 문 닫힘 "덜컥" 두 번 → 낮은 도 여운.
    "sfx_shop-closed": dict(reverb=0.25, tones=SHOP_BELL + [
        dict(wave="triangle", freq=150, slide=-1.1, sustain=0.02, decay=0.12, at=0.62, lowpass=900, volume=0.7),
        dict(wave="sine", freq=85, slide=-0.6, sustain=0.02, decay=0.16, at=0.62, volume=0.6),
        dict(wave="triangle", freq=120, slide=-1.0, sustain=0.02, decay=0.14, at=0.77, lowpass=800, volume=0.5),
        dict(wave="triangle", freq="C4", sustain=0.1, decay=0.6, at=0.79, volume=0.35),
    ]),
    "sfx_shop-bell": dict(reverb=0.2, tones=SHOP_BELL),
    "sfx_new-record": dict(reverb=0.2, tones=
        arp_tones(["C5", "E5", "G5", "C6", "E6"], 0.07, decay=0.12) + [
        dict(wave="square", freq="G6", duty=0.125, at=0.35, sustain=0.25, decay=0.3, vib_depth=0.5, vib_speed=12, volume=0.6),
        dict(wave="triangle", freq="C5", at=0.35, sustain=0.2, decay=0.3, volume=0.6),
    ]),

    # UI
    "sfx_button": dict(gain=0.55, tones=[
        dict(wave="square", freq=1250, duty=0.5, sustain=0.008, decay=0.018, lowpass=7000),
    ]),
    "sfx_pause-open": dict(tones=
        arp_tones(["C5", "G5"], 0.06, wave="triangle", sustain=0.03, decay=0.08)),
    "sfx_pause-close": dict(tones=
        arp_tones(["G5", "C5"], 0.06, wave="triangle", sustain=0.03, decay=0.08)),
}

# ── 임시 실제 소리 자리 (CC0로 바꿀 것) ─────────────────

TMP = {
    "tmp_drop-layer": dict(gain=0.8, tones=[
        dict(wave="sine", freq=190, slide=-1.0, sustain=0.01, decay=0.07),
        dict(wave="noise", freq=6000, sustain=0.004, decay=0.015, lowpass=3000, volume=0.4),
    ]),
    "tmp_merge-layer": dict(gain=0.8, tones=[
        dict(wave="sine", freq=700, slide=-1.4, sustain=0.01, decay=0.05),
        dict(wave="noise", freq=8000, sustain=0.003, decay=0.012, lowpass=4000, volume=0.3),
    ]),
    "tmp_whip-cream": dict(tones=[
        dict(wave="noise", freq=20000, attack=0.06, sustain=0.12, decay=0.14, lowpass=5000, highpass=900, seed=3),
        dict(wave="noise", freq=9000, slide=0.8, attack=0.02, sustain=0.08, decay=0.1, lowpass=2500, volume=0.5, seed=4),
    ]),
    "tmp_oven-ding": dict(reverb=0.2, tones=[
        dict(wave="sine", freq="E6", sustain=0.0, decay=1.1, punch=0.3),
        dict(wave="sine", freq=note("E6") * 2.76, sustain=0.0, decay=0.4, volume=0.3),
        dict(wave="sine", freq=note("E6") * 5.4, sustain=0.0, decay=0.15, volume=0.12),
    ]),
    "tmp_sold": dict(reverb=0.15, tones=[
        dict(wave="noise", freq=12000, sustain=0.01, decay=0.04, lowpass=6000, seed=5),            # 찰칵
        dict(wave="noise", freq=9000, sustain=0.01, decay=0.03, lowpass=5000, at=0.06, seed=6),
        dict(wave="sine", freq=2093, sustain=0.0, decay=0.35, at=0.1, volume=0.7),               # 칭
        dict(wave="sine", freq=2637, sustain=0.0, decay=0.35, at=0.1, volume=0.5),
        dict(wave="sine", freq=3136, sustain=0.0, decay=0.2, at=0.18, volume=0.35),
    ]),
    "tmp_delivered": dict(reverb=0.2, tones=[
        dict(wave="noise", freq=12000, sustain=0.01, decay=0.04, lowpass=6000, seed=5),
        dict(wave="sine", freq=2093, sustain=0.0, decay=0.4, at=0.08, volume=0.7),
        dict(wave="sine", freq=2637, sustain=0.0, decay=0.4, at=0.08, volume=0.5),
    ] + [dict(wave="sine", freq=f, sustain=0.0, decay=0.15, at=0.2 + 0.06 * i, volume=0.4)
         for i, f in enumerate([3136, 2794, 3520, 3136, 3951, 3520])]),
}

# ── 미리듣기 ───────────────────────────────────────────

LABELS = {
    "sfx_drop": ("조각", "드롭 (칩 + 실제 질감)"),
    "sfx_impact": ("조각", "충돌 (작은 조각 → 큰 조각, 약하게 → 세게)"),
    "sfx_merge": ("조각", "머지"),
    "sfx_wedding-fanfare": ("조각", "웨딩케이크 팡파레"),
    "sfx_deadline-warning": ("조각", "경계선 경고 (반복 예시)"),
    "tmp_whip-cream": ("휘핑크림", "휘핑크림 변신 (임시)"),
    "tmp_oven-ding": ("오븐 굽기", "굽기 완료 \"띵\" (임시)"),
    "sfx_bake-puff-0": ("오븐 굽기", "부풀기: 쿠키"),
    "sfx_bake-puff-1": ("오븐 굽기", "부풀기: 도넛"),
    "sfx_bake-puff-2": ("오븐 굽기", "부풀기: 머핀"),
    "sfx_bake-puff-3": ("오븐 굽기", "부풀기: 파이"),
    "sfx_dough-pie": ("오븐 굽기", "반죽끼리 → 파이"),
    "sfx_new-order": ("손님 주문", "새 주문 등장"),
    "sfx_coin": ("손님 주문", "판매 완료 (코인)"),
    "sfx_order-hurry": ("손님 주문", "주문 시간 임박"),
    "sfx_sell-start": ("손님 주문", "판매 시작"),
    "sfx_sell-cancel": ("손님 주문", "판매 취소"),
    "sfx_piece-select": ("손님 주문", "조각 고름"),
    "sfx_piece-deselect": ("손님 주문", "조각 해제"),
    "sfx_sell-ready": ("손님 주문", "품목 모두 고름"),
    "tmp_sold": ("손님 주문", "판매 완료 (임시)"),
    "sfx_heart-lost": ("가게 평판·배달", "하트 감소"),
    "sfx_heart-gained": ("가게 평판·배달", "하트 회복"),
    "tmp_delivered": ("가게 평판·배달", "웨딩케이크 배달 (임시)"),
    "sfx_event-whip-shower": ("특수 이벤트", "휘핑 소나기 시작"),
    "sfx_event-oven-broken": ("특수 이벤트", "오븐 고장 (펑)"),
    "sfx_event-dough-shower": ("특수 이벤트", "반죽 소나기 (우르르)"),
    "sfx_event-mouse": ("특수 이벤트", "생쥐 등장 (찍찍)"),
    "sfx_event-oven-repaired": ("특수 이벤트", "오븐 수리 완료 (띵)"),
    "sfx_game-over": ("게임 종료", "게임오버 (클래식)"),
    "sfx_shop-closed": ("게임 종료", "영업 종료 (문 종 + 문 닫힘)"),
    "sfx_shop-bell": ("게임 종료", "영업 시작 (문 종)"),
    "sfx_new-record": ("게임 종료", "신기록"),
    "sfx_button": ("UI", "버튼"),
    "sfx_pause-open": ("UI", "일시정지 열기"),
    "sfx_pause-close": ("UI", "일시정지 닫기"),
}
# BGM은 Assets/Audio/Bgm의 파일을 그대로 싣는다. rate는 게임의 AudioSource.pitch와 같다 (SoundCatalog.shopBgmPitch).
BGM_PREVIEW = [
    ("bgm_menu.ogg", "메뉴 (타이틀·모드 선택)", 1.0),
    ("bgm_play.ogg", "클래식", 1.0),
    ("bgm_play.ogg", "영업 (같은 곡을 1.15배 빠르게)", 1.15),
]
MAJOR = [0, 2, 4, 5, 7, 9, 11]


def resample(x, ratio):
    """피치 배율 ratio로 다시 샘플링 (Unity AudioSource.pitch와 같은 효과)."""
    idx = np.arange(0, len(x) - 1, ratio)
    return np.interp(idx, np.arange(len(x)), x)


def write_preview(folder, rendered):
    audio = os.path.join(folder, "audio")
    os.makedirs(audio, exist_ok=True)
    entries = []

    def put(key, x, label_group, label):
        write_wav(os.path.join(audio, key + ".wav"), x)
        entries.append(dict(file="audio/" + key + ".wav", group=label_group, label=label))

    for key, (group, label) in LABELS.items():
        x = rendered[key]
        if key == "sfx_drop":
            layer = rendered["tmp_drop-layer"]
            n = max(len(x), len(layer))
            x = np.pad(x, (0, n - len(x))) + 0.6 * np.pad(layer, (0, n - len(layer)))
            x = x / np.max(np.abs(x)) * 0.9
        if key == "sfx_impact":
            # 미리듣기: 작은 조각부터 큰 조각까지, 세기를 키우며 이어서
            hits = [(i * 0.22, resample(x, 1.3 + (0.7 - 1.3) * i / 5) * (0.45 + 0.55 * i / 5)) for i in range(6)]
            put("impact-sequence", mix(hits), group, label)
            continue
        if key == "sfx_merge":
            layer = rendered["tmp_merge-layer"]
            for tier in range(1, 8):
                chip = resample(x, 2 ** (MAJOR[tier - 1] / 12))
                n = max(len(chip), len(layer))
                y = np.pad(chip, (0, n - len(chip))) + 0.6 * np.pad(layer, (0, n - len(layer)))
                put(f"merge-tier{tier}", y / np.max(np.abs(y)) * 0.9, group, f"머지 → {tier}단계")
            seq = mix([(i * 0.32, resample(x, 2 ** (MAJOR[i] / 12))) for i in range(7)])
            put("merge-chain", seq / np.max(np.abs(seq)) * 0.9, group, "연쇄 머지 1→7 (이어 듣기)")
            continue
        if key == "sfx_deadline-warning":
            times, t = [], 0.0
            for i in range(10):
                times.append(t)
                t += 0.9 + (0.22 - 0.9) * i / 9
            x = mix([(tt, x) for tt in times])
            put("deadline-warning-sequence", x, group, label)
            continue
        put(key, x, group, label)

    import shutil
    for name, label, rate in BGM_PREVIEW:
        shutil.copyfile(os.path.join(ROOT, "Assets", "Audio", "Bgm", name), os.path.join(audio, name))
        entries.append(dict(file="audio/" + name, group="BGM", label=label, rate=rate))

    html = PREVIEW_HTML.replace("__ENTRIES__", json.dumps(entries, ensure_ascii=False))
    with open(os.path.join(folder, "index.html"), "w", encoding="utf-8") as f:
        f.write(html)


PREVIEW_HTML = """<!DOCTYPE html>
<html lang="ko"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>사운드 미리듣기</title>
<meta name="claude:search" content="베이커리 머지 드롭 퍼즐 게임의 효과음과 배경음악을 하나씩 눌러 들어 보는 미리듣기 페이지. 순간별(조각, 오븐, 손님 주문, 하트, 게임 종료, UI)로 묶인 재생 버튼 목록과 픽셀 케이크 그림이 있다. 사운드 보드, 효과음 목록.">
<link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Jua&display=swap">
<style>
:root{color-scheme:light dark;--bg:light-dark(#EDE6DA,#2A2323);--card:light-dark(#FFFFFF,#3B3030);--ink:light-dark(#3B3030,#F3EADF);
--line:light-dark(#3B3030,#B9A58C);--accent:#6E9C8F;--warn:#C8553D;--gauge:#D9A441;--band:light-dark(#E2D8C8,#332A2A)}
:root[data-theme=light]{color-scheme:light}:root[data-theme=dark]{color-scheme:dark}
*{box-sizing:border-box;min-width:0}body{margin:0;background:var(--bg);color:var(--ink);font:16px/1.55 system-ui,"Apple SD Gothic Neo","Malgun Gothic",sans-serif;overflow-x:clip}
header{background:var(--band);border-bottom:3px solid var(--line)}
.top{max-width:720px;margin:0 auto;padding:24px 16px;display:flex;gap:20px;align-items:center}
.top svg{width:120px;flex:none;image-rendering:pixelated}h1{font:400 34px/1.05 Jua,sans-serif;margin:0 0 8px}
.top p{margin:0;font-size:15px}main{max-width:720px;margin:0 auto;padding:8px 16px 48px}
h2{font:400 22px/1.2 Jua,sans-serif;margin:28px 0 10px}
.grid{display:grid;grid-template-columns:repeat(auto-fill,minmax(min(100%,300px),1fr));gap:8px}
.row{display:flex;align-items:center;gap:12px;background:var(--card);border:2px solid var(--line);border-radius:10px;padding:8px 12px;cursor:pointer;
font:inherit;color:inherit;text-align:start;width:100%}
.row:focus-visible{outline:3px solid var(--gauge);outline-offset:2px}
.dot{flex:none;width:44px;height:44px;border-radius:50%;background:var(--accent);color:#fff;display:grid;place-items:center;font-size:16px;border:2px solid var(--line)}
.row.on .dot{background:var(--warn)}.lab{flex:1}.tmp{display:inline-block;font-size:13px;color:#fff;background:var(--gauge);border-radius:6px;padding:0 6px;margin-inline-start:6px}
footer{font-size:13px;opacity:.75;margin-top:28px}
@media(max-width:480px){.top{flex-direction:column;align-items:flex-start}.top svg{width:96px}}
</style></head><body>
<header><div class="top"><svg id="cake" viewBox="0 0 16 16" aria-hidden="true"></svg>
<div><h1>사운드 미리듣기</h1><p>베이커리 머지 드롭 · 이슈 #22. 줄을 누르면 재생, 한 번 더 누르면 멈춥니다. 드롭·머지는 칩과 실제 질감을 겹친 소리이고, 머지는 게임처럼 단계마다 장음계 한 칸씩 올렸습니다.</p></div></div></header>
<main><div id="list"></div>
<footer><span class="tmp">임시</span> 표시는 나중에 CC0 실제 소리로 바꿀 자리입니다. 칩 소리는 Tools/chip-sfx/generate.py로 만들었습니다.</footer></main>
<script>
{
const entries=__ENTRIES__;
const px=["................","......4.........","......4.........",".....222........","....21112.......","...2111112......","...3333333......","..311111113.....","..355555553.....","..311111113.....",".33333333333....",".31111111113....",".35555555553....",".31111111113....",".33333333333....","................"];
const col={1:"#F1DCC8",2:"#E88F8E",3:"#B47D83",4:"#D9A441",5:"#FCC1C0"};
document.getElementById('cake').innerHTML=px.map((r,y)=>[...r].map((c,x)=>col[c]?`<rect x="${x}" y="${y}" width="1" height="1" fill="${col[c]}"/>`:'').join('')).join('');
const groups=[...new Set(entries.map(e=>e.group))];
const esc=t=>t.replace(/[&<>"']/g,c=>({"&":"&amp;","<":"&lt;",">":"&gt;",'"':"&quot;","'":"&#39;"})[c]);
document.getElementById('list').innerHTML=groups.map(g=>`<h2>${esc(g)}</h2><div class="grid">`+entries.map((e,i)=>e.group!==g?'':
`<button class="row" data-i="${i}"><span class="dot">▶</span><span class="lab">${esc(e.label.replace(' (임시)',''))}${e.label.includes('(임시)')||g.includes('임시')?'<span class="tmp">임시</span>':''}</span></button>`).join('')+'</div>').join('');
const audios=entries.map(e=>{const a=new Audio(e.file);a.preload='none';if(e.rate&&e.rate!==1){a.preservesPitch=false;a.playbackRate=e.rate;a.addEventListener('play',()=>{a.preservesPitch=false;a.playbackRate=e.rate})}return a});
let cur=-1;
const stop=i=>{if(i<0)return;audios[i].pause();audios[i].currentTime=0;const b=document.querySelector(`[data-i="${i}"]`);b.classList.remove('on');b.querySelector('.dot').textContent='▶'};
audios.forEach((a,i)=>a.onended=()=>{stop(i);if(cur===i)cur=-1});
document.getElementById('list').addEventListener('click',ev=>{const b=ev.target.closest('.row');if(!b)return;const i=+b.dataset.i;
if(cur===i){stop(i);cur=-1;return}stop(cur);cur=i;b.classList.add('on');b.querySelector('.dot').textContent='■';
audios[i].play().catch(()=>{stop(i);cur=-1})});
}
</script></body></html>
"""


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--preview", help="미리듣기 파일과 index.html을 쓸 폴더")
    parser.add_argument("--no-assets", action="store_true", help="Assets/Audio에 쓰지 않음")
    args = parser.parse_args()

    rendered = {}
    for key, spec in {**SFX, **TMP}.items():
        rendered[key] = build(spec)

    if not args.no_assets:
        for key, x in rendered.items():
            write_wav(os.path.join(SFX_DIR, key + ".wav"), x)
        print(f"{len(rendered)}개 → Assets/Audio/")
    if args.preview:
        write_preview(args.preview, rendered)
        print("미리듣기 →", args.preview)


if __name__ == "__main__":
    main()
