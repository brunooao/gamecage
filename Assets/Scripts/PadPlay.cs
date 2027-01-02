using UnityEngine;

// O que o controle faz além dos botões diretos: escolher o que construir e apontar nos menus.
public partial class Game
{
    static readonly string[] Wheel =
    {
        "Perfuratriz", "Torre", "Gerador", "Refinaria", "Esteira", "Escavadeira", "Extrator", "Fundição", "Tatu",
        "Instalar peça", "Trocar peça", "Melhorar", "Recolher", "Invocar boss", "Voltar ao topo",
    };
    int wheel;
    Vector2 cursor = new Vector2(640, 360);
    bool padClick;

    // Direcional escolhe, Y executa. Segurar Y arrasta a esteira.
    void PadBuild()
    {
        int turn = (Pad.Down(Pad.Btn.Right) ? 1 : 0) - (Pad.Down(Pad.Btn.Left) ? 1 : 0);
        if (turn != 0)
        {
            wheel = (wheel + turn + Wheel.Length) % Wheel.Length;
            Sound.Click();
        }
        if (wheel == 4 && Pad.Held(Pad.Btn.Y)) { Place(Machine.Belt, !Pad.Down(Pad.Btn.Y)); return; }
        if (!Pad.Down(Pad.Btn.Y)) return;
        int[] kinds = { Machine.Drill, Machine.Turret, Machine.Generator, Machine.Refinery, Machine.Belt, Machine.Excavator, Machine.Extractor, Machine.Foundry, Machine.Borer };
        if (wheel < kinds.Length) Place(kinds[wheel]);
        else if (wheel == 9) Place(Machine.Belt, false, part);
        else if (wheel == 10) part = part % (Factory.Names.Length - 1) + 1;
        else if (wheel == 11) Improve();
        else if (wheel == 12) Recall();
        else if (wheel == 13) { if (BossReady && Boss == null) SummonBoss(); }
        else if (Boss == null) Player.Return();
    }

    // Nos menus o analógico esquerdo move um ponteiro e A clica.
    void PadMenu()
    {
        padClick = false;
        if (!MenuOpen || !Pad.Active) return;
        var move = Pad.Move * (650 * Time.unscaledDeltaTime);
        cursor = new Vector2(Mathf.Clamp(cursor.x + move.x, 0, W > 0 ? W : 1280), Mathf.Clamp(cursor.y - move.y, 0, 720));
        padClick = Pad.Down(Pad.Btn.A);
    }

    Vector2 Pointer => Pad.Active ? cursor : Event.current.mousePosition;

    static bool Inside(Rect area, Vector2 p) => p.x >= area.x && p.x < area.x + area.width && p.y >= area.y && p.y < area.y + area.height;

    // Um aperto vale para um botão só.
    bool PadClicked(Rect area)
    {
        if (!padClick || !GUI.enabled || Event.current.type != EventType.Repaint || !Inside(area, cursor)) return false;
        padClick = false;
        Pad.Consume(Pad.Btn.A);
        return true;
    }

    void PadOverlay()
    {
        if (!Pad.Active) return;
        if (MenuOpen)
        {
            Box(new Rect(cursor.x - 7, cursor.y - 7, 14, 14), Color.black);
            Box(new Rect(cursor.x - 5, cursor.y - 5, 10, 10), Accent);
            return;
        }
        string label = wheel == 10 || wheel == 9 ? $"{Wheel[wheel]}: {Factory.Names[part]}" : Wheel[wheel];
        Box(new Rect(W / 2 - 200, H - 92, 400, 24), Panel);
        Write(new Rect(W / 2 - 200, H - 91, 400, 22), $"<  {label}  >   (Y)", center, Accent);
    }
}
