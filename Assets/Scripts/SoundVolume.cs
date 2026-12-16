using System;
using UnityEngine;

/// <summary>
/// 효과음·BGM 음량(0~1). 기기에 저장해서 게임을 다시 켜도 유지한다 (PlayerPrefs).
/// </summary>
/// <remarks>
/// 값만 들고 있다. 소리를 내는 쪽(#22)이 <see cref="Sfx"/>·<see cref="Bgm"/>을 읽고 <see cref="Changed"/>를 구독해 적용한다.
/// </remarks>
public static class SoundVolume
{
    public enum Channel { Sfx, Bgm }

    private const string SfxKey = "volume.sfx";
    private const string BgmKey = "volume.bgm";
    private const float DefaultVolume = 1f;

    /// <summary>효과음 음량 (0~1).</summary>
    public static float Sfx => Get(Channel.Sfx);
    /// <summary>BGM 음량 (0~1).</summary>
    public static float Bgm => Get(Channel.Bgm);

    /// <summary>음량이 바뀌었을 때 (채널, 새 값).</summary>
    public static event Action<Channel, float> Changed;

    public static float Get(Channel channel) => Mathf.Clamp01(PlayerPrefs.GetFloat(KeyOf(channel), DefaultVolume));

    /// <summary>음량을 바꾸고 저장한다. 0~1로 자른다. 같은 값이면 아무것도 하지 않는다.</summary>
    public static void Set(Channel channel, float volume)
    {
        volume = Mathf.Clamp01(volume);
        if (Mathf.Approximately(Get(channel), volume)) return;
        PlayerPrefs.SetFloat(KeyOf(channel), volume);
        PlayerPrefs.Save();
        Changed?.Invoke(channel, volume);
    }

    private static string KeyOf(Channel channel) => channel == Channel.Sfx ? SfxKey : BgmKey;
}
