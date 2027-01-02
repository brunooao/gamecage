using System;
using UnityEngine;

// Menu de opções em abas. Tudo vale na hora e é salvo ao sair.
public partial class Game
{
    static readonly string[] Tabs = { "Tela", "Gráficos", "Imagem", "Áudio", "Controles", "Controle", "Interface", "Jogo", "Avançado" };
    int tab;
    bool remapping;
    int capturing = -1; // ação esperando uma tecla nova
    string help = "";
    float rowX, rowY, revertAt;
    (int mode, int width, int height, int hz) previous;

    static readonly string[] WindowModes = { "Janela sem bordas", "Tela cheia exclusiva", "Janela" };
    static readonly string[] AaModes = { "Desligado", "FXAA", "FXAA + MSAA 2x", "FXAA + MSAA 4x", "FXAA + MSAA 8x" };
    static readonly string[] ShadowModes = { "Desligadas", "Baixas", "Médias", "Altas" };
    static readonly string[] Levels = { "Baixas", "Médias", "Altas", "Ultra" };
    static readonly string[] Distances = { "Curta", "Média", "Longa" };
    static readonly string[] Amounts = { "Poucas", "Médias", "Muitas" };
    static readonly string[] Blindness = { "Desligado", "Protanopia", "Deuteranopia", "Tritanopia" };
    static readonly string[] Dynamics = { "Padrão", "Fones", "TV", "Noturno" };
    static readonly string[] Crosshairs = { "Cruz", "Ponto", "Círculo", "Nenhuma" };
    static readonly string[] CrossColors = { "Branca", "Verde", "Amarela", "Ciano" };
    static readonly string[] Sizes = { "Pequenas", "Médias", "Grandes" };

    void OpenSettings()
    {
        page = 4;
        remapping = false;
        capturing = -1;
    }

    void CloseSettings()
    {
        page = 0;
        capturing = -1;
        if (revertAt > 0) Revert();
        Settings.Save();
    }

    // Chamado no Update: as teclas só podem ser lidas lá.
    bool SettingsInput()
    {
        if (revertAt > 0 && Time.unscaledTime >= revertAt) Revert();
        if (page != 4) return false;
        if (capturing >= 0)
        {
            if (Controls.Pause || Pad.Down(Pad.Btn.Start)) capturing = -1;
            else
            {
                int code = Controls.AnyPressed();
                if (code >= 0) { Controls.Rebind((Controls.Act)capturing, code); capturing = -1; Settings.Save(); }
            }
            return true;
        }
        if (!Controls.Pause && !Pad.Down(Pad.Btn.Start) && !Pad.Down(Pad.Btn.B)) return false;
        Pad.Consume(Pad.Btn.B);
        if (remapping) remapping = false;
        else CloseSettings();
        return true;
    }

    void Row(string label, string hint, bool video)
    {
        var mouse = Pointer;
        if (mouse.x >= rowX && mouse.x < rowX + 640 && mouse.y >= rowY && mouse.y < rowY + 36) help = hint;
    }

    bool Option(string label, string value, string hint)
    {
        Row(label, hint, false);
        bool clicked = Button(rowX, rowY, 640, 34, $"{label}: {value}");
        rowY += 37;
        return clicked;
    }

    void Toggle(string label, ref bool value, string hint)
    {
        if (Option(label, value ? "Ligado" : "Desligado", hint)) value = !value;
    }

    void Cycle(string label, ref int value, string[] names, string hint)
    {
        if (Option(label, names[Mathf.Clamp(value, 0, names.Length - 1)], hint)) value = (value + 1) % names.Length;
    }

