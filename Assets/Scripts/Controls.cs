using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Funciona com o Input System novo ou com o antigo. Cada ação aceita a tecla que o jogador quiser.
public static class Controls
{
    public enum Act { Forward, Back, Left, Right, Jump, Sprint, Slide, Dash, Fire, Hook, Upgrades, Tree, Scan, Boss, Surface, Bomb, Swap, Kit, Recall, Improve, NextPart, PlacePart, Drill, Turret, Generator, Refinery, Belt, Excavator, Extractor, Foundry, Borer }

    public static readonly string[] Labels = { "Andar para frente", "Andar para trás", "Andar à esquerda", "Andar à direita", "Pular", "Correr", "Deslizar", "Dash", "Atirar / minerar", "Gancho", "Tela de upgrades", "Árvore de habilidades", "Scanner / usar", "Invocar boss", "Voltar ao topo", "Carga sísmica", "Trocar arma", "Kit de reparo", "Recolher máquina", "Melhorar máquina", "Próxima peça", "Instalar peça", "Perfuratriz", "Torre", "Gerador", "Refinaria", "Esteira", "Escavadeira", "Extrator", "Fundição", "Tatu" };
    static readonly string[] KeyNames = { "A", "B", "C", "D", "E", "F", "G", "H", "I", "J", "K", "L", "M", "N", "O", "P", "Q", "R", "S", "T", "U", "V", "W", "X", "Y", "Z", "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "Espaço", "Shift", "Shift dir.", "Ctrl", "Ctrl dir.", "Alt", "Tab", "Enter", "Backspace", "Seta cima", "Seta baixo", "Seta esq.", "Seta dir.", "Mouse esq.", "Mouse dir.", "Mouse meio" };
    const int Mouse0 = 49; // os botões do mouse vêm depois das teclas
    static readonly int[] Default = { 22, 18, 0, 3, 36, 37, 39, 16, 49, 50, 42, 19, 4, 1, 17, 5, 21, 7, 23, 20, 6, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35 };
    static readonly int[] DefaultAlt = { -1, -1, -1, -1, -1, -1, 2, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1 };

    static int[] keys = (int[])Default.Clone(), alt = (int[])DefaultAlt.Clone();
    static bool sprinting, sliding, firing, hooking, padSprint;

    public static void Bind(SettingsData s)
    {
        // Opções de uma versão com menos ações voltam ao padrão.
        if (s.keys == null || s.keys.Length != Default.Length) s.keys = (int[])Default.Clone();
        if (s.altKeys == null || s.altKeys.Length != Default.Length) s.altKeys = (int[])DefaultAlt.Clone();
        keys = s.keys;
        alt = s.altKeys;
        sprinting = sliding = firing = hooking = padSprint = false;
    }

    // Tecla já usada troca de lugar com a antiga, para nenhuma ação ficar sem botão.
    public static void Rebind(Act act, int code)
    {
        int old = keys[(int)act];
        for (int i = 0; i < keys.Length; i++)
        {
            if (i != (int)act && keys[i] == code) keys[i] = old;
            if (alt[i] == code) alt[i] = -1;
        }
        keys[(int)act] = code;
    }

    public static void ResetKeys()
    {
        System.Array.Copy(Default, keys, Default.Length);
        System.Array.Copy(DefaultAlt, alt, DefaultAlt.Length);
    }

    public static string Name(Act act) => KeyNames[keys[(int)act]];

    // Botão do controle de cada ação; as que faltam ficam na roda de construção.
    static int Button(Act a, bool held)
    {
        Pad.Btn b;
        switch (a)
        {
            case Act.Jump: b = Pad.Btn.A; break;
            case Act.Slide: b = Pad.Btn.B; break;
            case Act.Scan: b = Pad.Btn.X; break;
            case Act.Fire: b = Pad.Btn.RT; break;
            case Act.Hook: b = Pad.Btn.LT; break;
            case Act.Dash: b = Pad.Btn.RB; break;
            case Act.Bomb: b = Pad.Btn.LB; break;
            case Act.Kit: b = Pad.Btn.R3; break;
            case Act.Upgrades: b = Pad.Btn.Select; break;
            case Act.Tree: b = Pad.Btn.Up; break;
            case Act.Swap: b = Pad.Btn.Down; break;
            default: return 0;
        }
        return (held ? Pad.Held(b) : Pad.Down(b)) ? 1 : 0;
    }

    static bool Held(Act a) => Button(a, true) > 0 || IsHeld(keys[(int)a]) || (alt[(int)a] >= 0 && IsHeld(alt[(int)a]));
    static bool Down(Act a) => Button(a, false) > 0 || IsDown(keys[(int)a]) || (alt[(int)a] >= 0 && IsDown(alt[(int)a]));

    // Primeira tecla apertada neste quadro, para remapear; -1 se nenhuma.
    public static int AnyPressed()
    {
        for (int code = 0; code < KeyNames.Length; code++)
            if (IsDown(code)) return code;
        return -1;
    }

#if ENABLE_INPUT_SYSTEM
    static readonly Key[] Map = { Key.A, Key.B, Key.C, Key.D, Key.E, Key.F, Key.G, Key.H, Key.I, Key.J, Key.K, Key.L, Key.M, Key.N, Key.O, Key.P, Key.Q, Key.R, Key.S, Key.T, Key.U, Key.V, Key.W, Key.X, Key.Y, Key.Z, Key.Digit0, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9, Key.Space, Key.LeftShift, Key.RightShift, Key.LeftCtrl, Key.RightCtrl, Key.LeftAlt, Key.Tab, Key.Enter, Key.Backspace, Key.UpArrow, Key.DownArrow, Key.LeftArrow, Key.RightArrow };
    static UnityEngine.InputSystem.Controls.ButtonControl Source(int code) =>
        code < Mouse0 ? Keyboard.current[Map[code]] : code == Mouse0 ? Mouse.current.leftButton : code == Mouse0 + 1 ? Mouse.current.rightButton : Mouse.current.middleButton;
    static bool IsHeld(int code) => Source(code).isPressed;
    static bool IsDown(int code) => Source(code).wasPressedThisFrame;
    public static Vector2 Look => Mouse.current.delta.ReadValue() * 0.08f;
    public static bool Pause => Keyboard.current.escapeKey.wasPressedThisFrame;
    public static bool DiagnosticsKey => Keyboard.current[Key.F3].wasPressedThisFrame;
    public static bool MarkKey => Keyboard.current[Key.F4].wasPressedThisFrame;
#else
    static readonly KeyCode[] Map = { KeyCode.A, KeyCode.B, KeyCode.C, KeyCode.D, KeyCode.E, KeyCode.F, KeyCode.G, KeyCode.H, KeyCode.I, KeyCode.J, KeyCode.K, KeyCode.L, KeyCode.M, KeyCode.N, KeyCode.O, KeyCode.P, KeyCode.Q, KeyCode.R, KeyCode.S, KeyCode.T, KeyCode.U, KeyCode.V, KeyCode.W, KeyCode.X, KeyCode.Y, KeyCode.Z, KeyCode.Alpha0, KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Alpha5, KeyCode.Alpha6, KeyCode.Alpha7, KeyCode.Alpha8, KeyCode.Alpha9, KeyCode.Space, KeyCode.LeftShift, KeyCode.RightShift, KeyCode.LeftControl, KeyCode.RightControl, KeyCode.LeftAlt, KeyCode.Tab, KeyCode.Return, KeyCode.Backspace, KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow };
    static bool IsHeld(int code) => code < Mouse0 ? Input.GetKey(Map[code]) : Input.GetMouseButton(code - Mouse0);
    static bool IsDown(int code) => code < Mouse0 ? Input.GetKeyDown(Map[code]) : Input.GetMouseButtonDown(code - Mouse0);
    public static Vector2 Look => new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 2f;
    public static bool Pause => Input.GetKeyDown(KeyCode.Escape);
    public static bool DiagnosticsKey => Input.GetKeyDown(KeyCode.F3);
    public static bool MarkKey => Input.GetKeyDown(KeyCode.F4);
#endif

    // Uma vez por quadro: atualiza quem está no modo "apertar uma vez".
    public static void Tick()
    {
        var s = Settings.S;
        // No analógico, segurar o clique cansa: correr liga num aperto e desliga ao soltar a direção.
        if (Pad.Down(Pad.Btn.L3)) padSprint = !padSprint;
        if (Pad.Move.magnitude < 0.1f) padSprint = false;
        if (s.toggleSprint && Down(Act.Sprint)) sprinting = !sprinting;
        if (s.toggleSlide && Down(Act.Slide)) sliding = !sliding;
        if (s.toggleFire && Down(Act.Fire)) firing = !firing;
        if (s.toggleHook && Down(Act.Hook)) hooking = !hooking;
    }

    public static void Release() => sprinting = sliding = firing = hooking = padSprint = false;

    static float Axis(Act pos, Act neg) => (Held(pos) ? 1f : 0f) - (Held(neg) ? 1f : 0f);
    public static Vector2 Move => new Vector2(Axis(Act.Right, Act.Left), Axis(Act.Forward, Act.Back)) + Pad.Move;
    public static bool Jump => Down(Act.Jump);
    public static bool JumpHeld => Held(Act.Jump);
    public static bool Sprint => padSprint || (Settings.S.toggleSprint ? sprinting : Held(Act.Sprint));
    public static bool Slide => Settings.S.toggleSlide ? sliding : Held(Act.Slide);
    public static bool SlidePressed => Down(Act.Slide);
    public static bool Fire => Settings.S.toggleFire ? firing : Held(Act.Fire);
    public static bool Hook => Down(Act.Hook);
    public static bool HookHeld => Settings.S.toggleHook ? hooking : Held(Act.Hook);
    public static bool BeltHeld => Held(Act.Belt);
    public static bool Dash => Down(Act.Dash);
    public static bool Menu => Down(Act.Upgrades);
    public static bool Tree => Down(Act.Tree);
    public static bool Scan => Down(Act.Scan);
    public static bool Boss => Down(Act.Boss);
    public static bool Surface => Down(Act.Surface);
    public static bool Bomb => Down(Act.Bomb);
    public static bool Swap => Down(Act.Swap);
    public static bool Kit => Down(Act.Kit);
    public static bool Recall => Down(Act.Recall);
    public static bool Improve => Down(Act.Improve);
    public static bool NextPart => Down(Act.NextPart);
    public static bool PlacePart => Down(Act.PlacePart);
    public static bool PlaceDrill => Down(Act.Drill);
    public static bool PlaceTurret => Down(Act.Turret);
    public static bool PlaceGenerator => Down(Act.Generator);
    public static bool PlaceRefinery => Down(Act.Refinery);
    public static bool PlaceBelt => Down(Act.Belt);
    public static bool PlaceExcavator => Down(Act.Excavator);
    public static bool PlaceExtractor => Down(Act.Extractor);
    public static bool PlaceFoundry => Down(Act.Foundry);
    public static bool PlaceBorer => Down(Act.Borer);
}
