
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class MobileActionButton : MonoBehaviour,
    IPointerDownHandler,
    IPointerUpHandler, IDragHandler
{

    private DragonCompanion dragonCompanion;
private Text buttonLabel;
    public enum ActionType
    {
        Attack,
        Jump,
        Dodge,
        Run,
        DragonSkill, SwitchDragon
    }

    public ActionType actionType;

    public Image buttonImage;

    public Color normalColor =
        new Color(0.15f, 0.1f, 0.06f, 0.85f);

    public Color pressedColor =
        new Color(1f, 0.5f, 0.1f, 0.95f);

    private bool ownsAim;
    private float dragRadius;
    private int activePointer = int.MinValue;

    private void Start()
{
    buttonLabel = GetComponentInChildren<Text>();

    if (actionType == ActionType.DragonSkill || actionType==ActionType.SwitchDragon)
    {
        dragonCompanion =
            FindAnyObjectByType<DragonCompanion>();
    }
}

private void Update()
{
    if (actionType==ActionType.SwitchDragon && buttonLabel && dragonCompanion)
    {
        buttonLabel.fontSize=16;
        bool ready=dragonCompanion.CanCycle;
        float left=dragonCompanion.SwitchRemaining;
        buttonLabel.text=!ready ? "GANTI\nLv. 6" : left>0 ? left.ToString("F1")+"s" :
            "GANTI\n"+dragonCompanion.NextDragon.ToString().ToUpperInvariant();
        buttonLabel.color=ready ? dragonCompanion.NextTint : new Color(.84f,.77f,.63f);
        return;
    }
    if (actionType != ActionType.DragonSkill ||
        dragonCompanion == null ||
        buttonLabel == null)
        return;

    float remaining = dragonCompanion.SkillRemaining;

    buttonLabel.text = dragonCompanion.AimingSkyfall ? "LEPAS" : remaining > 0f
        ? remaining.ToString("F1") + "s"
        : dragonCompanion.dragonName.ToUpperInvariant();
    buttonLabel.color=dragonCompanion.Tint;

    if (buttonImage != null &&
        activePointer == int.MinValue)
    {
        buttonImage.color = remaining > 0f
            ? new Color(0.15f, 0.15f, 0.15f, 0.85f)
            : normalColor;
    }
}

    public void OnPointerDown(PointerEventData eventData)
    {
        if (activePointer != int.MinValue)
            return;

        activePointer = eventData.pointerId;

        if (buttonImage != null)
            buttonImage.color = pressedColor;

        switch (actionType)
        {
            case ActionType.Attack:
                MobileInput.PressAttack();
                break;

            case ActionType.Jump:
                MobileInput.PressJump();
                break;

            case ActionType.Dodge:
                MobileInput.PressDodge();
                break;

            case ActionType.Run:
                MobileInput.RunHeld = true;
                break;

            case ActionType.SwitchDragon:
                if (dragonCompanion) dragonCompanion.Cycle();
                break;
            case ActionType.DragonSkill:
                if(!dragonCompanion) dragonCompanion=FindAnyObjectByType<DragonCompanion>();
                if(dragonCompanion && dragonCompanion.Active==NdogDragon.Voltra)
                {
                    ownsAim=dragonCompanion.StartTouchAim();
                    float margin=Mathf.Min(Mathf.Min(eventData.position.x,Screen.width-eventData.position.x),
                        Mathf.Min(eventData.position.y,Screen.height-eventData.position.y));
                    dragRadius=Mathf.Max(1f,Mathf.Min(Screen.height*.13f,margin*.9f));
                }
                else MobileInput.PressSkill();
                break;
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if(!ownsAim || !dragonCompanion || activePointer!=eventData.pointerId) return;
        dragonCompanion.DragTouchAim((eventData.position-eventData.pressPosition)/dragRadius);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId != activePointer)
            return;

        if(ownsAim && dragonCompanion) dragonCompanion.FinishTouchAim(false);
        ownsAim=false;
        ResetButton();
    }

    private void ResetButton()
    {
        if(ownsAim && dragonCompanion) dragonCompanion.FinishTouchAim(true);
        ownsAim=false;
        activePointer = int.MinValue;

        if (buttonImage != null)
            buttonImage.color = normalColor;

        if (actionType == ActionType.Run)
            MobileInput.RunHeld = false;
    }

    private void OnDisable()
    {
        ResetButton();
    }

    private void OnApplicationPause(bool paused) { if(paused) ResetButton(); }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
            ResetButton();
    }
}