    void Slider(string label, ref float value, float min, float max, string shown, string hint)
    {
        Row(label, hint, false);
        Write(new Rect(rowX, rowY + 6, 300, 24), $"{label}: {shown}", text, Soft);
        value = GUI.HorizontalSlider(new Rect(rowX + 310, rowY + 12, 320, 20), value, min, max);
        // No controle, o direcional ajusta a barra que está sob o ponteiro.
        if (Pad.Active && Event.current.type == EventType.Repaint && Inside(new Rect(rowX, rowY, 640, 36), cursor))
        {
            int step = (Pad.Down(Pad.Btn.Right) ? 1 : 0) - (Pad.Down(Pad.Btn.Left) ? 1 : 0);
            if (step != 0) value = Mathf.Clamp(value + step * (max - min) / 20, min, max);
        }
        rowY += 37;
    }

    void Percent(string label, ref float value, float min, float max, string hint) =>
        Slider(label, ref value, min, max, $"{value * 100:0}%", hint);

    static T Next<T>(System.Collections.Generic.List<T> list, T current) => list[(list.IndexOf(current) + 1) % list.Count];

    void SettingsScreen()
    {
        var s = Settings.S;
        Window(900, 660, remapping ? "TECLAS" : "OPÇÕES", out float x, out float y);
        help = "";
        if (remapping) { KeyList(x, y); return; }
        for (int i = 0; i < Tabs.Length; i++)
            if (Button(x + 20, y + 62 + i * 46, 180, 40, tab == i ? $"> {Tabs[i]}" : Tabs[i])) tab = i;
        rowX = x + 230;
        rowY = y + 62;
        if (tab == 0) DisplayTab(s);
        else if (tab == 1) GraphicsTab(s);
        else if (tab == 2) ImageTab(s);
        else if (tab == 3) AudioTab(s);
        else if (tab == 4) ControlsTab(s);
        else if (tab == 5) PadTab(s);
        else if (tab == 6) InterfaceTab(s);
        else if (tab == 7) GameTab(s);
        else AdvancedTab(s);
        VramBar(s, x + 20, y + 486);
        Write(new Rect(x + 20, y + 572, 860, 22), help, center, Soft);
        if (Button(x + 320, y + 606, 260, 40, "Voltar")) CloseSettings();
        if (revertAt > 0)
        {
            Box(new Rect(x + 150, y + 250, 600, 130), Solid);
            Write(new Rect(x + 150, y + 262, 600, 30), $"Manter esta tela? Voltando em {Mathf.CeilToInt(revertAt - Time.unscaledTime)} s", center, Color.white);
            if (Button(x + 190, y + 310, 240, 44, "Manter")) revertAt = 0;
            if (Button(x + 470, y + 310, 240, 44, "Desfazer")) Revert();
        }
    }

    // Uma tela que o monitor não aceita volta sozinha.
    void Change(Action change)
    {
        var s = Settings.S;
        if (revertAt <= 0) previous = (s.windowMode, s.width, s.height, s.hz);
        change();
        Settings.ApplyDisplay();
        revertAt = Time.unscaledTime + 10;
    }

    void Revert()
    {
        var s = Settings.S;
        (s.windowMode, s.width, s.height, s.hz) = previous;
        revertAt = 0;
        Settings.ApplyDisplay();
    }

    void DisplayTab(SettingsData s)
    {
        if (Option("Modo", WindowModes[s.windowMode], "Sem bordas troca de janela mais rápido; exclusiva pode ter menos atraso."))
            Change(() => s.windowMode = (s.windowMode + 1) % WindowModes.Length);
        if (Option("Resolução", s.width == 0 ? "do monitor" : $"{s.width} x {s.height}", "Resolução da tela. Para ganhar desempenho, prefira a escala em Gráficos."))
            Change(() =>
            {
                var size = Next(Settings.Resolutions(), new Vector2Int(s.width, s.height));
                (s.width, s.height) = (size.x, size.y);
            });
        if (Option("Taxa de atualização", s.hz == 0 ? "atual" : $"{s.hz} Hz", "Frequência do monitor. Vale na tela cheia exclusiva."))
            Change(() => s.hz = Next(Settings.Rates(), s.hz));
        if (Option("Monitor", $"{s.monitor + 1}", "Em qual monitor o jogo abre."))
            Settings.MoveToMonitor((s.monitor + 1) % Settings.Monitors());
        bool sync = s.vsync;
        Toggle("V-Sync", ref s.vsync, "Evita rasgos na imagem. Desligue se usar G-Sync ou FreeSync.");
        int cap = s.fpsCap, menuCap = s.menuCap;
        if (Option("Limite de FPS", Cap(s.fpsCap), "Só funciona com o V-Sync desligado. Menos quadros, menos calor."))
            s.fpsCap = NextCap(s.fpsCap);
        if (Option("Limite de FPS nos menus", Cap(s.menuCap), "Economiza energia em telas paradas.")) s.menuCap = NextCap(s.menuCap);
        Toggle("Mostrar FPS", ref s.showFps, "Contador no canto da tela.");
        if (sync != s.vsync || cap != s.fpsCap || menuCap != s.menuCap) Settings.ApplyVideo();
    }

