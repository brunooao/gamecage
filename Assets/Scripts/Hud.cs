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

    static readonly Color Solid = new Color(0.04f, 0.05f, 0.09f, 0.94f);
    static Color Panel => new Color(0.04f, 0.05f, 0.09f, 0.82f * Settings.S.hudOpacity);
    static readonly Color Accent = new Color(1f, 0.55f, 0.15f);
    static readonly Color Soft = new Color(0.65f, 0.72f, 0.85f);

    GUIStyle text, center, small, tiny, big, huge, button;
    float W, H = 720, scale = 1;

    readonly System.Collections.Generic.Dictionary<string, Texture2D> icons = new System.Collections.Generic.Dictionary<string, Texture2D>();
    float orePunch, ghost = 1;
    int shownOre;

    Texture2D Art(string name)
    {
        if (!icons.TryGetValue(name, out var texture)) icons[name] = texture = Resources.Load<Texture2D>("Icons/" + name);
        return texture;
    }

    void Icon(string name, Rect area, float alpha = 1)
    {
        var texture = Art(name);
        if (!texture) return;
        GUI.color = new Color(1, 1, 1, alpha);
        GUI.DrawTexture(area, texture);
        GUI.color = Color.white;
    }

    // Moldura vermelha ao levar dano; pulsa com pouca vida.
    void Hurt()
    {
        var texture = Art("moldura");
        if (!texture) return;
        float life = Player.Health / Player.MaxHealth;
        float alpha = Mathf.Clamp01(1 - (Time.time - Player.HurtAt) / 0.6f) * (Settings.S.reduceFlashes ? 0.3f : 0.7f);
        if (life < 0.3f) alpha = Mathf.Max(alpha, Settings.S.reduceFlashes ? 0.25f : 0.3f + Mathf.Sin(Time.time * 5) * 0.15f);
        if (alpha <= 0) return;
        GUI.color = new Color(0.9f, 0.05f, 0.08f, alpha);
        GUI.DrawTexture(new Rect(0, 0, W, H), texture);
        GUI.color = Color.white;
    }

    void Styles()
    {
        if (text != null) return;
        text = Style(16, TextAnchor.UpperLeft);
        center = Style(16, TextAnchor.MiddleCenter);
        small = Style(13, TextAnchor.UpperLeft);
        tiny = Style(11, TextAnchor.MiddleCenter);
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
        var area = new Rect(x, y, width, height);
        bool clicked = GUI.Button(area, label, button);
        if (!clicked && !PadClicked(area)) return false;
        Sound.Click();
        return true;
    }

    void Window(float width, float height, string title, out float x, out float y)
    {
        x = W / 2 - width / 2;
        y = H / 2 - height / 2;
        Box(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.45f));
        Box(new Rect(x, y, width, height), Solid);
        Box(new Rect(x, y, width, 4), Accent);
        Write(new Rect(x, y + 14, width, 34), title, big, Color.white);
    }

    void Scale(float size)
    {
        scale = Screen.height / 720f * size;
        H = 720 / size;
        W = Screen.width / scale;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
    }

    void OnGUI()
    {
        Styles();
        Scale(1);
        Screens();
        Scale(MenuOpen ? 1 : Settings.S.hudScale);
        if (!title) DiagnosticsPanel();
        PadOverlay();
        if (Event.current.type == EventType.Repaint) padClick = false;
    }

    void Screens()
    {
        if (TreeOpen && !title && !won && !paused) { DrawTree(); return; }
        if (page == 4 && (title || paused)) SettingsScreen();
        else if (title || won) TitleScreen();
        else if (paused) PauseScreen();
        else if (Save.choosing) ModuleScreen();
        else
        {
            Scale(Settings.S.hudScale);
            Hurt();
            Overlay();
            Status();
            Captions();
            if (menu) { Scale(1); UpgradeScreen(); }
        }
        if (Settings.S.showFps) Write(new Rect(W - 90, H - 20, 86, 18), $"{fps:0} FPS", small, Soft);
    }

    void Captions()
    {
        if (!Settings.S.captions || Time.unscaledTime >= Sound.CaptionUntil) return;
        int size = Settings.S.captionSize;
        var style = size == 0 ? small : size == 1 ? center : big;
        float width = 260 + size * 70;
        var area = new Rect(W / 2 - width / 2, H - 160, width, 24 + size * 6);
        if (Settings.S.captionBack) Box(area, new Color(0, 0, 0, 0.75f));
        Write(area, Sound.Caption, style, Color.white);
    }

    void TitleScreen()
    {
        Box(new Rect(0, 0, W, H), new Color(0.02f, 0.03f, 0.06f, 0.35f));
        var logo = won ? null : Art("logo");
        if (logo)
        {
            float bob = Mathf.Sin(Time.unscaledTime * 1.6f) * 5;
            GUI.DrawTexture(new Rect(W / 2 - 320, H * 0.22f - 50 + bob, 640, 168), logo);
        }
        else Write(new Rect(0, H * 0.22f, W, 90), won ? "NÚCLEO PARTIDO" : "CORE BREAKER", huge, Accent);
        string line = won ? $"Tempo total: {(int)(Save.playSeconds / 60)} min  ·  o Coração continua, cada vez mais fundo"
            : Save.playSeconds > 0 ? $"Setor {Sector.Index + 1 + Sector.Endless}: {Sector.Current.Name}  ·  {(int)(Save.playSeconds / 60)} min jogados" : "Cave fundo. Fique mais forte. Parta o núcleo.";
        Write(new Rect(0, H * 0.22f + 90, W, 30), line, center, Soft);
        if (Button(W / 2 - 130, H * 0.62f + 66, 260, 40, "Opções")) OpenSettings();
        QuitButton(H * 0.62f + 114);
        if (!Button(W / 2 - 130, H * 0.62f, 260, 56, won ? "CONTINUAR" : Save.playSeconds > 0 ? "CONTINUAR ESCAVANDO" : "JOGAR")) return;
        title = won = false;
        Lock(true);
    }

    // No editor quem encerra é o botão Play.
    void QuitButton(float y)
    {
        if (!Application.isEditor && Button(W / 2 - 130, y, 260, 40, "Sair do jogo")) Application.Quit();
    }

    int page; // 0 menu, 1 controles, 2 conquistas, 3 mouse e câmera

    static string K(Controls.Act act) => Controls.Name(act);

    void HelpScreen()
    {
        string[] lines =
        {
            $"{K(Controls.Act.Forward)} {K(Controls.Act.Left)} {K(Controls.Act.Back)} {K(Controls.Act.Right)} andar · {K(Controls.Act.Sprint)} correr · {K(Controls.Act.Jump)} pular (duas vezes)",
            $"{K(Controls.Act.Slide)} deslizar · {K(Controls.Act.Dash)} dash · corra junto à parede",
            $"{K(Controls.Act.Fire)} atirar · {K(Controls.Act.Hook)} gancho",
            $"{K(Controls.Act.Swap)} trocar arma · {K(Controls.Act.Bomb)} carga sísmica · {K(Controls.Act.Scan)} scanner · {K(Controls.Act.Kit)} kit",
            $"{K(Controls.Act.Drill)} broca · {K(Controls.Act.Turret)} torre · {K(Controls.Act.Generator)} gerador · {K(Controls.Act.Refinery)} refino · {K(Controls.Act.Belt)} esteira",
            $"{K(Controls.Act.Excavator)} escava · {K(Controls.Act.Extractor)} extrai · {K(Controls.Act.Foundry)} fundição · {K(Controls.Act.Borer)} tatu",
            $"{K(Controls.Act.NextPart)} escolhe peça · {K(Controls.Act.PlacePart)} instala · {K(Controls.Act.Improve)} melhora · {K(Controls.Act.Recall)} recolhe",
            $"{K(Controls.Act.Boss)} boss · {K(Controls.Act.Surface)} topo · {K(Controls.Act.Upgrades)} upgrades · {K(Controls.Act.Tree)} árvore",
        };
        Window(620, 400, "CONTROLES", out float x, out float y);
        for (int i = 0; i < lines.Length; i++) Write(new Rect(x + 10, y + 58 + i * 33, 600, 26), lines[i], center, Color.white);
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

    // Média suave; se ficar baixa por muito tempo jogando, avisa uma vez onde ajustar.
    float fps = 60, slowFor;
    bool warned;

    void MeasureFps()
    {
        float dt = Time.unscaledDeltaTime;
        if (dt <= 0) return;
        fps = Mathf.Lerp(fps, 1 / dt, Mathf.Clamp01(dt * 2));
        slowFor = !MenuOpen && fps < 28 ? slowFor + dt : 0;
        if (warned || slowFor < 8 || GraphicsLevel.Current == GraphicsLevel.Low) return;
        warned = true;
        Banner("FPS BAIXO: Esc → Opções → Gráficos");
    }

    void PauseScreen()
    {
        if (page == 1) { HelpScreen(); return; }
        if (page == 2) { FeatScreen(); return; }
        Window(380, 490, "PAUSA", out float x, out float y);
        if (Button(x + 40, y + 62, 300, 44, "Continuar")) SetPaused(false);
        if (Button(x + 40, y + 118, 300, 44, "Opções")) OpenSettings();
        if (Button(x + 40, y + 174, 300, 44, "Controles")) page = 1;
        if (Button(x + 40, y + 230, 300, 44, "Conquistas")) page = 2;
        Write(new Rect(x + 40, y + 284, 300, 22), $"{fps:0} quadros por segundo", center, fps < 30 ? Accent : Soft);
        Write(new Rect(x + 20, y + 312, 340, 18), Missing, tiny, Color.white);
        Write(new Rect(x + 20, y + 336, 340, 18), $"Máquinas ×{Progression.Machines * Progression.Overclock:0.00}  (overclock {Progression.Overclock:0.00})", tiny, Soft);
        Write(new Rect(x + 20, y + 354, 340, 18), Progression.MachineBreakdown, tiny, Soft);
        Write(new Rect(x + 20, y + 372, 340, 18), $"Mineração ×{Progression.Mining:0.00}", tiny, Soft);
        if (!Button(x + 40, y + 402, 300, 44, "Voltar ao título")) return;
        SetPaused(false);
        title = true;
        Lock(false);
        Persist();
    }

    void ModuleScreen()
    {
        if (offer == null) offer = Modules.Offer();
        Window(620, 390, "GUARDIÃO DERROTADO", out float x, out float y);
        Write(new Rect(x + 30, y + 50, 560, 22), $"Laser +{Progression.GiftLaser} níveis  ·  mineração +15%  ·  máquinas +25%", center, Accent);
        Write(new Rect(x + 30, y + 74, 560, 22), Save.bossTier <= 3 ? "Protótipos novos no Tab. Escolha um módulo:" : "Agora escolha um módulo permanente:", center, Soft);
        int chosen = -1;
        for (int i = 0; i < offer.Count; i++)
            if (Button(x + 30, y + 110 + i * 74, 560, 62, Modules.Names[offer[i]])) chosen = offer[i];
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
        if (!Settings.S.popups) popups.Clear();
        for (int i = popups.Count - 1; i >= 0; i--)
        {
            var popup = popups[i];
            float age = Time.time - popup.born;
            if (age > 0.8f) { popups.RemoveAt(i); continue; }
            var point = view.WorldToViewportPoint(popup.position + Vector3.up * age * 1.3f);
            if (point.z <= 0) continue;
            var color = popup.color;
            color.a = 1 - age / 0.8f;
            Write(new Rect(point.x * W - 60, (1 - point.y) * H, 120, 28), popup.text, big, color);
        }
        if (!menu) Signs(view);
        if (scanTimer <= 0) return;
        foreach (var (position, type) in scan)
        {
            var screen = view.WorldToViewportPoint(position);
            if (screen.z <= 0) continue;
            var color = type.Color.maxColorComponent < 0.2f ? Color.gray : type.Color;
            Write(new Rect(screen.x * W - 12, (1 - screen.y) * H - 12, 80, 24), type.Gas ? "! gás" : "◆", text, color);
        }
    }

    static string Short(long value) => value >= 1000000 ? $"{value / 1000000f:0.#} mi" : value >= 1000 ? $"{value / 1000f:0.#} mil" : value.ToString();

    static string Crosshair => Settings.S.crosshair == 0 ? "+" : Settings.S.crosshair == 1 ? "·" : Settings.S.crosshair == 2 ? "○" : "";
    static Color CrossColor => Settings.S.crossColor == 1 ? new Color(0.3f, 1f, 0.4f) : Settings.S.crossColor == 2 ? new Color(1f, 0.9f, 0.2f) : Settings.S.crossColor == 3 ? new Color(0.2f, 0.95f, 1f) : Color.white;

    static readonly string[] RateNames = { "minério", "carvão", "cobre", "liga" };
    readonly int[] shownRates = new int[4];
    string ratesText = "";

    // Só monta o texto de novo quando algum número muda, para não gerar lixo a cada quadro.
    string Rates()
    {
        bool changed = false;
        for (int kind = 0; kind < 4; kind++)
        {
            int value = Meter.PerMinute(kind);
            changed |= value != shownRates[kind];
            shownRates[kind] = value;
        }
        if (!changed) return ratesText;
        ratesText = "";
        for (int kind = 0; kind < 4; kind++)
            if (shownRates[kind] != 0) ratesText += $"{(shownRates[kind] > 0 ? "+" : "")}{shownRates[kind]} {RateNames[kind]}  ";
        return ratesText;
    }

    void Status()
    {
        // Vida e recursos. A barra clara atrás mostra quanto acabou de ser perdido.
        float life = Player.Health / Player.MaxHealth;
        // OnGUI roda várias vezes por quadro: só anima na passada de desenho.
        if (Event.current.type == EventType.Repaint)
            ghost = ghost < life ? life : Mathf.MoveTowards(ghost, life, Time.deltaTime * 0.25f);
        if (Save.ore > shownOre) orePunch = Time.time + 0.18f;
        shownOre = Save.ore;
        float punch = Mathf.Max(0, orePunch - Time.time) * 40;
        Box(new Rect(16, 16, 250, 108), Panel);
        Icon("vida", new Rect(24, 22, 24, 24));
        Write(new Rect(54, 22, 204, 24), $"{Mathf.CeilToInt(Player.Health)} / {Player.MaxHealth}", text, Color.white);
        Bar(new Rect(28, 48, 226, 14), ghost, new Color(1f, 0.8f, 0.75f));
        Box(new Rect(30, 50, 222 * Mathf.Clamp01(life), 10), new Color(0.9f, 0.25f, 0.3f));
        Icon("minerio", new Rect(26 - punch / 2, 68 - punch / 2, 24 + punch, 24 + punch));
        Write(new Rect(56, 69, 200, 24), $"{Save.ore}", text, Accent);
        Icon("carvao", new Rect(26, 96, 22, 22));
        Write(new Rect(52, 98, 70, 22), $"{Save.coal}", small, Soft);
        Icon("cobre", new Rect(106, 96, 22, 22));
        Write(new Rect(132, 98, 60, 22), $"{Save.copper}", small, Soft);
        Icon("liga", new Rect(186, 96, 22, 22));
        Write(new Rect(212, 98, 50, 22), $"{Save.alloy}", small, Soft);

        bool full = !Settings.S.minimalHud;
        string rates = Rates();
        if (full)
        {
        Box(new Rect(16, 132, 250, 50), Panel);
        Write(new Rect(28, 136, 230, 22), "CONTRATO", small, Accent);
        Write(new Rect(28, 156, 230, 22), ContractText, small, Color.white);

        if (rates.Length > 0)
        {
            Box(new Rect(16, 188, 250, 50), Panel);
            Write(new Rect(28, 192, 230, 22), "AUTOMAÇÃO · último minuto", small, Accent);
            Write(new Rect(28, 212, 230, 22), rates, small, Color.white);
        }
        // Próximo marco: a barra que dá vontade de instalar mais uma máquina.
        if (Save.autoOre > 0)
        {
            int reached = Progression.Milestones;
            Box(new Rect(16, 244, 250, 46), Panel);
            bool done = reached >= Progression.MilestoneCount;
            Write(new Rect(28, 247, 230, 20), done ? "PRODUÇÃO: todos os marcos" : $"MARCO {reached + 1}: {Short(Save.autoOre)}/{Short(Progression.Target(reached))} · +10%", tiny, Accent);
            if (!done) Bar(new Rect(28, 272, 226, 9), Save.autoOre / (float)Progression.Target(reached), new Color(0.3f, 0.9f, 0.5f));
        }
        }
        if (vault.Hint.Length > 0) Write(new Rect(16, rates.Length > 0 ? 244 : 188, 420, 22), vault.Hint, small, Soft);

        // Setor, profundidade e combo.
        int depth = Mathf.Max(0, Mathf.RoundToInt(-Player.transform.position.y));
        Box(new Rect(W - 236, 16, 220, 82), Panel);
        Write(new Rect(W - 224, 22, 200, 24), $"{Sector.Current.Name}  ·  {depth} m", text, Color.white);
        Bar(new Rect(W - 224, 50, 196, 10), depth / (float)World.Depth, Soft);
        Write(new Rect(W - 224, 68, 200, 24), combo > 1 ? $"COMBO {combo}   x{Multiplier:0.0}" : "Sem combo", text, combo > 1 ? Accent : Soft);
        if (combo > 1) Bar(new Rect(W - 236, 100, 220, 8), comboTimer / 2.5f, Accent);
        if (full)
        {
        Box(new Rect(16, 292, 252, 78), Panel);
        int stage = Game.I.DigStage, goals = Game.I.TargetsReached;
        int dug = World.Total > 0 ? World.Dug * 100 / World.Total : 0;
        Write(new Rect(28, 297, 240, 20), stage < DigStages.Length ? $"ESCAVADO {dug}%  ·  prêmio aos {DigStages[stage]}%" : $"ESCAVADO {dug}%  ·  prêmios colhidos", tiny, Accent);
        Write(new Rect(28, 317, 240, 20), goals < Targets.Length ? $"META {Short((int)Targets[goals])}: {(int)(Game.I.TargetProgress * 100)}%" : "TODAS AS METAS BATIDAS", tiny, Color.white);
        Write(new Rect(28, 337, 240, 20), Save.bag >= Game.I.BagCapacity ? "SACOLA CHEIA: venda na Loja" : $"Sacola {Save.bag}/{Game.I.BagCapacity}", tiny, Save.bag >= Game.I.BagCapacity ? Accent : Soft);
        int skills = SkillTree.Affordable;
        Write(new Rect(16, 384, 260, 20), skills > 0 ? $"{K(Controls.Act.Tree)}  ·  Árvore: {skills} para comprar" : $"{K(Controls.Act.Tree)}  ·  Árvore de habilidades", tiny, skills > 0 ? Accent : Soft);
        Write(new Rect(16, 406, 420, 20), $"{K(Controls.Act.PlacePart)}  ·  {Factory.Names[Game.I.Part]} ({Factory.Costs[Game.I.Part]} min. + {Factory.Copper[Game.I.Part]} cobre)  ·  {K(Controls.Act.NextPart)} troca", tiny, Soft);
        Write(new Rect(16, 424, 420, 20), Factory.Hints[Game.I.Part], tiny, Soft);
        }
        if (Player.MaxFuel > 0) Bar(new Rect(16, 374, 252, 6), Player.Fuel / Player.MaxFuel, new Color(0.3f, 0.8f, 1f));
        if (World.Resonance > 1) Write(new Rect(W - 224, 112, 200, 20), $"Ressonância {World.Resonance}/{World.Goal}  ·  {World.Resonating.Name}", tiny, World.Resonating.Color);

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
            Write(new Rect(W / 2 - 200, 14, 400, 24), BossReady ? $"Aperte {K(Controls.Act.Boss)} para invocar o boss" : $"{Sector.Current.Ore}  {have}/{Sector.Current.Quota}", center, BossReady ? Accent : Color.white);
            Bar(new Rect(W / 2 - 188, 42, 376, 9), have / (float)Sector.Current.Quota, Accent);
            Bar(new Rect(W / 2 - 188, 56, 376, 9), Charge, new Color(0.8f, 0.2f, 0.9f));
            int need = Sector.Current.Alloy;
            if (need > 0)
            {
                Box(new Rect(W / 2 - 200, 76, 400, 22), Panel);
                Write(new Rect(W / 2 - 200, 77, 400, 20), $"Ligas {Mathf.Min(Save.alloy, need)}/{need}" + (Save.alloy < need ? $"  ·  Fundição: tecla {K(Controls.Act.Foundry)}" : ""), tiny, Save.alloy < need ? Color.white : Accent);
            }
            float row = need > 0 ? 102 : 76;
            string heart = Save.heart ? "Coração da jazida colhido" : World.AnchorsLeft > 0
                ? $"Âncoras do selo {World.Anchors - World.AnchorsLeft}/{World.Anchors}"
                : $"Minere o coração {World.CoreProgress}/{World.CoreNeeded}";
            var next = World.HeartTarget(Player.transform.position);
            if (next != null)
            {
                // Distância e profundidade guiam a escavação; o scanner mostra o ponto exato de perto.
                var away = next.Value - Player.transform.position;
                heart += $"  ·  a {Mathf.RoundToInt(away.magnitude)} m, fundo {Mathf.RoundToInt(-next.Value.y)}";
            }
            Box(new Rect(W / 2 - 200, row, 400, 22), Panel);
            Write(new Rect(W / 2 - 200, row + 1, 400, 20), heart, tiny, Save.heart ? Accent : Color.white);
        }
        var orb = Anomaly.Current;
        if (orb || Anomaly.Furious)
        {
            string note;
            if (orb)
            {
                var local = Player.transform.InverseTransformPoint(orb.transform.position);
                string where = Mathf.Abs(local.z) >= Mathf.Abs(local.x) ? (local.z >= 0 ? "à frente" : "atrás") : local.x > 0 ? "à direita" : "à esquerda";
                note = $"{orb.Name} {where}  ·  {Mathf.CeilToInt(orb.Left)} s";
            }
            else note = $"FÚRIA  ·  {Mathf.CeilToInt(Anomaly.furyUntil - Time.time)} s";
            Box(new Rect(W / 2 - 200, H * 0.68f, 400, 26), Panel);
            Write(new Rect(W / 2 - 200, H * 0.68f + 3, 400, 22), note, center, orb ? orb.Tint : new Color(1f, 0.3f, 0.2f));
        }
        if (Time.time < bannerTime)
        {
            // Entra deslizando de cima e sai esmaecendo.
            float left = bannerTime - Time.time, enter = Mathf.Clamp01((2.5f - left) * 5);
            float y = H * 0.22f - (1 - enter) * (1 - enter) * 40, alpha = Mathf.Min(enter, Mathf.Clamp01(left * 3));
            Box(new Rect(W / 2 - 280, y, 560, 48), new Color(Panel.r, Panel.g, Panel.b, Panel.a * alpha));
            Box(new Rect(W / 2 - 280 * enter, y + 45, 560 * enter, 3), new Color(Accent.r, Accent.g, Accent.b, alpha));
            Write(new Rect(W / 2 - 280, y + 7, 560, 34), banner, big, new Color(Accent.r, Accent.g, Accent.b, alpha));
        }

        if (Settings.S.tips && tip >= 0 && Time.time < tipTime)
        {
            Box(new Rect(W / 2 - 320, H - 122, 640, 34), Panel);
            Write(new Rect(W / 2 - 320, H - 122, 640, 34), TipTexts[tip], center, Color.white);
        }

        // Mira, alvo e calor.
        bool hit = Time.time < hitTime;
        float pop = Mathf.Max(0, hitTime - Time.time) * 90;
        Write(new Rect(W / 2 - 20 - pop, H / 2 - 20 - pop, 40 + pop * 2, 40 + pop * 2), hit ? "✕" : Crosshair, big, hit ? Color.red : CrossColor);
        Write(new Rect(W / 2 + 22, H / 2 - 12, 240, 24), Player.Target, small, Soft);
        if (Player.Heat > 0.01f) Bar(new Rect(W / 2 - 80, H / 2 + 34, 160, 10), Player.Heat, Player.Overheated ? Color.red : Accent);

        var nearby = NearestMachine(false);
        if (nearby && nearby.Data.level >= Machine.MaxLevel) nearby = null;

        // Barra de ferramentas: ícone, tecla e custo ou recarga.
        string[] art = { "perfuratriz", "torre", "gerador", "refinaria", "esteira", "escavadeira", "extrator", "fundicao", "tatu", "carga", "scanner", "kit", "arma" };
        string[] keys =
        {
            K(Controls.Act.Drill), K(Controls.Act.Turret), K(Controls.Act.Generator), K(Controls.Act.Refinery), K(Controls.Act.Belt), K(Controls.Act.Excavator),
            K(Controls.Act.Extractor), K(Controls.Act.Foundry), K(Controls.Act.Borer), K(Controls.Act.Bomb), K(Controls.Act.Scan), K(Controls.Act.Kit), K(Controls.Act.Swap),
        };
        string[] notes =
        {
            "120 + 10 carvão", "200 + 10 cobre", "150 + 20 carvão", "300 + 15 cobre", "10", "900 + 40 cobre", "500 + 30 carvão", "600 + 30 cobre", "1400 + 50 cobre",
            bombCooldown > 0 ? $"{bombCooldown:0} s" : "pronta", scanCooldown > 0 ? $"{scanCooldown:0} s" : "pronto",
            "40 + 3 carvão", Save.bossTier > 0 ? (Player.Cannon ? "canhão" : "laser") : "1º guardião",
        };
        bool[] ready =
        {
            Save.ore >= 120 && Save.coal >= 10, Save.ore >= 200 && Save.copper >= 10, Save.ore >= 150 && Save.coal >= 20,
            Save.ore >= 300 && Save.copper >= 15, Save.ore >= 10,
            Save.ore >= 900 && Save.copper >= 40, Save.ore >= 500 && Save.coal >= 30, Save.ore >= 600 && Save.copper >= 30, Save.ore >= 1400 && Save.copper >= 50, bombCooldown <= 0, scanCooldown <= 0,
            Save.ore >= 40 && Save.coal >= 3, Save.bossTier > 0,
        };
        float step = Mathf.Min(112, (W - 16) / art.Length);
        float x = W / 2 - art.Length * step / 2;
        for (int i = 0; i < art.Length; i++)
        {
            float left = x + i * step;
            Box(new Rect(left, H - 62, step - 6, 52), Panel);
            if (ready[i]) Box(new Rect(left, H - 62, step - 6, 2), Accent);
            Icon(art[i], new Rect(left + (step - 6) / 2 - 17, H - 60, 34, 34), ready[i] ? 1 : 0.35f);
            Write(new Rect(left + 5, H - 60, 70, 20), keys[i], small, Color.white);
            Write(new Rect(left, H - 28, step - 6, 18), notes[i], tiny, ready[i] ? Color.white : Soft);
        }
        if (full) Write(new Rect(16, H - 86, 600, 22), nearby ? $"{K(Controls.Act.Improve)} melhorar ({Machine.UpgradeCost(nearby.Data.level)} + 5 cobre) · {K(Controls.Act.Recall)} recolher" : $"{K(Controls.Act.Upgrades)} upgrades · Esc pausa · {K(Controls.Act.Recall)} recolher · {K(Controls.Act.Surface)} topo", small, Soft);
    }

    float wipeArmed;

    bool lab; // o Laboratório é uma segunda página da tela de upgrades

    bool protos; // terceira página: os protótipos

    void ProtoScreen()
    {
        Window(620, 570, "PROTÓTIPOS", out float x, out float y);
        Write(new Rect(x + 30, y + 50, 560, 22), $"Minério {Save.ore}  ·  ligas {Save.alloy}", center, Accent);
        for (int i = 0; i < Prototypes.Count; i++)
        {
            GUI.enabled = Prototypes.CanBuy(i);
            if (Button(x + 20, y + 80 + i * 62, 580, 56, $"{Prototypes.Names[i]}  ·  {Prototypes.Price(i)}\n{Prototypes.Effects[i]}") && Prototypes.Buy(i))
            {
                Sound.Sting();
                Persist();
            }
        }
        GUI.enabled = true;
        if (Button(x + 180, y + 522, 260, 40, "Voltar")) protos = false;
    }

    void LabScreen()
    {
        Window(620, 540, "LABORATÓRIO", out float x, out float y);
        Write(new Rect(x + 20, y + 52, 580, 24), $"{Save.ore} minério · {Save.coal} carvão · {Save.copper} cobre · {Save.alloy} ligas", center, Accent);
        for (int i = 0; i < Research.Count; i++)
        {
            int level = Research.Level(i);
            string price = level >= Research.Max(i) ? "COMPLETA" : Research.Cost(i);
            GUI.enabled = Research.CanBuy(i);
            if (Button(x + 20, y + 84 + i * 64, 580, 56, $"{Research.Names[i]} {level}/{Research.Max(i)}  ·  {price}\n{Research.Effects[i]}") && Research.Buy(i))
            {
                Sound.Sting();
                Persist();
            }
        }
        GUI.enabled = true;
        if (Button(x + 180, y + 480, 260, 40, "Voltar")) lab = false;
    }

    // Nomes dos distritos sobre os portões e o convite para entrar no balcão.
    void Signs(Camera view)
    {
        var p = Player.transform.position;
        if (p.y < -1) return;
        for (int i = 0; i < Districts.Names.Length; i++)
        {
            var point = view.WorldToViewportPoint(Districts.Station(i) + Vector3.up * 5);
            if (point.z > 0) Write(new Rect(point.x * W - 90, (1 - point.y) * H, 180, 24), Districts.Names[i], center, Districts.Colors[i]);
        }
        int pad = Works.Under(p);
        if (pad >= 0)
        {
            bool done = Works.Level(pad) >= Works.Max;
            string line = done ? $"{Districts.Names[pad]}: todas as obras prontas" : $"OBRA {Works.Level(pad) + 1}/{Works.Max}  ·  {Works.Effects[pad]}";
            Write(new Rect(W / 2 - 250, H * 0.62f, 500, 30), line, big, Districts.Colors[pad]);
            if (!done) Write(new Rect(W / 2 - 250, H * 0.62f + 32, 500, 22), $"{Save.worksPaid[pad]} / {Works.Cost(pad)} minério  ·  fique na plataforma", center, Color.white);
        }
        int near = Districts.Near(p);
        if (near >= 0) Write(new Rect(W / 2 - 250, H * 0.62f, 500, 30), $"{K(Controls.Act.Scan)}  ·  {Districts.Names[near]}: {Districts.Hints[near]}", big, Districts.Colors[near]);
    }

    void UpgradeScreen()
    {
        if (lab) { LabScreen(); return; }
        if (protos) { ProtoScreen(); return; }
        Window(520, 618, station == Districts.Shop ? "LOJA  ·  -15%" : station == Districts.Workshop ? "OFICINA  ·  -15%" : "UPGRADES", out float x, out float y);
        int[] levels = { Save.laser, Save.radius, Save.mobility, Save.drones, Save.health };
        Write(new Rect(x + 30, y + 52, 460, 24), $"Minério disponível: {Save.ore}", center, Accent);
        for (int i = 0; i < Names.Length; i++)
        {
            int cost = Mathf.RoundToInt(Price(i, i == 0 ? Progression.LaserPriceLevel : levels[i]) * Off(Districts.Shop) * SkillTree.Discount);
            bool maxed = levels[i] >= Caps[i];
            GUI.enabled = !maxed && Save.ore >= cost;
            string price = maxed ? "MÁXIMO" : cost.ToString();
            if (Button(x + 30, y + 86 + i * 50, 460, 46, $"{Names[i]}  nv {levels[i]}  ·  {price}\n{Hints[i]}")) Buy(i, cost);
        }
        bool full = Save.calib >= Progression.CalibMax;
        int calibration = Mathf.RoundToInt(Progression.Cost * Off(Districts.Workshop) * SkillTree.Calibration);
        GUI.enabled = !full && Save.ore >= calibration;
        if (Button(x + 30, y + 336, 460, 46, $"Calibrar a broca para {Sector.Current.Name}  {Save.calib}/{Progression.CalibMax}  ·  {(full ? "MÁXIMO" : calibration.ToString())}\nVocê e as máquinas mineram 35% mais forte"))
        {
            Save.ore -= calibration;
            Save.calib++;
            Sound.Sting();
            Persist();
        }
        int level = Save.overclock, alloy = 5 * (level + 1);
        GUI.enabled = level < 10 && Save.alloy >= alloy;
        if (Button(x + 30, y + 386, 460, 46, $"Overclock das máquinas  nv {level}  ·  {(level < 10 ? alloy + " ligas" : "MÁXIMO")}\nTodas trabalham 15% mais rápido"))
        {
            Save.alloy -= alloy;
            Save.overclock++;
            Persist();
        }
        GUI.enabled = true;
        string times = $"Tempo de jogo: {(int)(Save.playSeconds / 60)} min";
        for (int i = 0; i < Save.sectorMinutes.Count; i++) times += $"   S{i + 1}: {Save.sectorMinutes[i]:0}";
        Write(new Rect(x + 30, y + 442, 460, 24), times, center, Soft);
        Write(new Rect(x + 30, y + 460, 460, 18), $"Relíquias {Relics.Found}/{Relics.Total}  ·  dano +{Relics.Count(0) * 10}%  ·  valor +{Relics.Count(1) * 10}%  ·  calor -{Relics.Count(2) * 8}%", tiny, Accent);
        if (Button(x + 30, y + 478, 148, 46, "Laboratório")) lab = true;
        int ready = Prototypes.Affordable;
        if (Button(x + 186, y + 478, 148, 46, ready > 0 ? $"Protótipos ({ready}!)" : "Protótipos")) protos = true;
        GUI.enabled = Boss == null;
        if (Button(x + 342, y + 478, 148, 46, "Nova escavação"))
        {
            menu = false;
            Lock(true);
            NewMine();
        }
        GUI.enabled = true;
        // Dois cliques: um só, sem querer, apagaria horas de jogo.
        bool armed = Time.unscaledTime < wipeArmed;
        if (Button(x + 80, y + 550, 360, 36, armed ? "Clique de novo para apagar TUDO" : "Apagar save"))
        {
            if (armed) Wipe();
            wipeArmed = armed ? 0 : Time.unscaledTime + 3;
        }
    }

    void Wipe()
    {
        System.IO.File.Delete(SavePath);
        System.IO.File.Delete(SavePath + ".bak");
        Rebuild(new SaveData());
    }
}
