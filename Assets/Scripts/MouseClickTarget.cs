using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 생쥐 그림(HUD 이미지)을 누르면 <see cref="MouseRaid.Scare"/>를 부른다 (#91). 생쥐가 클릭할 수 있을 때만 이미지의 raycastTarget이 켜져,
/// 생쥐 아래의 주문 카드 같은 UI가 이 클릭을 가로채지 못하고 반대로 그 클릭이 아래 UI로 새지도 않는다.
/// </summary>
public class MouseClickTarget : MonoBehaviour, IPointerDownHandler
{
    [SerializeField] private MouseRaid raid;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (raid != null) raid.Scare();
    }
}