    static string Cap(int cap) => cap == 0 ? "sem limite" : cap.ToString();
    static readonly System.Collections.Generic.List<int> CapList = new System.Collections.Generic.List<int> { 0, 30, 60, 90, 120, 144, 165, 240 };
    static int NextCap(int cap) => Next(CapList, cap);

    void GraphicsTab(SettingsData s)
    {
        if (Option("Predefinição", s.custom ? "Personalizado" : GraphicsLevel.Names[GraphicsLevel.Current], "Ajusta tudo desta aba, V-Sync e limite de FPS de uma vez."))
            GraphicsLevel.Next();
        var before = (s.renderScale, s.aa, s.shadows, s.lamps, s.fullTextures, s.distance, s.occlusion, s.haze, s.bloom, s.lampShadows, s.particles, s.sharpness);
        float scale = s.renderScale;
        Slider("Escala de resolução", ref scale, 50, 200, $"{s.renderScale}%", "Tamanho do 3D; a interface fica nítida. Peso na GPU e na VRAM: alto.");
        s.renderScale = Mathf.RoundToInt(scale / 5) * 5;
        Percent("Nitidez", ref s.sharpness, 0, 1, "Compensa o borrado de escalas menores. Peso: quase nenhum.");
        Cycle("Serrilhado", ref s.aa, AaModes, "Suaviza bordas. FXAA é barato; MSAA pesa na GPU e na VRAM.");
        Cycle("Sombras", ref s.shadows, ShadowModes, "Peso na GPU e na CPU: alto.");
        Cycle("Lâmpadas", ref s.lamps, Levels, "Quantas luzes iluminam ao mesmo tempo. Peso na GPU: médio.");
        Toggle("Sombras das lâmpadas", ref s.lampShadows, "As quatro lâmpadas mais próximas projetam sombra. Peso na GPU: alto.");
        if (Option("Texturas", s.fullTextures ? "Completas" : "Metade", "Peso na VRAM; quase não mexe no FPS.")) s.fullTextures = !s.fullTextures;
        Cycle("Distância de visão", ref s.distance, Distances, "Até onde o cenário aparece. Peso na CPU e na GPU: médio.");
        Toggle("Oclusão de ambiente", ref s.occlusion, "Sombra de contato nas quinas. Peso na GPU: médio.");
        Toggle("Névoa iluminada", ref s.haze, "Halos de luz no ar. Peso na GPU: médio.");
        Toggle("Brilho (bloom)", ref s.bloom, "Brilho em volta de luzes fortes. Peso na GPU: baixo.");
        Cycle("Partículas", ref s.particles, Amounts, "Faíscas e estilhaços. Peso na CPU: médio.");
        var after = (s.renderScale, s.aa, s.shadows, s.lamps, s.fullTextures, s.distance, s.occlusion, s.haze, s.bloom, s.lampShadows, s.particles, s.sharpness);
        if (before.Equals(after)) return;
        s.custom = true;
        Settings.ApplyVideo();
    }

