using System;
using UnityEngine;
using UnityEngine.EventSystems;

// Tells when the pointer comes and goes.
public class HoverSpot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler {
    public event Action Entered, Left;
    public void OnPointerEnter(PointerEventData e) => Entered?.Invoke();
    public void OnPointerExit(PointerEventData e) => Left?.Invoke();
}
