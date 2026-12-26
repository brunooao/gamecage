using UnityEngine;

// Interface: desenhada numa tela virtual de 720 linhas, para escalar com a resolução.
public partial class Game
{
    static readonly string[] Names = { "Dano do laser", "Raio de explosão", "Mobilidade", "Mini-drone", "Vida máxima" };
    static readonly string[] Hints = { "Quebra e fere mais", "Atinge blocos vizinhos", "Dash e gancho melhores", "Minera sozinho ao seu lado", "+25 de vida" };

    // Raio, mobilidade, drones e vida têm teto; o dano do laser não.
    public static readonly int[] Caps = { int.MaxValue, 4, 5, 6, 20 };
    static readonly int[] BaseCost = { 40, 400, 100, 200, 40 };

    // O laser, sem teto, encarece em progressão geométrica; o resto, pelo quadrado do nível.
    public static int Price(int upgrade, int level) => upgrade == 0
        ? (int)Mathf.Min(BaseCost[0] * Mathf.Pow(1.35f, level), 1e9f)
        : BaseCost[upgrade] * (level + 1) * (level + 1);

    static readonly Color Panel = new Color(0.04f, 0.05f, 0.09f, 0.82f);
    static readonly Color Accent = new Color(1f, 0.55f, 0.15f);
    static readonly Color Soft = new Color(0.65f, 0.72f, 0.85f);

    GUIStyle text, center, small, big, huge, button;
    float W, H = 720, scale = 1;

    void Styles()
    {
        if (text != null) return;
        text = Style(16, TextAnchor.UpperLeft);
        center = Style(16, TextAnchor.MiddleCenter);
        small = Style(13, TextAnchor.UpperLeft);
        big = Style(24, TextAnchor.MiddleCenter);
        big.fontStyle = FontStyle.Bold;
        huge = Style(64, TextAnchor.MiddleCenter);
        huge.fontStyle = FontStyle.Bold;
        button = Style(16, TextAnchor.MiddleCenter);
        button.normal.background = Fill(new Color(0.13f, 0.16f, 0.25f, 0.95f));
        button.hover.background = Fill(new Color(0.85f, 0.42f, 0.1f, 1f));
        button.active.background = Fill(new Color(1f, 0.6f, 0.2f, 1f));
    }

    static GUIStyle Style(int size, TextAnchor anchor)
    {
        var style = new GUIStyle(GUI.skin.label) { fontSize = size, alignment = anchor };
        style.normal.textColor = Color.white;
        style.hover.textColor = Color.white;
        style.active.textColor = Color.white;
        return style;
    }

