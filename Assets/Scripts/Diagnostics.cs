using System.Globalization;
using System.IO;
using UnityEngine;

// Primeiro teste em hardware real: F3 mostra o painel, F4 marca "aqui cansou / deu problema".
// O ritmo (marcos e uma amostra por minuto) vai para ritmo.csv, ao lado do save.
public partial class Game
{
    const float SampleSeconds = 60;
    public const string PaceHeader = "data;slot;setor;evento;tempo_ativo_s;tempo_no_setor_s;minerio;cota;ligas;meta_ligas;carvao;cobre;maquinas;minerio_min;ligas_min;fps_medio;pior_quadro_ms\n";
    public static string PacePath => Path.Combine(Application.persistentDataPath, "ritmo.csv");

    public bool ShowDiagnostics { get; set; }
    float frameSum, frameWorst, windowTime, windowWorst, shownFps, shownMs, shownWorst, sampleLeft = SampleSeconds;
    float sampleSum, sampleWorst; // desde a última linha gravada
    int frames, sampleFrames, sampleTier = -1;

    void Diagnose()
    {
        float dt = Time.unscaledDeltaTime;
        if (dt > 0)
        {
            frames++; frameSum += dt; windowTime += dt; frameWorst = Mathf.Max(frameWorst, dt);
            if (windowTime >= 0.5f)
            {
                shownFps = frames / frameSum;
                shownMs = frameSum / frames * 1000;
                // O pior quadro fica na tela por dois intervalos, para dar tempo de ler.
                shownWorst = Mathf.Max(frameWorst, windowWorst) * 1000;
                windowWorst = frameWorst;
                frames = 0; frameSum = windowTime = frameWorst = 0;
            }
            if (!MenuOpen) { sampleFrames++; sampleSum += dt; sampleWorst = Mathf.Max(sampleWorst, dt); }
        }
        if (Controls.DiagnosticsKey) ShowDiagnostics = !ShowDiagnostics;
        if (title) return;
        if (Controls.MarkKey) { Record("marcado_pelo_jogador"); Announce("MOMENTO ANOTADO"); }
        Milestones();
        if (MenuOpen) return;
        sampleLeft -= Time.deltaTime;
        if (sampleLeft > 0) return;
        sampleLeft = SampleSeconds;
        Record("amostra");
    }

    void Milestones()
    {
        int tier = Save.bossTier;
        if (sampleTier >= 0 && tier > sampleTier) Mark("guardiao_vencido", sampleTier);
        sampleTier = tier;
        if (Save.lifetime > 0) Mark("primeiro_minerio", 0);
        if (Save.laser - Save.giftLaser + Save.radius + Save.mobility + Save.drones + Save.health > 0) Mark("primeiro_upgrade", 0);
        if (Save.machines.Count > 0) Mark("primeira_maquina", 0);
        if (Save.quotaOre >= Sector.Current.Quota) Mark("cota_completa", tier);
        if (Sector.Current.Alloy > 0 && Save.alloy >= Sector.Current.Alloy) Mark("ligas_completas", tier);
        if (Save.heart) Mark("coracao_colhido", tier);
        if (Boss != null) Mark("guardiao_invocado", tier);
    }

    // Cada marco entra uma vez só por save.
    void Mark(string what, int tier)
    {
        string key = tier + ":" + what;
        if (Save.marks.Contains(key)) return;
        Save.marks.Add(key);
        Record(what, tier);
    }

    void Record(string what, int tier = -1)
    {
        var c = CultureInfo.InvariantCulture;
        string line = string.Join(";", System.DateTime.Now.ToString("s", c), Settings.S.slot.ToString(c), ((tier < 0 ? Save.bossTier : tier) + 1).ToString(c), what,
            ((int)Save.playSeconds).ToString(c), ((int)(Save.playSeconds - Save.sectorStart)).ToString(c),
            Save.ore.ToString(c), Save.quotaOre + "/" + Sector.Current.Quota, Save.alloy.ToString(c), Sector.Current.Alloy.ToString(c),
            Save.coal.ToString(c), Save.copper.ToString(c), Machine.All.Count.ToString(c),
            Meter.PerMinute(Meter.Ore).ToString(c), Meter.PerMinute(Meter.Alloy).ToString(c),
            (sampleSum > 0 ? sampleFrames / sampleSum : 0).ToString("0", c), (sampleWorst * 1000).ToString("0", c));
        sampleFrames = 0; sampleSum = sampleWorst = 0;
        Debug.Log("[ritmo] " + line);
        // Disco cheio ou arquivo aberto no Excel não podem derrubar o jogo.
        try
        {
            if (!File.Exists(PacePath))
                File.WriteAllText(PacePath, PaceHeader);
            File.AppendAllText(PacePath, line + "\n");
        }
        catch (IOException) { }
        catch (System.UnauthorizedAccessException) { }
    }

    void DiagnosticsPanel()
    {
        if (!ShowDiagnostics) return;
        int sector = (int)(Save.playSeconds - Save.sectorStart);
        string past = "";
        for (int i = Mathf.Max(0, Save.sectorMinutes.Count - 4); i < Save.sectorMinutes.Count; i++)
            past += $"  S{i + 1} {Save.sectorMinutes[i]:0}min";
        var lines = new[]
        {
            $"FPS {shownFps:0}  ·  {shownMs:0.0} ms  ·  pior {shownWorst:0} ms",
            $"Máquinas {Machine.All.Count}  ·  partículas {Effects.Alive}  ·  inimigos {Enemy.All.Count}",
            $"Setor {Save.bossTier + 1}: {sector / 60}:{sector % 60:00}{past}",
            $"Minério/min {Meter.PerMinute(Meter.Ore)}  ·  ligas/min {Meter.PerMinute(Meter.Alloy)}",
            $"Cota {Save.quotaOre}/{Sector.Current.Quota}  ·  ligas {Save.alloy}/{Sector.Current.Alloy}",
            $"{GraphicsLevel.Names[GraphicsLevel.Current]}  ·  {Screen.width}x{Screen.height}",
        };
        // Canto inferior direito: não cobre o objetivo nem o painel da esquerda.
        var area = new Rect(W - 372, H - 176, 360, 148);
        Box(area, Panel);
        for (int i = 0; i < lines.Length; i++)
            Write(new Rect(area.x + 12, area.y + 8 + i * 22, 340, 20), lines[i], tiny, i == 0 && shownFps < 30 ? Accent : Color.white);
    }
}
