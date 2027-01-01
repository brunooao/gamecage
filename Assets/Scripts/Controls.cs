using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Funciona com o Input System novo ou com o antigo.
public static class Controls
{
#if ENABLE_INPUT_SYSTEM
    static Keyboard K => Keyboard.current;
    static Mouse M => Mouse.current;
    static float Axis(bool pos, bool neg) => (pos ? 1f : 0f) - (neg ? 1f : 0f);
    public static Vector2 Move => new Vector2(Axis(K.dKey.isPressed, K.aKey.isPressed), Axis(K.wKey.isPressed, K.sKey.isPressed));
    public static Vector2 Look => M.delta.ReadValue() * 0.08f;
    public static bool Jump => K.spaceKey.wasPressedThisFrame;
    public static bool JumpHeld => K.spaceKey.isPressed;
    public static bool SlidePressed => K.leftCtrlKey.wasPressedThisFrame || K.cKey.wasPressedThisFrame;
    public static bool Sprint => K.leftShiftKey.isPressed;
    public static bool Slide => K.leftCtrlKey.isPressed || K.cKey.isPressed;
    public static bool Dash => K.qKey.wasPressedThisFrame;
    public static bool Fire => M.leftButton.isPressed;
    public static bool Hook => M.rightButton.wasPressedThisFrame;
    public static bool HookHeld => M.rightButton.isPressed;
    public static bool Menu => K.tabKey.wasPressedThisFrame;
    public static bool Tree => K.tKey.wasPressedThisFrame;
    public static bool NextPart => K.gKey.wasPressedThisFrame;
    public static bool PlacePart => K.digit0Key.wasPressedThisFrame;
    public static bool Boss => K.bKey.wasPressedThisFrame;
    public static bool Scan => K.eKey.wasPressedThisFrame;
    public static bool Surface => K.rKey.wasPressedThisFrame;
    public static bool PlaceDrill => K.digit1Key.wasPressedThisFrame;
    public static bool PlaceTurret => K.digit2Key.wasPressedThisFrame;
    public static bool Bomb => K.fKey.wasPressedThisFrame;
    public static bool PlaceGenerator => K.digit3Key.wasPressedThisFrame;
    public static bool Recall => K.xKey.wasPressedThisFrame;
    public static bool Pause => K.escapeKey.wasPressedThisFrame;
    public static bool Swap => K.vKey.wasPressedThisFrame;
    public static bool Kit => K.hKey.wasPressedThisFrame;
    public static bool PlaceRefinery => K.digit4Key.wasPressedThisFrame;
    public static bool Improve => K.uKey.wasPressedThisFrame;
    public static bool PlaceBelt => K.digit5Key.wasPressedThisFrame;
    public static bool PlaceExcavator => K.digit6Key.wasPressedThisFrame;
    public static bool PlaceExtractor => K.digit7Key.wasPressedThisFrame;
    public static bool PlaceFoundry => K.digit8Key.wasPressedThisFrame;
    public static bool PlaceBorer => K.digit9Key.wasPressedThisFrame;
    public static bool BeltHeld => K.digit5Key.isPressed;
#else
    public static Vector2 Move => new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
    public static Vector2 Look => new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 2f;
    public static bool Jump => Input.GetKeyDown(KeyCode.Space);
    public static bool JumpHeld => Input.GetKey(KeyCode.Space);
    public static bool SlidePressed => Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.C);
    public static bool Sprint => Input.GetKey(KeyCode.LeftShift);
    public static bool Slide => Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
    public static bool Dash => Input.GetKeyDown(KeyCode.Q);
    public static bool Fire => Input.GetMouseButton(0);
    public static bool Hook => Input.GetMouseButtonDown(1);
    public static bool HookHeld => Input.GetMouseButton(1);
    public static bool Menu => Input.GetKeyDown(KeyCode.Tab);
    public static bool Tree => Input.GetKeyDown(KeyCode.T);
    public static bool NextPart => Input.GetKeyDown(KeyCode.G);
    public static bool PlacePart => Input.GetKeyDown(KeyCode.Alpha0);
    public static bool Boss => Input.GetKeyDown(KeyCode.B);
    public static bool Scan => Input.GetKeyDown(KeyCode.E);
    public static bool Surface => Input.GetKeyDown(KeyCode.R);
    public static bool PlaceDrill => Input.GetKeyDown(KeyCode.Alpha1);
    public static bool PlaceTurret => Input.GetKeyDown(KeyCode.Alpha2);
    public static bool Bomb => Input.GetKeyDown(KeyCode.F);
    public static bool PlaceGenerator => Input.GetKeyDown(KeyCode.Alpha3);
    public static bool Recall => Input.GetKeyDown(KeyCode.X);
    public static bool Pause => Input.GetKeyDown(KeyCode.Escape);
    public static bool Swap => Input.GetKeyDown(KeyCode.V);
    public static bool Kit => Input.GetKeyDown(KeyCode.H);
    public static bool PlaceRefinery => Input.GetKeyDown(KeyCode.Alpha4);
    public static bool Improve => Input.GetKeyDown(KeyCode.U);
    public static bool PlaceBelt => Input.GetKeyDown(KeyCode.Alpha5);
    public static bool PlaceExcavator => Input.GetKeyDown(KeyCode.Alpha6);
    public static bool PlaceExtractor => Input.GetKeyDown(KeyCode.Alpha7);
    public static bool PlaceFoundry => Input.GetKeyDown(KeyCode.Alpha8);
    public static bool PlaceBorer => Input.GetKeyDown(KeyCode.Alpha9);
    public static bool BeltHeld => Input.GetKey(KeyCode.Alpha5);
#endif
}