    static Texture2D Fill(Color color)
    {
        var texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, color);
        texture.Apply();
        return texture;
    }

    static void Box(Rect area, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    static void Write(Rect area, string value, GUIStyle style, Color color)
    {
        GUI.color = color;
        GUI.Label(area, value, style);
        GUI.color = Color.white;
    }

    static void Bar(Rect area, float fill, Color color)
    {
        Box(area, new Color(0, 0, 0, 0.65f));
        Box(new Rect(area.x + 2, area.y + 2, (area.width - 4) * Mathf.Clamp01(fill), area.height - 4), color);
    }

    bool Button(float x, float y, float width, float height, string label)
    {
        if (!GUI.Button(new Rect(x, y, width, height), label, button)) return false;
        Sound.Click();
        return true;
    }

    void Window(float width, float height, string title, out float x, out float y)
    {
        x = W / 2 - width / 2;
        y = H / 2 - height / 2;
        Box(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.45f));
        Box(new Rect(x, y, width, height), Panel);
        Box(new Rect(x, y, width, 4), Accent);
        Write(new Rect(x, y + 14, width, 34), title, big, Color.white);
    }

    void OnGUI()
    {
        Styles();
        scale = Screen.height / H;
        W = Screen.width / scale;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));

        if (title || won) TitleScreen();
        else if (paused) PauseScreen();
        else if (Save.choosing) ModuleScreen();
        else
        {
            Overlay();
            Status();
            if (menu) UpgradeScreen();
        }
    }

    void TitleScreen()
    {
        Box(new Rect(0, 0, W, H), new Color(0.02f, 0.03f, 0.06f, 0.35f));
        Write(new Rect(0, H * 0.22f, W, 90), won ? "NÚCLEO PARTIDO" : "CORE BREAKER", huge, Accent);
        string line = won ? $"Tempo total: {(int)(Save.playSeconds / 60)} min"
            : Save.playSeconds > 0 ? $"Setor {Sector.Index + 1}: {Sector.Current.Name}  ·  {(int)(Save.playSeconds / 60)} min jogados" : "Cave fundo. Fique mais forte. Parta o núcleo.";
        Write(new Rect(0, H * 0.22f + 90, W, 30), line, center, Soft);
        if (!Button(W / 2 - 130, H * 0.62f, 260, 56, won ? "CONTINUAR" : Save.playSeconds > 0 ? "CONTINUAR ESCAVANDO" : "JOGAR")) return;
        title = won = false;
        Lock(true);
    }

    int page; // 0 menu, 1 controles, 2 conquistas

    static readonly string[] Keys =
    {
        "WASD andar · Shift correr · Espaço pular (duas vezes)", "Ctrl ou C deslizar · Q dash · corra junto à parede",
        "Botão esquerdo atirar · direito gancho", "V trocar arma · F carga sísmica · E scanner · H kit",
        "1 perfuratriz · 2 torre · 3 gerador · 4 refinaria · 5 esteira", "U melhorar máquina · X recolher",
        "B invocar boss · R voltar ao topo · Tab upgrades",
    };

    void HelpScreen()
    {
        Window(620, 400, "CONTROLES", out float x, out float y);
        for (int i = 0; i < Keys.Length; i++) Write(new Rect(x + 20, y + 66 + i * 36, 580, 28), Keys[i], center, Color.white);
        if (Button(x + 180, y + 340, 260, 40, "Voltar")) page = 0;
    }

    void FeatScreen()
    {
        Window(620, 500, "CONQUISTAS", out float x, out float y);
        for (int i = 0; i < Feats.Length; i++)
        {
            bool done = (Save.feats & (1 << i)) != 0;
            string progress = done ? "✓" : $"{Mathf.Min(FeatValue(i), Feats[i].goal)}/{Feats[i].goal}";
            Write(new Rect(x + 30, y + 62 + i * 36, 560, 28), $"{progress}   {Feats[i].name}", text, done ? Accent : Soft);
        }
        Write(new Rect(x + 30, y + 400, 560, 24), $"Quedas: {Save.deaths}   ·   Melhor combo: {Save.bestCombo}", center, Soft);
        if (Button(x + 180, y + 440, 260, 40, "Voltar")) page = 0;
    }

    void PauseScreen()
    {
        if (page == 1) { HelpScreen(); return; }
        if (page == 2) { FeatScreen(); return; }
        Window(380, 440, "PAUSA", out float x, out float y);
        if (Button(x + 40, y + 62, 300, 44, "Continuar")) SetPaused(false);
        Write(new Rect(x + 40, y + 122, 300, 24), "Volume", text, Soft);
        AudioListener.volume = GUI.HorizontalSlider(new Rect(x + 40, y + 150, 300, 20), AudioListener.volume, 0, 1);
        Write(new Rect(x + 40, y + 178, 300, 24), "Sensibilidade do mouse", text, Soft);
        Player.Sensitivity = GUI.HorizontalSlider(new Rect(x + 40, y + 206, 300, 20), Player.Sensitivity, 0.2f, 3);
        if (Button(x + 40, y + 248, 300, 44, "Controles")) page = 1;
        if (Button(x + 40, y + 304, 300, 44, "Conquistas")) page = 2;
        if (!Button(x + 40, y + 372, 300, 44, "Voltar ao título")) return;
        SetPaused(false);
        title = true;
        Lock(false);
        Persist();
    }

    void ModuleScreen()
    {
        if (offer == null) offer = Modules.Offer();
        Window(620, 320, "ESCOLHA UM MÓDULO PERMANENTE", out float x, out float y);
        int chosen = -1;
        for (int i = 0; i < offer.Count; i++)
            if (Button(x + 30, y + 70 + i * 74, 560, 62, Modules.Names[offer[i]])) chosen = offer[i];
        if (chosen < 0 && offer.Count > 0) return;
        if (chosen >= 0) Save.modules |= 1 << chosen;
        Save.choosing = false;
        Sound.Sting();
        Lock(true);
        Persist();
    }

    // Elementos presos a pontos do mundo.
    void Overlay()
    {
        var view = Camera.main;
        if (!view) return;
        for (int i = popups.Count - 1; i >= 0; i--)
        {
            var popup = popups[i];
            float age = Time.time - popup.born;
            if (age > 0.8f) { popups.RemoveAt(i); continue; }
            var point = view.WorldToScreenPoint(popup.position + Vector3.up * age * 1.3f);
            if (point.z <= 0) continue;
            var color = popup.color;
            color.a = 1 - age / 0.8f;
            Write(new Rect(point.x / scale - 60, H - point.y / scale, 120, 28), popup.text, big, color);
        }
        if (scanTimer <= 0) return;
        foreach (var (position, type) in scan)
        {
            var screen = view.WorldToScreenPoint(position);
            if (screen.z <= 0) continue;
            var color = type.Color.maxColorComponent < 0.2f ? Color.gray : type.Color;
            Write(new Rect(screen.x / scale - 12, H - screen.y / scale - 12, 80, 24), type.Gas ? "! gás" : "◆", text, color);
        }
    }

    void Status()
    {
        // Vida e recursos.
        Box(new Rect(16, 16, 250, 108), Panel);
        Write(new Rect(28, 22, 230, 24), $"VIDA  {Mathf.CeilToInt(Player.Health)} / {Player.MaxHealth}", text, Color.white);
        Bar(new Rect(28, 48, 226, 14), Player.Health / Player.MaxHealth, new Color(0.9f, 0.25f, 0.3f));
        Write(new Rect(28, 68, 230, 24), $"Minério  {Save.ore}", text, Accent);
        Write(new Rect(28, 94, 230, 24), $"Carvão {Save.coal}    Cobre {Save.copper}", small, Soft);

        Box(new Rect(16, 132, 250, 50), Panel);
        Write(new Rect(28, 136, 230, 22), "CONTRATO", small, Accent);
        Write(new Rect(28, 156, 230, 22), ContractText, small, Color.white);

        if (vault.Hint.Length > 0) Write(new Rect(16, 188, 420, 22), vault.Hint, small, Soft);

        // Setor, profundidade e combo.
        int depth = Mathf.Max(0, Mathf.RoundToInt(-Player.transform.position.y));
        Box(new Rect(W - 236, 16, 220, 82), Panel);
        Write(new Rect(W - 224, 22, 200, 24), $"{Sector.Current.Name}  ·  {depth} m", text, Color.white);
        Bar(new Rect(W - 224, 50, 196, 10), depth / (float)World.Depth, Soft);
        Write(new Rect(W - 224, 68, 200, 24), combo > 1 ? $"COMBO {combo}   x{Multiplier:0.0}" : "Sem combo", text, combo > 1 ? Accent : Soft);
        if (combo > 1) Bar(new Rect(W - 236, 100, 220, 8), comboTimer / 2.5f, Accent);

        // Objetivo e boss.
        Box(new Rect(W / 2 - 200, 12, 400, 62), Panel);
        if (Boss != null)
        {
            Write(new Rect(W / 2 - 200, 16, 400, 26), Boss.Shielded ? "GUARDIÃO (ESCUDO)" : "GUARDIÃO", center, Color.white);
            Bar(new Rect(W / 2 - 188, 46, 376, 18), Boss.Health / Boss.MaxHealth, new Color(0.8f, 0.2f, 0.9f));
            if (Boss.Exposed) Write(new Rect(W / 2 - 200, 80, 400, 30), "NÚCLEO EXPOSTO: DANO x3", big, new Color(1f, 0.95f, 0.4f));
        }
        else
        {
            int have = Mathf.Min(Save.quotaOre, Sector.Current.Quota);
            Write(new Rect(W / 2 - 200, 14, 400, 24), BossReady ? "Aperte B para invocar o boss" : $"{Sector.Current.Ore}  {have}/{Sector.Current.Quota}", center, BossReady ? Accent : Color.white);
            Bar(new Rect(W / 2 - 188, 42, 376, 9), have / (float)Sector.Current.Quota, Accent);
            Bar(new Rect(W / 2 - 188, 56, 376, 9), Charge, new Color(0.8f, 0.2f, 0.9f));
        }
        if (Time.time < bannerTime)
        {
            Box(new Rect(W / 2 - 280, H * 0.22f, 560, 48), Panel);
            Write(new Rect(W / 2 - 280, H * 0.22f + 7, 560, 34), banner, big, Accent);
        }

        if (tip >= 0 && Time.time < tipTime)
        {
            Box(new Rect(W / 2 - 320, H - 122, 640, 34), Panel);
            Write(new Rect(W / 2 - 320, H - 122, 640, 34), TipTexts[tip], center, Color.white);
        }

        // Mira, alvo e calor.
        bool hit = Time.time < hitTime;
        Write(new Rect(W / 2 - 20, H / 2 - 20, 40, 40), hit ? "✕" : "+", big, hit ? Color.red : Color.white);
        Write(new Rect(W / 2 + 22, H / 2 - 12, 240, 24), Player.Target, small, Soft);
        if (Player.Heat > 0.01f) Bar(new Rect(W / 2 - 80, H / 2 + 34, 160, 10), Player.Heat, Player.Overheated ? Color.red : Accent);

        var nearby = NearestMachine(false);
        if (nearby && nearby.Data.level >= Machine.MaxLevel) nearby = null;

        // Barra de ferramentas.
        string[] slots =
        {
            "1 Perfuratriz\n120 + 10 carvão", "2 Torre\n200 + 10 cobre", "3 Gerador\n150 + 20 carvão", "4 Refinaria\n300 + 15 cobre", "5 Esteira\n10",
            "F Carga\n" + (bombCooldown > 0 ? $"{bombCooldown:0} s" : "pronta"), "E Scanner\n" + (scanCooldown > 0 ? $"{scanCooldown:0} s" : "pronto"),
            "H Kit\n40 + 3 carvão", Save.bossTier > 0 ? "V Arma\n" + (Player.Cannon ? "canhão" : "laser") : "V Arma\n1º guardião",
        };
        float step = Mathf.Min(124, (W - 16) / slots.Length);
        float x = W / 2 - slots.Length * step / 2;
        for (int i = 0; i < slots.Length; i++)
        {
            Box(new Rect(x + i * step, H - 58, step - 6, 46), Panel);
            Write(new Rect(x + i * step, H - 58, step - 6, 46), slots[i], small, Soft);
        }
        Write(new Rect(16, H - 82, 600, 22), nearby ? $"U melhorar ({Machine.UpgradeCost(nearby.Data.level)} + 5 cobre) · X recolher" : "Tab upgrades · Esc pausa · X recolher · R topo", small, Soft);
    }

    float wipeArmed;

    void UpgradeScreen()
    {
        Window(520, 560, "UPGRADES", out float x, out float y);
        int[] levels = { Save.laser, Save.radius, Save.mobility, Save.drones, Save.health };
        Write(new Rect(x + 30, y + 52, 460, 24), $"Minério disponível: {Save.ore}", center, Accent);
        for (int i = 0; i < Names.Length; i++)
        {
            int cost = Price(i, levels[i]);
            bool maxed = levels[i] >= Caps[i];
            GUI.enabled = !maxed && Save.ore >= cost;
            string price = maxed ? "MÁXIMO" : cost.ToString();
            if (Button(x + 30, y + 86 + i * 58, 460, 50, $"{Names[i]}  nv {levels[i]}  ·  {price}\n{Hints[i]}")) Buy(i, cost);
        }
        GUI.enabled = true;
        string times = $"Tempo de jogo: {(int)(Save.playSeconds / 60)} min";
        for (int i = 0; i < Save.sectorMinutes.Count; i++) times += $"   S{i + 1}: {Save.sectorMinutes[i]:0}";
        Write(new Rect(x + 30, y + 384, 460, 24), times, center, Soft);
        GUI.enabled = Boss == null;
        if (Button(x + 30, y + 420, 460, 46, "Nova escavação (refaz a mina)"))
        {
            menu = false;
            Lock(true);
            NewMine();
        }
        GUI.enabled = true;
        // Dois cliques: um só, sem querer, apagaria horas de jogo.
        bool armed = Time.unscaledTime < wipeArmed;
        if (Button(x + 80, y + 492, 360, 36, armed ? "Clique de novo para apagar TUDO" : "Apagar save"))
        {
            if (armed) Wipe();
            wipeArmed = armed ? 0 : Time.unscaledTime + 3;
        }
    }

    void Wipe()
    {
        System.IO.File.Delete(SavePath);
        System.IO.File.Delete(SavePath + ".bak");
        Shot.Clear();
        popups.Clear();
        scanTimer = 0;
        Save = new SaveData();
        foreach (var d in FindObjectsByType<Drone>(FindObjectsSortMode.None)) Destroy(d.gameObject);
        drones = 0;
        foreach (var item in BeltItem.All.ToArray()) Destroy(item.gameObject);
        combo = 0;
        tip = -1;
        foreach (var m in FindObjectsByType<Machine>(FindObjectsSortMode.None)) Destroy(m.gameObject);
        foreach (var e in Enemy.All.ToArray()) Destroy(e.gameObject);
        if (Boss) Destroy(Boss.gameObject);
        Boss = null;
        World.Build();
        Player.Respawn();
    }
}
