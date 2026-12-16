using UnityEngine;

/// <summary>
/// 모드별 최고 점수를 기기(PlayerPrefs)에 저장하고 읽는다. 키는 "BestScore." + RuleSet.BestScoreKey.
/// 규칙 세트가 없으면(기본 규칙) "BestScore.default".
/// </summary>
/// <remarks>
/// 판이 끝날 때(게임오버·폐점) GameManager가 Submit으로 한 번 제출한다. 플레이 중 BEST 표시는 저장 없이 화면에서만 올라간다.
/// </remarks>
public static class BestScores
{
    private const string KeyPrefix = "BestScore.";

    public static string KeyOf(RuleSet rules) => KeyPrefix + (rules != null ? rules.BestScoreKey : "default");

    /// <summary>그 모드의 최고 점수. 기록이 없으면 0.</summary>
    public static int Get(RuleSet rules) => PlayerPrefs.GetInt(KeyOf(rules), 0);

    /// <summary>점수가 그 모드의 최고 점수보다 높으면 저장하고 true (신기록). 같거나 낮으면 false.</summary>
    public static bool Submit(RuleSet rules, int score)
    {
        if (score <= Get(rules)) return false;
        PlayerPrefs.SetInt(KeyOf(rules), score);
        PlayerPrefs.Save();
        return true;
    }
}
