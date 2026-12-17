using System;
using UnityEngine;

/// <summary>
/// 플레이 화면 디저트 단계 사다리를 보일지. 기기에 저장해서 다음 판·다음 실행에도 유지한다 (PlayerPrefs, 키 <c>ui.dessertLadder</c>, 기본 보임).
/// </summary>
public static class LadderVisibility
{
    private const string ShownKey = "ui.dessertLadder";

    /// <summary>사다리를 보이는지 (저장된 값, 기본 보임).</summary>
    public static bool IsShown => PlayerPrefs.GetInt(ShownKey, 1) != 0;

    /// <summary>보임 여부가 바뀌었을 때 (보이는지).</summary>
    public static event Action<bool> Changed;

    /// <summary>보임 여부를 바꾸고 저장한다. 같은 값이면 아무것도 하지 않는다.</summary>
    public static void SetShown(bool shown)
    {
        if (IsShown == shown) return;
        PlayerPrefs.SetInt(ShownKey, shown ? 1 : 0);
        PlayerPrefs.Save();
        Changed?.Invoke(shown);
    }

    /// <summary>보임·숨김을 뒤집는다.</summary>
    public static void Toggle() => SetShown(!IsShown);
}
