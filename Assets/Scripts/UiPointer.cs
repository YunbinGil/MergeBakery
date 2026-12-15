using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 화면 위치에 클릭할 수 있는 UI(레이캐스트 대상)가 있는지. 판 클릭(드롭, 판매할 조각 고르기)이 UI 클릭과 겹치지 않게 쓴다.
/// </summary>
/// <remarks>
/// 입력 콜백 안에서도 쓸 수 있게 EventSystem.IsPointerOverGameObject 대신 지금 위치로 직접 레이캐스트한다.
/// </remarks>
public static class UiPointer
{
    private static readonly List<RaycastResult> results = new List<RaycastResult>();

    public static bool IsOverUi(Vector2 screenPosition)
    {
        var eventSystem = EventSystem.current;
        if (eventSystem == null) return false;

        var data = new PointerEventData(eventSystem) { position = screenPosition };
        results.Clear();
        eventSystem.RaycastAll(data, results);
        return results.Count > 0;
    }
}