    void AdvancedTab(SettingsData s)
    {
        if (Dlss.Available) Cycle("DLSS", ref s.dlss, Dlss.Modes, "Desenha o 3D menor e reconstrói. Substitui a escala e o serrilhado.");
        else if (Option("DLSS", "indisponível", "Pede Windows, placa NVIDIA RTX e driver atualizado.")) Sound.Click();
        if (RayTracing.Available) Cycle("Ray tracing", ref s.rayTracing, RayTracing.Modes, "Sombras e oclusão por raios. Peso na GPU: alto.");
        else if (Option("Ray tracing", "indisponível", "Pede DirectX 12 e placa com ray tracing.")) Sound.Click();
        Percent("Desfoque da câmera", ref s.blurCamera, 0, 1, "Borra ao girar a visão. Zero desliga.");
        Percent("Desfoque dos objetos", ref s.blurObjects, 0, 1, "Borra o que se mexe na cena. Zero desliga.");
    }

    void VramBar(SettingsData s, float x, float y)
    {
        int width = s.width > 0 ? s.width : Display.main.systemWidth, height = s.height > 0 ? s.height : Display.main.systemHeight;
        bool dlss = Dlss.Active;
        float need = Vram.Estimate(s, width, height, dlss ? Dlss.Ratio : s.renderScale / 100f, dlss, RayTracing.Active);
        float total = Mathf.Max(1, SystemInfo.graphicsMemorySize), fill = need / total;
        Write(new Rect(x, y, 180, 20), "Memória de vídeo", small, Soft);
        Bar(new Rect(x, y + 22, 180, 16), fill, fill > 0.9f ? new Color(0.95f, 0.25f, 0.2f) : fill > 0.7f ? Accent : new Color(0.3f, 0.85f, 0.45f));
        Write(new Rect(x, y + 42, 190, 20), $"~{need:0} de {total:0} MB", small, Color.white);
        Write(new Rect(x, y + 60, 190, 20), "(estimativa)", small, Soft);
    }

    void ImageTab(SettingsData s)
    {
        Percent("Brilho", ref s.brightness, 0.6f, 1.6f, "Ajuste até ver com dificuldade o fundo da mina.");
        Percent("Gama", ref s.gamma, 0.6f, 1.6f, "Clareia ou escurece só as sombras.");
        Percent("Contraste", ref s.contrast, 0.7f, 1.4f, "Diferença entre claros e escuros.");
        Percent("Saturação", ref s.saturation, 0, 1.6f, "Intensidade das cores.");
        Cycle("Daltonismo", ref s.colorblind, Blindness, "Desloca as cores que se confundem para outras que dá para distinguir.");
        Slider("Campo de visão", ref s.fov, 60, 110, $"{s.fov:0}", "Valores maiores mostram mais e costumam enjoar menos.");
        Toggle("FOV dinâmico", ref s.speedFov, "Abre o campo de visão ao correr. Desligue se enjoar.");
        Toggle("Inclinar na parede", ref s.tilt, "A câmera inclina ao correr na parede.");
        Percent("Tremor de câmera", ref s.shake, 0, 1, "Zero desliga.");
        Toggle("Reduzir flashes", ref s.reduceFlashes, "Enfraquece clarões e pulsações. Indicado para fotossensibilidade.");
        Toggle("Granulação", ref s.grain, "Ruído fino de filme.");
        Toggle("Vinheta", ref s.vignette, "Escurece as bordas da tela.");
    }

