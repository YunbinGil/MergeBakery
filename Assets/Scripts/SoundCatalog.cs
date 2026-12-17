using System;
using UnityEngine;

/// <summary>
/// 순간별 효과음·BGM 클립과 믹스 값. 규칙은 docs/sound-style-guide.md.
/// </summary>
/// <remarks>
/// 효과음 하나는 칩 클립(<see cref="Sfx.clip"/>)과, 칩 위에 겹치는 실제 소리 클립(<see cref="Sfx.layer"/>, 드롭·머지만)으로 된다.
/// 실제 소리만 쓰는 순간(휘핑크림, 오븐 완료, 판매, 배달)은 <see cref="Sfx.clip"/>에 실제 소리를 넣는다.
/// 재생은 <see cref="SoundPlayer"/>가 한다.
/// </remarks>
[CreateAssetMenu(fileName = "SoundCatalog", menuName = "DropMerge/Sound Catalog")]
public class SoundCatalog : ScriptableObject
{
    /// <summary>음량 순서 (큰 것부터). 가이드의 믹스 규칙.</summary>
    public enum Priority { Reward, Warning, Merge, DropUi }

    [Serializable]
    public class Sfx
    {
        public AudioClip clip;
        [Tooltip("칩 위에 겹치는 실제 소리 (드롭·머지). 피치를 바꾸지 않는다.")]
        public AudioClip layer;
        [Range(0f, 1f)] public float layerVolume = 0.6f;
        public Priority priority = Priority.DropUi;
        [Range(0f, 2f)] public float volume = 1f;

        public bool IsEmpty => clip == null && layer == null;
    }

    [Header("조각")]
    public Sfx drop = new Sfx { priority = Priority.DropUi };
    [Tooltip("머지 칩 클립은 결과 단계마다 장음계 한 칸씩 피치를 올려 쓴다 (단계 1 = 원래 음높이).")]
    public Sfx merge = new Sfx { priority = Priority.Merge };
    [Tooltip("웨딩케이크 머지: 일반 머지음 대신 나는 팡파레")]
    public Sfx weddingFanfare = new Sfx { priority = Priority.Reward };
    public Sfx deadLineWarning = new Sfx { priority = Priority.Warning };
    [Tooltip("조각이 다른 조각·벽·바닥에 부딪힐 때. 세기에 따라 크기, 조각 크기에 따라 음높이가 바뀐다.")]
    public Sfx impact = new Sfx { priority = Priority.DropUi, volume = 1.5f };

    [Header("휘핑크림")]
    public Sfx whipCream = new Sfx { priority = Priority.Merge };

    [Header("오븐 굽기")]
    public Sfx ovenDing = new Sfx { priority = Priority.Merge };
    [Tooltip("발현 단계별 부풀기. 0 = 쿠키, 1 = 도넛, 2 = 머핀, 3 = 파이 (첫 번째 발현 단계부터)")]
    public Sfx[] bakePuff = new Sfx[0];
    [Tooltip("bakePuff[0]에 해당하는 단계 (쿠키)")]
    public int bakePuffFirstTier = 3;
    public Sfx doughPie = new Sfx { priority = Priority.Merge };

    [Header("손님 주문")]
    public Sfx newOrder = new Sfx { priority = Priority.DropUi };
    public Sfx orderHurry = new Sfx { priority = Priority.Warning };
    public Sfx sellStart = new Sfx { priority = Priority.DropUi };
    public Sfx sellCancel = new Sfx { priority = Priority.DropUi };
    public Sfx pieceSelect = new Sfx { priority = Priority.DropUi };
    public Sfx pieceDeselect = new Sfx { priority = Priority.DropUi };
    public Sfx sellReady = new Sfx { priority = Priority.DropUi };
    public Sfx sold = new Sfx { priority = Priority.Reward };

    [Header("가게 평판·배달")]
    public Sfx heartLost = new Sfx { priority = Priority.Warning };
    public Sfx heartGained = new Sfx { priority = Priority.Reward };
    public Sfx delivered = new Sfx { priority = Priority.Reward };
    [Tooltip("배달 연출에서 앞발이 케이크를 탁 잡을 때 강아지 \"멍멍\" (#46)")]
    public Sfx dogBark = new Sfx { priority = Priority.Merge };

    [Header("특수 이벤트 알림 (#89)")]
    [Tooltip("휘핑 소나기 시작: 밝은 효과음")]
    public Sfx alertWhipShower = new Sfx { priority = Priority.Reward };
    [Tooltip("오븐 고장: 펑")]
    public Sfx alertOvenBroken = new Sfx { priority = Priority.Warning };
    [Tooltip("반죽 소나기: 우르르")]
    public Sfx alertDoughShower = new Sfx { priority = Priority.Warning };
    [Tooltip("생쥐 등장: 찍찍")]
    public Sfx alertMouse = new Sfx { priority = Priority.Warning };
    [Tooltip("오븐 수리 완료: 띵")]
    public Sfx alertOvenRepaired = new Sfx { priority = Priority.Reward };

    [Header("게임 종료")]
    public Sfx gameOver = new Sfx { priority = Priority.Warning };
    [Tooltip("영업 종료: 영업 시작과 같은 문 종 + 문 닫힘 (#24)")]
    public Sfx shopClosed = new Sfx { priority = Priority.Warning };
    [Tooltip("영업 시작(다시 시작 포함): 가게 문을 열면 울리는 문 종 \"딸랑딸랑\" (#24)")]
    public Sfx shopBell = new Sfx { priority = Priority.Warning };
    public Sfx newRecord = new Sfx { priority = Priority.Reward };

