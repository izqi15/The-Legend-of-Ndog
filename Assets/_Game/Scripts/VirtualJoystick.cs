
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

        float radius=Mathf.Max(1f, Mathf.Min(background.rect.width,background.rect.height)*.5f);
        Vector2 raw=Vector2.ClampMagnitude((localPoint-background.rect.center)/radius,1f);
        float travel=Mathf.Max(0,radius-Mathf.Max(handle.rect.width,handle.rect.height)*.5f);
        handle.anchoredPosition=raw*travel;
        MobileInput.Move=Filter(raw,deadZone);
        Tint(raw.magnitude>RunAt);
    }

    public const float RunAt=.65f;
    public static Vector2 Filter(Vector2 raw,float dead)
    {
        dead=Mathf.Clamp(dead,0,.55f);
        float r=Mathf.Min(raw.magnitude,1f);
        if(r<=dead) return Vector2.zero;
        // Preserve the physical walk/run breakpoint when adjusting the dead zone.
        float value=r<RunAt ? RunAt*Mathf.InverseLerp(dead,RunAt,r) : r;
        return raw.normalized*value;
    }

    public static float Speed(float amount,float response,float walk,float run)
    {
        amount=Mathf.Clamp01(amount);
        float power=1f/Mathf.Clamp(response,.1f,5f);
        if(amount<=RunAt) return walk*Mathf.Pow(amount/RunAt,power);
        return Mathf.Lerp(walk,run,Mathf.Pow(Mathf.InverseLerp(RunAt,1,amount),power));
    }

    private UnityEngine.UI.Image thumb;
    private Color idle;
    private void Tint(bool running)
    {
        if(!handle) return;
        if(!thumb)
        {
            thumb=handle.GetComponent<UnityEngine.UI.Image>();
            if(!thumb) return;
            idle=thumb.color;
        }
        thumb.color=running ? new Color(1f,.69f,.21f,1f) : idle;
    }

    private void OnApplicationPause(bool paused)
    {
        if(paused) ResetJoystick();
    }

    public void ResetJoystick()
    {
        activePointer = int.MinValue;

        MobileInput.Move = Vector2.zero;
        Tint(false);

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