    void AudioTab(SettingsData s)
    {
        Percent("Geral", ref s.master, 0, 1, "Volume de tudo.");
        Percent("Música", ref s.music, 0, 1, "Trilha de cada setor e das lutas.");
        Percent("Efeitos", ref s.effects, 0, 1, "Mineração, explosões e dano.");
        Percent("Ambiente", ref s.ambient, 0, 1, "Ronco da caverna.");
        Percent("Interface", ref s.interfaceSound, 0, 1, "Cliques e avisos.");
        Cycle("Dinâmica", ref s.dynamics, Dynamics, "Noturno abaixa explosões e levanta os sons baixos.");
        Toggle("Mudo em segundo plano", ref s.muteUnfocused, "Silencia ao trocar de janela.");
        AudioListener.volume = s.master;
        if (Option("Saída de som", string.IsNullOrEmpty(s.audioDevice) ? AudioOutput.Default : s.audioDevice, "Fone, caixas ou TV. Fora do padrão há um pequeno atraso."))
        {
            string next = Next(AudioOutput.Devices(), string.IsNullOrEmpty(s.audioDevice) ? AudioOutput.Default : s.audioDevice);
            s.audioDevice = next == AudioOutput.Default ? "" : next;
        }
    }

    void ControlsTab(SettingsData s)
    {
        Slider("Sensibilidade do mouse", ref s.sensitivity, 0.1f, 4, $"{s.sensitivity:0.00}", "Movimento direto, sem aceleração do jogo.");
        Percent("Suavização do mouse", ref s.smoothing, 0, 0.9f, "Zero é a mira 1:1.");
        Toggle("Inverter vertical", ref s.invertY, "Mouse para cima olha para baixo.");
        Toggle("Inverter horizontal", ref s.invertX, "Mouse para a direita olha para a esquerda.");
        Hold("Correr", ref s.toggleSprint);
        Hold("Deslizar", ref s.toggleSlide);
        Hold("Minerar e atirar", ref s.toggleFire);
        Hold("Gancho", ref s.toggleHook);
        if (Option("Teclas", "remapear", "Troque qualquer tecla ou botão do mouse.")) remapping = true;
    }

    void PadTab(SettingsData s)
    {
        Slider("Sensibilidade da câmera", ref s.padSensitivity, 0.3f, 2.5f, $"{s.padSensitivity:0.00}", "Velocidade de giro no analógico direito.");
        Percent("Zona morta", ref s.deadzone, 0.02f, 0.4f, "Aumente se a câmera andar sozinha (drift).");
        Slider("Curva de resposta", ref s.padCurve, 1, 3, $"{s.padCurve:0.0}", "1 é linear; valores maiores dão mais precisão perto do centro.");
        Toggle("Inverter vertical", ref s.padInvertY, "Analógico para cima olha para baixo.");
        Toggle("Vibração", ref s.vibration, "Tremor do controle em explosões e dano.");
        string[] map =
        {
            "Analógicos: andar e olhar  ·  clique esquerdo: correr",
            "A pular  ·  B deslizar  ·  X scanner e usar  ·  Y construir",
            "RT minerar  ·  LT gancho  ·  RB dash  ·  LB carga  ·  clique direito: kit",
            "Direcional: lados escolhem o que construir, cima árvore, baixo troca arma",
            "Select upgrades  ·  Start pausa  ·  nos menus: A clica, B volta",
        };
        for (int i = 0; i < map.Length; i++) Write(new Rect(rowX, rowY + 14 + i * 28, 640, 24), map[i], center, Soft);
    }

    void Hold(string label, ref bool toggle)
    {
        if (!Option(label, toggle ? "apertar uma vez" : "segurar", "Segurar o botão ou apertar para ligar e desligar.")) return;
        toggle = !toggle;
        Controls.Release();
    }

    void KeyList(float x, float y)
    {
        int count = Controls.Labels.Length, half = (count + 1) / 2;
        for (int i = 0; i < count; i++)
        {
            string key = capturing == i ? "aperte uma tecla..." : Controls.Name((Controls.Act)i);
            if (Button(x + 20 + (i / half) * 435, y + 58 + (i % half) * 31, 425, 29, $"{Controls.Labels[i]}: {key}")) capturing = i;
        }
        Write(new Rect(x + 20, y + 564, 860, 22), "Esc cancela. Uma tecla já usada troca de lugar com a antiga.", center, Soft);
        if (Button(x + 180, y + 606, 260, 40, "Teclas padrão")) Controls.ResetKeys();
        if (Button(x + 460, y + 606, 260, 40, "Voltar")) { remapping = false; capturing = -1; Settings.Save(); }
    }

