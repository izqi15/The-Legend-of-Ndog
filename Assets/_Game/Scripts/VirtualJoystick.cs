
using UnityEngine;
using UnityEngine.EventSystems;

public class VirtualJoystick : MonoBehaviour,
    IPointerDownHandler,
    IDragHandler,
    IPointerUpHandler
{
    public RectTransform background;
    public RectTransform handle;

    public float deadZone = 0.1f;

    private int activePointer = int.MinValue;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (activePointer != int.MinValue)
            return;

        activePointer = eventData.pointerId;

        UpdateJoystick(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.pointerId != activePointer)
            return;

        UpdateJoystick(eventData);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId != activePointer)
            return;

        ResetJoystick();
    }

    private void UpdateJoystick(
        PointerEventData eventData)
    {
        if (background == null || handle == null)
            return;

        bool valid =
            RectTransformUtility
                .ScreenPointToLocalPointInRectangle(
                    background,
                    eventData.position,
                    eventData.pressEventCamera,
                    out Vector2 localPoint
                );

        if (!valid)
            return;

        float radius = Mathf.Max(
            1f,
            background.rect.width * 0.5f
        );

        Vector2 input = Vector2.ClampMagnitude(
            localPoint / radius,
            1f
        );

        handle.anchoredPosition =
            input * radius * 0.65f;

        MobileInput.Move =
            input.magnitude < deadZone
                ? Vector2.zero
                : input;
    }

    public void ResetJoystick()
    {
        activePointer = int.MinValue;

        MobileInput.Move = Vector2.zero;

        if (handle != null)
            handle.anchoredPosition = Vector2.zero;
    }

    private void OnDisable()
    {
        ResetJoystick();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
            ResetJoystick();
    }
}