    [Header("UI")]
    public Sfx button = new Sfx { priority = Priority.DropUi };
    public Sfx pauseOpen = new Sfx { priority = Priority.DropUi };
    public Sfx pauseClose = new Sfx { priority = Priority.DropUi };

    [Header("BGM")]
    public AudioClip menuBgm;
    public AudioClip classicBgm;
    [Tooltip("비워 두면 클래식 곡을 쓴다")]
    public AudioClip shopBgm;
    [Tooltip("영업 BGM 재생 속도 배율. 1보다 크면 빨라지고 음도 함께 올라간다 (2 = 한 옥타브 위, 두 배 빠르기).")]
    [Range(0.5f, 2f)] public float shopBgmPitch = 1.15f;

    [Header("음량 순서 (효과음 음량 설정에 곱한다)")]
    [Range(0f, 1f)] public float rewardVolume = 1f;
    [Range(0f, 1f)] public float warningVolume = 0.8f;
    [Range(0f, 1f)] public float mergeVolume = 0.7f;
    [Range(0f, 1f)] public float dropUiVolume = 0.5f;
    [Tooltip("BGM 음량 설정에 곱한다. 효과음을 가리지 않게 작게.")]
    [Range(0f, 1f)] public float bgmVolume = 0.35f;

    [Header("드롭 반복감")]
    [Range(0f, 0.3f)] public float dropPitchJitter = 0.06f;
    [Range(0f, 0.5f)] public float dropVolumeJitter = 0.15f;

    [Header("충돌")]
    [Tooltip("이 상대 속도보다 약한 충돌은 소리를 내지 않는다 (굴러가며 스치는 접촉)")]
    public float impactMinSpeed = 1.5f;
    [Tooltip("이 상대 속도 이상이면 최대 음량")]
    public float impactMaxSpeed = 8f;
    [Tooltip("가장 약한 충돌의 음량 배율")]
    [Range(0f, 1f)] public float impactMinVolume = 0.45f;
    [Tooltip("가장 작은 조각(스프링클)의 피치. 큰 조각으로 갈수록 impactPitchLarge까지 낮아진다.")]
    public float impactPitchSmall = 1.3f;
    [Tooltip("가장 큰 조각(웨딩케이크)의 피치")]
    public float impactPitchLarge = 0.7f;

    [Header("동시 재생")]
    [Tooltip("같은 클립을 이 시간(초) 안에 maxSameClip개까지만 낸다. 넘치면 생략.")]
    public float sameClipWindow = 0.1f;
    public int maxSameClip = 2;

    [Header("경계선 경고")]
    [Tooltip("판정 게이지가 막 차기 시작할 때의 반복 간격(초)")]
    public float warningIntervalMax = 0.9f;
    [Tooltip("판정 게이지가 거의 찼을 때의 반복 간격(초)")]
    public float warningIntervalMin = 0.22f;

    [Header("주문 시간 임박")]
    [Tooltip("남은 시간이 이 초 이하로 떨어질 때 한 번 재촉음")]
    public float orderHurrySeconds = 10f;

    [Header("타이밍")]
    [Tooltip("웨딩케이크 팡파레 동안 BGM에 곱하는 값")]
    [Range(0f, 1f)] public float fanfareDuck = 0.25f;
    [Tooltip("게임 종료음 뒤 신기록 징글까지 (초)")]
    public float newRecordDelay = 1.2f;
    [Tooltip("배달음 뒤 하트 회복음까지 (초)")]
    public float heartAfterDeliveryDelay = 0.35f;
    [Tooltip("판매·주문 실패 뒤 새 주문 딩동까지 (초)")]
    public float newOrderDelay = 0.5f;

    // 장음계 한 칸씩: 도 레 미 파 솔 라 시 (반음 수).
    private static readonly int[] MajorScale = { 0, 2, 4, 5, 7, 9, 11 };

    /// <summary>머지 결과 단계의 피치 배율. 단계 1 = 1, 그 위로 장음계 한 칸씩 (옥타브를 넘으면 다음 옥타브).</summary>
    public static float MergePitch(int resultTier)
    {
        int step = Mathf.Max(0, resultTier - 1);
        int semitones = MajorScale[step % MajorScale.Length] + 12 * (step / MajorScale.Length);
        return Mathf.Pow(2f, semitones / 12f);
    }

    /// <summary>이벤트 알림의 효과음. 없으면 null.</summary>
    public Sfx AlertOf(EventAlert alert) => alert switch
    {
        EventAlert.WhipShower => alertWhipShower,
        EventAlert.OvenBroken => alertOvenBroken,
        EventAlert.DoughShower => alertDoughShower,
        EventAlert.MouseAppears => alertMouse,
        EventAlert.OvenRepaired => alertOvenRepaired,
        _ => null,
    };

    public float VolumeOf(Priority priority) => priority switch
    {
        Priority.Reward => rewardVolume,
        Priority.Warning => warningVolume,
        Priority.Merge => mergeVolume,
        _ => dropUiVolume,
    };

    /// <summary>발현 단계의 부풀기 소리. 없으면 null.</summary>
    public Sfx BakePuffOf(int tier)
    {
        if (bakePuff == null || bakePuff.Length == 0) return null;
        return bakePuff[Mathf.Clamp(tier - bakePuffFirstTier, 0, bakePuff.Length - 1)];
    }
}