    void InterfaceTab(SettingsData s)
    {
        Percent("Tamanho do HUD", ref s.hudScale, 0.8f, 1.25f, "Escala dos painéis e ícones durante o jogo.");
        Percent("Fundo dos painéis", ref s.hudOpacity, 0, 1, "Quanto os painéis escondem o cenário.");
        Toggle("HUD mínimo", ref s.minimalHud, "Mostra só vida, recursos, objetivo e mira.");
        Toggle("Números flutuantes", ref s.popups, "Ganhos e danos sobre os blocos.");
        Toggle("Dicas", ref s.tips, "Avisos que ensinam o jogo.");
        Cycle("Mira", ref s.crosshair, Crosshairs, "Formato da mira.");
        Cycle("Cor da mira", ref s.crossColor, CrossColors, "Escolha a que mais contrasta para você.");
        Toggle("Legendas de sons", ref s.captions, "Descreve explosões, dano e alertas em texto.");
        Cycle("Tamanho das legendas", ref s.captionSize, Sizes, "Tamanho do texto das legendas.");
        Toggle("Fundo das legendas", ref s.captionBack, "Caixa escura atrás do texto.");
    }

    void GameTab(SettingsData s)
    {
        Toggle("Pausar ao trocar de janela", ref s.pauseOnFocus, "Alt+Tab no meio de uma luta não custa uma queda.");
        Toggle("Pular a tela de título", ref s.skipTitle, "Abre o jogo direto na mina.");
        Write(new Rect(rowX, rowY + 6, 640, 22), "ESPAÇOS DE SAVE  ·  o salvamento automático usa o que está em uso", center, Accent);
        rowY += 36;
        for (int i = 0; i < Slots; i++)
        {
            bool active = i == s.slot;
            Write(new Rect(rowX, rowY + 8, 330, 22), $"{i + 1}{(active ? " (em uso)" : "")}  ·  {Describe(i)}", small, active ? Color.white : Soft);
            if (!active)
            {
                GUI.enabled = Boss == null;
                if (Button(rowX + 336, rowY, 100, 34, $"Salvar {i + 1}")) Armed($"save{i}", () => CopyTo(i));
                GUI.enabled = Boss == null && HasSave(i);
                if (Button(rowX + 440, rowY, 100, 34, $"Carregar {i + 1}")) { LoadSlot(i); CloseSettings(); }
                GUI.enabled = HasSave(i);
                if (Button(rowX + 544, rowY, 96, 34, $"Apagar {i + 1}")) Armed($"erase{i}", () => Erase(i));
                GUI.enabled = true;
            }
            rowY += 42;
        }
        if (armedAction != null && Time.unscaledTime < armedUntil)
            Write(new Rect(rowX, rowY, 640, 22), "Clique de novo para confirmar: o espaço será substituído ou apagado.", center, Accent);
        rowY += 30;
        if (Option("Restaurar opções", "padrão", "Volta todas as opções ao normal. O progresso não muda.")) Armed("reset", ResetSettings);
    }

    string armedAction;
    float armedUntil;

    // Ações que apagam coisas pedem dois cliques.
    void Armed(string name, Action action)
    {
        if (armedAction == name && Time.unscaledTime < armedUntil) { armedAction = null; action(); return; }
        armedAction = name;
        armedUntil = Time.unscaledTime + 3;
    }

    void ResetSettings()
    {
        int slot = Settings.S.slot;
        Settings.S = new SettingsData { slot = slot };
        Controls.Bind(Settings.S);
        GraphicsLevel.Apply(GraphicsLevel.Detect(SystemInfo.graphicsDeviceName, SystemInfo.graphicsMemorySize));
        Settings.ApplyDisplay();
        AudioListener.volume = Settings.S.master;
        Settings.Save();
    }
}
