
using UnityEngine;

// Reset explicitly at SubsystemRegistration. Keep state across scene reloads.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public static class MobileInput
{
    public static Vector2 Move { get; set; }
    public static bool RunHeld { get; set; }

    private static bool attackPressed;
    private static bool jumpPressed;
    private static bool dodgePressed;
    private static bool skillPressed;

    public static void PressAttack()
    {
        attackPressed = true;
    }

    public static void PressJump()
    {
        jumpPressed = true;
    }

    public static void PressDodge()
    {
        dodgePressed = true;
    }

    public static void PressSkill()
    {
        skillPressed = true;
    }

    public static bool ConsumeAttack()
    {
        bool pressed = attackPressed;
        attackPressed = false;
        return pressed;
    }

    public static bool ConsumeJump()
    {
        bool pressed = jumpPressed;
        jumpPressed = false;
        return pressed;
    }

    public static bool ConsumeDodge()
    {
        bool pressed = dodgePressed;
        dodgePressed = false;
        return pressed;
    }

    public static bool ConsumeSkill()
    {
        bool pressed = skillPressed;
        skillPressed = false;
        return pressed;
    }

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reset()
    {
        Move = Vector2.zero;
        RunHeld = false;

        attackPressed = false;
        jumpPressed = false;
        dodgePressed = false;
        skillPressed = false;
    }
}
