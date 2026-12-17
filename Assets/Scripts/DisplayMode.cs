using System;
using UnityEngine;

/// <summary>
/// 화면 모드(전체화면·창모드). 기기에 저장해서 게임을 다시 켜도 유지한다 (PlayerPrefs, 키 <c>display.fullscreen</c>).
/// </summary>
/// <remarks>
/// 전체화면은 테두리 없는 전체화면 창(<see cref="FullScreenMode.FullScreenWindow"/>)에 모니터 해상도, 창모드는 모니터에 들어가는
/// 가장 큰 16:9 창(1920×1080 → 1600×900 → 1280×720 → 960×540, 모니터의 85% 안)이다.
/// 에디터의 Game 뷰는 화면 모드를 따르지 않으므로 값만 저장한다.
/// </remarks>
public static class DisplayMode
{
    private const string FullScreenKey = "display.fullscreen";
    private const float MaxWindowFraction = 0.85f;
    private static readonly Vector2Int[] WindowSizes =
    {
        new Vector2Int(1920, 1080), new Vector2Int(1600, 900), new Vector2Int(1280, 720), new Vector2Int(960, 540),
    };

    /// <summary>전체화면인지 (저장된 값, 기본 전체화면).</summary>
    public static bool IsFullScreen => PlayerPrefs.GetInt(FullScreenKey, 1) != 0;

    /// <summary>화면 모드가 바뀌었을 때 (전체화면인지).</summary>
    public static event Action<bool> Changed;

    /// <summary>화면 모드를 바꾸고 저장한다. 같은 값이면 아무것도 하지 않는다.</summary>
    public static void SetFullScreen(bool fullScreen)
    {
        if (IsFullScreen == fullScreen) return;
        PlayerPrefs.SetInt(FullScreenKey, fullScreen ? 1 : 0);
        PlayerPrefs.Save();
        Apply(fullScreen);
        Changed?.Invoke(fullScreen);
    }

    // 플레이어를 켤 때 저장된 모드를 적용한다. Unity도 마지막 창 상태를 기억하지만, 이 값을 기준으로 맞춘다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplySaved()
    {
        if (Application.isEditor || !PlayerPrefs.HasKey(FullScreenKey)) return;
        bool fullScreen = IsFullScreen;
        if (fullScreen == (Screen.fullScreenMode != FullScreenMode.Windowed)) return;
        Apply(fullScreen);
    }

    private static void Apply(bool fullScreen)
    {
        if (Application.isEditor) return;
        int displayW = Display.main.systemWidth, displayH = Display.main.systemHeight;
        if (fullScreen)
        {
            Screen.SetResolution(displayW, displayH, FullScreenMode.FullScreenWindow);
            return;
        }
        Vector2Int size = WindowSizes[WindowSizes.Length - 1];
        foreach (var s in WindowSizes)
        {
            if (s.x <= displayW * MaxWindowFraction && s.y <= displayH * MaxWindowFraction)
            {
                size = s;
                break;
            }
        }
        Screen.SetResolution(size.x, size.y, FullScreenMode.Windowed);
    }
}
