using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 화면 모드(전체화면·창모드)와 창모드 해상도. 기기에 저장해서 게임을 다시 켜도 유지한다
/// (PlayerPrefs, 키 <c>display.fullscreen</c>, <c>display.resolution</c>).
/// </summary>
/// <remarks>
/// 전체화면은 테두리 없는 전체화면 창(<see cref="FullScreenMode.FullScreenWindow"/>)에 항상 1920×1080이다 (모니터 해상도를 따르지 않음).
/// 창모드 크기는 <see cref="Resolutions"/> 중에서 고르고, 모니터보다 큰 것은 목록(<see cref="AvailableResolutions"/>)에서 뺀다.
/// 고르지 않았거나 저장된 값을 모니터에서 쓸 수 없으면 모니터의 85% 안에 들어가는 가장 큰 16:9 창을 쓴다.
/// 세로 해상도(1080×1920)는 넣지 않는다. 에디터의 Game 뷰는 화면 모드를 따르지 않으므로 값만 저장한다.
/// </remarks>
public static class DisplayMode
{
    private const string FullScreenKey = "display.fullscreen";
    private const string ResolutionKey = "display.resolution";
    private const float DefaultWindowFraction = 0.85f;

    /// <summary>전체화면 해상도 (고정).</summary>
    public static readonly Vector2Int FullScreenSize = new Vector2Int(1920, 1080);

    /// <summary>고를 수 있는 창모드 해상도 전부 (가로 화면만). 저장값은 이 배열의 인덱스다. 순서를 바꾸지 말고 뒤에 추가한다.</summary>
    public static readonly Vector2Int[] Resolutions =
    {
        new Vector2Int(1920, 1080), new Vector2Int(1600, 900), new Vector2Int(1280, 720), // 16:9
        new Vector2Int(1920, 1200), new Vector2Int(1680, 1050), new Vector2Int(1440, 900), // 16:10
        new Vector2Int(2560, 1080), // 21:9
        new Vector2Int(1024, 768), // 4:3
        new Vector2Int(960, 540), // 16:9 (작은 모니터의 기본값)
    };

    // 기본값 후보: 모니터의 85% 안에 들어가는 가장 큰 16:9 (모두 Resolutions에 있다)
    private static readonly Vector2Int[] DefaultSizes =
    {
        new Vector2Int(1920, 1080), new Vector2Int(1600, 900), new Vector2Int(1280, 720), new Vector2Int(960, 540),
    };

    /// <summary>전체화면인지 (저장된 값, 기본 전체화면).</summary>
    public static bool IsFullScreen => PlayerPrefs.GetInt(FullScreenKey, 1) != 0;

    /// <summary>창모드 해상도 (저장된 값. 없거나 이 모니터에서 쓸 수 없으면 기본 창 크기).</summary>
    public static Vector2Int WindowSize
    {
        get
        {
            int index = PlayerPrefs.GetInt(ResolutionKey, -1);
            if (index >= 0 && index < Resolutions.Length && Fits(Resolutions[index], MonitorSize(), 1f)) return Resolutions[index];
            return DefaultWindowSize(MonitorSize());
        }
    }

    /// <summary>화면 모드가 바뀌었을 때 (전체화면인지).</summary>
    public static event Action<bool> Changed;

    /// <summary>창모드 해상도가 바뀌었을 때 (새 크기).</summary>
    public static event Action<Vector2Int> ResolutionChanged;

    /// <summary>이 모니터에 들어가는 창모드 해상도 목록 (<see cref="Resolutions"/> 순서).</summary>
    public static List<Vector2Int> AvailableResolutions()
    {
        var monitor = MonitorSize();
        var list = new List<Vector2Int>();
        foreach (var r in Resolutions)
        {
            if (Fits(r, monitor, 1f)) list.Add(r);
        }
        if (list.Count == 0) list.Add(DefaultWindowSize(monitor));
        return list;
    }

    /// <summary>화면 모드를 바꾸고 저장한다. 같은 값이면 아무것도 하지 않는다.</summary>
    public static void SetFullScreen(bool fullScreen)
    {
        if (IsFullScreen == fullScreen) return;
        PlayerPrefs.SetInt(FullScreenKey, fullScreen ? 1 : 0);
        PlayerPrefs.Save();
        Apply();
        Changed?.Invoke(fullScreen);
    }

    /// <summary>창모드 해상도를 바꾸고 저장한다. 목록에 없는 값이거나 같은 값이면 아무것도 하지 않는다. 창모드일 때만 바로 적용한다.</summary>
    public static void SetWindowSize(Vector2Int size)
    {
        int index = Array.IndexOf(Resolutions, size);
        if (index < 0 || PlayerPrefs.GetInt(ResolutionKey, -1) == index) return;
        PlayerPrefs.SetInt(ResolutionKey, index);
        PlayerPrefs.Save();
        if (!IsFullScreen) Apply();
        ResolutionChanged?.Invoke(size);
    }

    // 플레이어를 켤 때 저장된 값을 적용한다. Unity도 마지막 창 상태를 기억하지만, 이 값을 기준으로 맞춘다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplySaved()
    {
        if (Application.isEditor) return;
        if (!PlayerPrefs.HasKey(FullScreenKey) && !PlayerPrefs.HasKey(ResolutionKey)) return;
        Apply();
    }

    private static void Apply()
    {
        if (Application.isEditor) return;
        if (IsFullScreen)
        {
            Screen.SetResolution(FullScreenSize.x, FullScreenSize.y, FullScreenMode.FullScreenWindow);
            return;
        }
        var size = WindowSize;
        Screen.SetResolution(size.x, size.y, FullScreenMode.Windowed);
    }

    private static Vector2Int MonitorSize()
    {
        int w = Display.main.systemWidth, h = Display.main.systemHeight;
        return w > 0 && h > 0 ? new Vector2Int(w, h) : FullScreenSize;
    }

    private static bool Fits(Vector2Int size, Vector2Int monitor, float fraction) =>
        size.x <= monitor.x * fraction && size.y <= monitor.y * fraction;

    private static Vector2Int DefaultWindowSize(Vector2Int monitor)
    {
        foreach (var s in DefaultSizes)
        {
            if (Fits(s, monitor, DefaultWindowFraction)) return s;
        }
        return DefaultSizes[DefaultSizes.Length - 1];
    }
}
