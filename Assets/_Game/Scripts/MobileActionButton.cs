
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class MobileActionButton : MonoBehaviour,
    IPointerDownHandler,
    IPointerUpHandler
{

    private DragonCompanion dragonCompanion;
private Text buttonLabel;
    public enum ActionType
    {
        Attack,
        Jump,
        Dodge,
        Run,
        DragonSkill
    }

    public ActionType actionType;

    public Image buttonImage;

    public Color normalColor =
        new Color(0.15f, 0.1f, 0.06f, 0.85f);

    public Color pressedColor =
        new Color(1f, 0.5f, 0.1f, 0.95f);

    private int activePointer = int.MinValue;

    private void Start()
{
    buttonLabel = GetComponentInChildren<Text>();

    if (actionType == ActionType.DragonSkill)
    {
        dragonCompanion =
            FindFirstObjectByType<DragonCompanion>();
    }
}

private void Update()
{
    if (actionType != ActionType.DragonSkill ||
        dragonCompanion == null ||
        buttonLabel == null)
        return;

    float remaining = dragonCompanion.SkillRemaining;

    buttonLabel.text = remaining > 0f
        ? remaining.ToString("F1") + "s"
        : "IGNIS";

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

            case ActionType.DragonSkill:
                MobileInput.PressSkill();
                break;
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId != activePointer)
            return;

        ResetButton();
    }

    private void ResetButton()
    {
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

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
            ResetButton();
    }
}
