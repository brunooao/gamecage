using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Controle (gamepad). A leitura do aparelho só existe no Input System novo;
// o resto (zona morta, curva, apertos) trabalha sobre os valores crus.
public static class Pad
{
    public enum Btn { A, B, X, Y, LB, RB, LT, RT, L3, R3, Start, Select, Up, Down, Left, Right }

    public static Vector2 RawMove, RawLook;
    public static int RawHeld; // um bit por botão
    static int held, previous;
    static float rumbleUntil;

    public static Vector2 Move { get; private set; }
    public static Vector2 Look { get; private set; }
    // Ligado enquanto o último comando veio do controle.
    public static bool Active { get; private set; }

    public static bool Held(Btn b) => (held & (1 << (int)b)) != 0;
    public static bool Down(Btn b) => Held(b) && (previous & (1 << (int)b)) == 0;
    // Um aperto já usado por um menu não vale de novo no jogo.
    public static void Consume(Btn b) => previous |= 1 << (int)b;

    // Zona morta redonda, sem degrau na borda, e curva para mirar com delicadeza perto do centro.
    static Vector2 Shape(Vector2 raw, float curve)
    {
        float size = raw.magnitude, dead = Settings.S.deadzone;
        if (size <= dead) return Vector2.zero;
        float live = Mathf.Clamp01((size - dead) / (1 - dead));
        return raw * (Mathf.Pow(live, curve) / size);
    }

    // Uma vez por quadro. mouseOrKeys: o jogador voltou para o teclado.
    public static void Read(bool mouseOrKeys)
    {
        Device();
        previous = held;
        held = RawHeld;
        Move = Shape(RawMove, 1);
        Look = Shape(RawLook, Settings.S.padCurve);
        if (held != 0 || Move.magnitude > 0 || Look.magnitude > 0) Active = true;
        else if (mouseOrKeys) Active = false;
        if (rumbleUntil > 0 && Time.unscaledTime >= rumbleUntil) Stop();
    }

#if ENABLE_INPUT_SYSTEM
    static void Device()
    {
        var pad = Gamepad.current;
        if (pad == null)
        {
            RawMove = RawLook = Vector2.zero;
            RawHeld = 0;
            return;
        }
        RawMove = pad.leftStick.ReadValue();
        RawLook = pad.rightStick.ReadValue();
        RawHeld = Bit(pad.buttonSouth.isPressed, Btn.A) | Bit(pad.buttonEast.isPressed, Btn.B)
            | Bit(pad.buttonWest.isPressed, Btn.X) | Bit(pad.buttonNorth.isPressed, Btn.Y)
            | Bit(pad.leftShoulder.isPressed, Btn.LB) | Bit(pad.rightShoulder.isPressed, Btn.RB)
            | Bit(pad.leftTrigger.isPressed, Btn.LT) | Bit(pad.rightTrigger.isPressed, Btn.RT)
            | Bit(pad.leftStickButton.isPressed, Btn.L3) | Bit(pad.rightStickButton.isPressed, Btn.R3)
            | Bit(pad.startButton.isPressed, Btn.Start) | Bit(pad.selectButton.isPressed, Btn.Select)
            | Bit(pad.dpad.up.isPressed, Btn.Up) | Bit(pad.dpad.down.isPressed, Btn.Down)
            | Bit(pad.dpad.left.isPressed, Btn.Left) | Bit(pad.dpad.right.isPressed, Btn.Right);
    }

    static int Bit(bool on, Btn b) => on ? 1 << (int)b : 0;

    static void Motors(float low, float high) => Gamepad.current?.SetMotorSpeeds(low, high);
#else
    static void Device() { }
    static void Motors(float low, float high) { }
#endif

    public static void Rumble(float strength)
    {
        if (!Active || !Settings.S.vibration) return;
        Motors(Mathf.Clamp01(strength * 1.5f), Mathf.Clamp01(strength));
        rumbleUntil = Time.unscaledTime + 0.18f;
    }

    public static void Stop()
    {
        rumbleUntil = 0;
        Motors(0, 0);
    }
}
