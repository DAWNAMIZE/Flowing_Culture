using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Touch joystick built from UI images. Drag anywhere on the joystick pad.
/// </summary>
public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [SerializeField] private RectTransform background;
    [SerializeField] private RectTransform knob;
    [SerializeField] private float radius = 112f;

    private Vector2 value;
    private int pointerId = int.MinValue;

    public Vector2 Value { get { return value; } }

    public void Initialize(RectTransform backgroundRect, RectTransform knobRect, float stickRadius)
    {
        background = backgroundRect;
        knob = knobRect;
        radius = stickRadius;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        pointerId = eventData.pointerId;
        OnDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.pointerId != pointerId) return;
        if (background == null) background = transform as RectTransform;

        Vector2 local;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(background, eventData.position, eventData.pressEventCamera, out local))
        {
            value = Vector2.ClampMagnitude(local / Mathf.Max(1f, radius), 1f);
        }

        if (knob != null) knob.anchoredPosition = value * radius;
        MobileInput.Move = value;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId != pointerId) return;
        ResetJoystick();
    }

    public void ResetJoystick()
    {
        pointerId = int.MinValue;
        value = Vector2.zero;
        if (knob != null) knob.anchoredPosition = Vector2.zero;
        MobileInput.Move = Vector2.zero;
    }

    private void OnDisable()
    {
        ResetJoystick();
    }
}
