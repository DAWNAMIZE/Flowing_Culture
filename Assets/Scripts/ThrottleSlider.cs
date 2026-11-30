using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Vertical boat throttle. Drag up for forward, down for reverse.
/// The value stays where it was released (like a real throttle lever).
/// </summary>
public class ThrottleSlider : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [SerializeField] private RectTransform track;
    [SerializeField] private RectTransform knob;
    [SerializeField] private float knobSize = 78f;
    [SerializeField] private float deadZone = 0.1f;

    private int pointerId = int.MinValue;

    public float Value { get; private set; }

    public bool IsDragging { get { return pointerId != int.MinValue; } }

    public void Initialize(RectTransform trackRect, RectTransform knobRect)
    {
        track = trackRect;
        knob = knobRect;
        ResetThrottle();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        pointerId = eventData.pointerId;
        ApplyPointer(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.pointerId != pointerId) return;
        ApplyPointer(eventData);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId != pointerId) return;
        pointerId = int.MinValue;
    }

    private void ApplyPointer(PointerEventData eventData)
    {
        if (track == null) return;

        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(track, eventData.position, eventData.pressEventCamera, out local))
            return;

        float half = track.rect.height * 0.5f;
        float t = Mathf.InverseLerp(-half, half, local.y);
        float v = Mathf.Lerp(-1f, 1f, t);
        if (Mathf.Abs(v) < deadZone) v = 0f;

        SetValue(v);
    }

    public void SetValue(float v)
    {
        Value = Mathf.Clamp(v, -1f, 1f);
        MobileInput.Throttle = Value;
        UpdateKnob();
    }

    /// <summary>Moves the lever to show an externally supplied throttle (for example keyboard input).</summary>
    public void SetDisplay(float v)
    {
        if (knob == null || track == null) return;

        float half = track.rect.height * 0.5f;
        float travel = Mathf.Max(0f, half - knobSize * 0.5f);
        knob.anchoredPosition = new Vector2(0f, Mathf.Clamp(v, -1f, 1f) * travel);
    }

    private void UpdateKnob()
    {
        SetDisplay(Value);
    }

    public void ResetThrottle()
    {
        pointerId = int.MinValue;
        SetValue(0f);
    }

    private void OnDisable()
    {
        ResetThrottle();
    }
}
