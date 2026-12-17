using System;
using UnityEngine;

/// <summary>
/// 룰지(설명서)에 들어갈 장과 항목. 모드 선택 화면의 RulebookView가 보여 준다.
/// </summary>
/// <remarks>
/// 문구는 docs/game-design.md·game-rules.md의 규칙과 맞춘다. 수치보다 규칙 위주로 쓴다.
/// 본문에서 &lt;link&gt;...&lt;/link&gt;로 감싼 말에는 빨간 동그라미가 쳐진다 (한 줄 안에 들어가는 짧은 말).
/// </remarks>
[CreateAssetMenu(menuName = "MergeDrop/Rulebook Content", fileName = "Rulebook")]
public class RulebookContent : ScriptableObject
{
    [Serializable]
    public class Item
    {
        [Tooltip("번호 뒤의 한 줄 요약. 번호(1. 2. ...)는 자동으로 붙는다")]
        public string headline;
        [Tooltip("요약 아래 들여 쓴 설명. <link>말</link>로 감싼 말에 동그라미")]
        [TextArea(2, 4)] public string body;
        [Tooltip("항목 옆 그림 (실제 게임 화면에서 잘라 낸 캡처). 없으면 글만")]
        public Sprite picture;
        [Tooltip("그림 크기 배율. 1080p 캡처는 도트 하나가 4px이라 0.5면 도트 하나 = 2단위, 1이면 UI 도트와 같은 4단위. 0이면 창의 기본값")]
        public float pictureScale;
        [Tooltip("그림을 왼쪽에 둔다 (기본은 오른쪽)")]
        public bool pictureLeft;
        [Tooltip("그림 위 동그라미 자리. 그림 크기에 대한 비율 (0~1, 왼쪽 아래가 0)")]
        public Rect[] pictureMarks = new Rect[0];
        [Tooltip("본문의 마지막 동그라미에서 그림의 첫 동그라미(없으면 그림)로 화살표")]
        public bool arrow;
    }

    [Serializable]
    public class Page
    {
        [Tooltip("리본 배너의 제목")]
        public string title;
        public Item[] items = new Item[0];
    }

    [Serializable]
    public class Tab
    {
        [Tooltip("오른쪽 인덱스 탭에 쓰는 이름")]
        public string label;
        [Tooltip("탭을 누르면 가는 장 (0부터). 다음 탭의 첫 장 전까지가 이 탭의 장들이다")]
        public int firstPage;
    }

    [SerializeField] private Page[] pages = new Page[0];
    [Tooltip("오른쪽 인덱스 탭 (#94). firstPage가 작은 순서로 둔다")]
    [SerializeField] private Tab[] tabs = new Tab[0];

    public int PageCount => pages.Length;

    public Page GetPage(int index) => pages[index];

    public int TabCount => tabs.Length;

    public Tab GetTab(int index) => tabs[index];

    /// <summary>이 장이 속한 탭 번호: firstPage가 이 장 이하인 마지막 탭. 탭이 없으면 -1.</summary>
    public int TabOfPage(int page)
    {
        int found = -1;
        for (int i = 0; i < tabs.Length; i++)
            if (tabs[i].firstPage <= page) found = i;
        return found;
    }
}
