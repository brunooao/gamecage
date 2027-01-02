using System.IO;
using UnityEngine;

[System.Serializable]
public class SaveData
{
    public int version = 1;
    public int ore;
    public int laser, radius, mobility, drones, health;
    public int bossTier;
    public float playSeconds;
    public int quotaOre;
    public bool heart; // coração da jazida do setor já colhido
    public long autoOre; // minério já entregue pelas máquinas (marcos de produção)
    public int giftLaser; // níveis de laser ganhos dos guardiões
    public int prototypes; // um bit por protótipo instalado
    public long lifetime; // todo o minério já juntado, para as grandes metas
    public int bag, digStage, digSector;
    public int[] tree = new int[SkillTree.Count];
    public int artifacts; // um bit por setor cujo segredo do fundo já foi achado
    public int rocks; // rochas contadas pelo Transmutador
    public int[] works = new int[4], worksPaid = new int[4]; // obras dos distritos: etapa e quanto já foi pago
    public int geodes; // coleção permanente
    public int calib; // calibragem da broca para a rocha do setor atual
    public int coal, copper;
    public System.Collections.Generic.List<string> marks = new System.Collections.Generic.List<string>(); // marcos já anotados no ritmo.csv
    public int modules;
    public bool choosing;
    public int vaultsOpened;
    public int relics; // um bit por relíquia achada
    public int alloy; // ligas da Fundição
    public int overclock; // melhoria global das máquinas, paga em ligas
    public int research; // Laboratório: dois bits por pesquisa
    public float charge;
    public int contract, contractProgress, deepest;
    public int tips;
    public int blocksMined, kills, bestCombo, chests, deaths, feats;
    public float sectorStart;
    public System.Collections.Generic.List<float> sectorMinutes = new System.Collections.Generic.List<float>();
    public System.Collections.Generic.List<MachineData> machines = new System.Collections.Generic.List<MachineData>();
}

public partial class Game : MonoBehaviour
{
    public static Game I;
    public SaveData Save = new SaveData();
    public Player Player;
    public Boss Boss;
    public World World;
    public float Charge { get => Save.charge; set => Save.charge = value; }
    bool menu, title = true, won;
    int station = -1; // distrito cuja tela está aberta
    public int Station => station;
    float Off(int kind) => station == kind ? Districts.Discount : 1;
    bool BossReady => Charge >= 1 && Save.quotaOre >= Sector.Current.Quota && Save.alloy >= Sector.Current.Alloy && Save.heart;
    float bombCooldown, saveTimer = 30, kitCooldown, hitTime;
    int combo;
    float comboTimer, scanTimer, scanCooldown;
    System.Collections.Generic.List<(Vector3 position, BlockType type)> scan;
    int drones;
    public Sound Sound;
    public Machine Feeding; // perfuratriz que está quebrando agora
    Vault vault;
    bool paused;
    float bannerTime;
    string banner;
    System.Collections.Generic.List<int> offer;
    readonly System.Collections.Generic.List<(Vector3 position, string text, Color color, float born)> popups = new System.Collections.Generic.List<(Vector3, string, Color, float)>();

    static string SavePath => PathOf(Settings.S.slot);

    // Se o save estiver corrompido (queda de energia, por exemplo), usa a cópia anterior.
    static SaveData Load() => Read(SavePath) ?? Read(SavePath + ".bak") ?? new SaveData();

    static SaveData Read(string path)
    {
        if (!File.Exists(path)) return null;
        try { return JsonUtility.FromJson<SaveData>(File.ReadAllText(path)); }
        catch (System.Exception e) { Debug.LogWarning("Save ilegível: " + e.Message); return null; }
    }

    // Monta o jogo em qualquer cena: basta apertar Play.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() => new GameObject("Game").AddComponent<Game>();

    void Awake()
    {
        I = this;
        Settings.Load();
        title = !Settings.S.skipTitle;
        Save = Load();
        Time.timeScale = 1; // pode ter ficado parado se o Play foi encerrado na pausa
        Meter.Reset();
        foreach (var cam in FindObjectsByType<Camera>(FindObjectsSortMode.None)) Destroy(cam.gameObject);
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) Destroy(l.gameObject);

        var sun = new GameObject("Sol").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.Soft;
        sun.color = new Color(1f, 0.82f, 0.65f);
        sun.intensity = 1.2f;
        sun.transform.rotation = Quaternion.Euler(55, -30, 0);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.42f, 0.48f, 0.66f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.03f, 0.05f, 0.08f);
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.015f;
        useGUILayout = false; // a interface usa só retângulos fixos: pula a passada de layout
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;

        Sound = gameObject.AddComponent<Sound>();
        gameObject.AddComponent<Music>();

        World = new GameObject("World").AddComponent<World>();
        Player = new GameObject("Player").AddComponent<Player>();
        gameObject.AddComponent<Spawner>();
        gameObject.AddComponent<Hazards>();
        vault = new GameObject("Cofre").AddComponent<Vault>();
    }

    void Start()
    {
        while (drones < Save.drones) AddDrone();
        // A mina é gerada de novo a cada partida: máquinas que estavam no fundo voltam ao topo.
        foreach (var data in Save.machines)
        {
            data.position.y = Mathf.Max(data.position.y, 0.2f);
            Spawn(data);
        }
        Lock(!title);
    }

    void Update()
    {
        MeasureFps();
        Diagnose();
        var mouse = Controls.Look;
        Pad.Read(mouse.x != 0 || mouse.y != 0 || Controls.AnyPressed() >= 0);
        PadMenu();
        Settings.LimitFrames(MenuOpen);
        if (SettingsInput()) return;
        if (title || won) return;
        if (Save.choosing) { Lock(false); return; }
        if (Controls.Pause || Pad.Down(Pad.Btn.Start)) { SetPaused(!paused); return; }
        // B volta um passo nos menus.
        if (Pad.Down(Pad.Btn.B) && (paused || menu))
        {
            Pad.Consume(Pad.Btn.B);
            if (paused && page != 0) page = 0;
            else if (paused) SetPaused(false);
            else { menu = tree = false; station = -1; Lock(true); }
            return;
        }
        if (paused) return;
        Controls.Tick();
        if (Controls.Menu) { menu = !menu; lab = false; protos = false; tree = false; station = -1; Lock(!menu); }
        if (Controls.Tree)
        {
            if (TreeOpen) { menu = tree = false; Lock(true); }
            else { menu = tree = true; lab = protos = false; station = -1; Lock(false); }
            return;
        }
        if (menu)
        {
            if (station >= 0 && Controls.Scan) { menu = false; station = -1; Lock(true); }
            return;
        }
        station = -1;
        // No balcão de um distrito, E abre a tela dele em vez do scanner.
        int counter = Districts.Near(Player.transform.position);
        if (counter >= 0 && Controls.Scan)
        {
            station = counter;
            menu = true;
            lab = counter == Districts.Laboratory;
            protos = counter == Districts.Foundry;
            Lock(false);
            Sound.Click();
            return;
        }
        PadBuild();
        if (Controls.Boss && BossReady && Boss == null) SummonBoss();
        Save.playSeconds += Time.deltaTime;
        saveTimer -= Time.deltaTime;
        if (saveTimer <= 0) { saveTimer = 30; Persist(); }
        bombCooldown -= Time.deltaTime;
        kitCooldown -= Time.deltaTime;
        if (Controls.Kit) UseKit();
        if (Controls.Bomb && bombCooldown <= 0) Bomb();
        if (Controls.PlaceDrill) Place(Machine.Drill);
        if (Controls.PlaceTurret) Place(Machine.Turret);
        if (Controls.PlaceGenerator) Place(Machine.Generator);
        if (Controls.Recall) Recall();
        if (Controls.PlaceRefinery) Place(Machine.Refinery);
        if (Controls.PlaceExcavator) Place(Machine.Excavator);
        if (Controls.PlaceExtractor) Place(Machine.Extractor);
        if (Controls.PlaceFoundry) Place(Machine.Foundry);
        if (Controls.PlaceBorer) Place(Machine.Borer);
        if (Controls.Improve) Improve();
        if (Controls.NextPart) { part = part % (Factory.Names.Length - 1) + 1; Sound.Click(); }
        if (Controls.PlacePart) Place(Machine.Belt, false, part);
        if (Controls.PlaceBelt) Place(Machine.Belt);
        else if (Controls.BeltHeld) Place(Machine.Belt, true);
        CheckDepth();
        UpdateGoals();
        CheckFeats();
        CheckTips();
        comboTimer -= Time.deltaTime;
        if (comboTimer <= 0) combo = 0;
        scanTimer -= Time.deltaTime;
        scanCooldown -= Time.deltaTime;
        if (Controls.Scan && scanCooldown <= 0)
        {
            scan = World.OresNear(Player.transform.position, 9);
            scanTimer = 4;
            scanCooldown = 8;
        }
    }

    // Kit de reparo: feito e usado na hora, sem inventário.
    void UseKit()
    {
        if (kitCooldown > 0 || Player.Health >= Player.MaxHealth || Save.ore < 40 || Save.coal < 3) return;
        Save.ore -= 40;
        Save.coal -= 3;
        kitCooldown = 8;
        Player.Health = Mathf.Min(Player.MaxHealth, Player.Health + 60);
        Sound.Sting();
    }

    public void OpenVault()
    {
        Save.vaultsOpened = Sector.Index + 1;
        Save.choosing = true;
        offer = null;
        Banner("COFRE ABERTO");
        Persist();
    }

    public void Announce(string text) => Banner(text);

    public void HitMarker() => hitTime = Time.time + 0.12f;

    // Carga sísmica: abre uma cratera no ponto mirado.
    void Bomb()
    {
        var view = Camera.main.transform;
        if (!Physics.Raycast(view.position, view.forward, out var hit, 25)) return;
        bombCooldown = 10;
        Sound.BoomAt(hit.point);
        Player.Shake(0.4f);
        float damage = (120 + Save.laser * 30) * Relics.Damage;
        var block = hit.collider.GetComponent<Block>();
        if (block) World.Damage(block, damage, 2.5f);
        var boss = hit.collider.GetComponentInParent<Boss>();
        if (boss) boss.Hurt(damage);
        var other = hit.collider.GetComponent<Breakable>();
        if (other) other.Hurt(damage);
        foreach (var enemy in Enemy.All.ToArray())
            if (Vector3.Distance(enemy.transform.position, hit.point) < 4) enemy.Hurt(damage);
        World.Burst(hit.point, new Color(1f, 0.6f, 0.1f), 40);
        Effects.Flash(hit.point + Vector3.up, new Color(1f, 0.6f, 0.2f), 8);
    }

    void Spawn(MachineData data)
    {
        var machine = new GameObject("Machine").AddComponent<Machine>();
        machine.transform.position = data.position;
        machine.Data = data;
    }

    // Instala no chão que o jogador está mirando.
    int part = Factory.Splitter; // peça que o 0 instala
    public int Part => part;

    void Place(int kind, bool dragging = false, int piece = Factory.Plain)
    {
        var view = Camera.main.transform;
        bool usesCopper = Machine.UsesCopper(kind);
        bool isBelt = kind == Machine.Belt;
        int price = isBelt ? Factory.Costs[piece] : Machine.Costs[kind];
        int material = isBelt ? Factory.Copper[piece] : Machine.Materials[kind];
        if (isBelt) usesCopper = true;
        if (Save.ore < price || (usesCopper ? Save.copper : Save.coal) < material)
        {
            if (!dragging) Banner($"FALTA: {price} minério" + (material > 0 ? $" e {material} {(usesCopper ? "cobre" : "carvão")}" : ""));
            return;
        }
        if (!Physics.Raycast(view.position, view.forward, out var hit, 6) || hit.normal.y < 0.5f) return;
        var point = hit.point;
        // Na mina, tudo no centro do bloco: fora dele, a máquina caía pela fresta quando o bloco
        // encolhia. Na arena a posição é livre, para não escapar da borda das torres.
        float half = World.Size / 2f;
        bool inPit = Mathf.Abs(point.x) < half && Mathf.Abs(point.z) < half;
        if (inPit || kind == Machine.Belt) point = Belts.Snap(point);
        // A escavadeira cava: só na mina. O extrator precisa de rocha firme: só fora dela.
        if (kind == Machine.Excavator && !inPit) { Banner("A ESCAVADEIRA SÓ FUNCIONA SOBRE A MINA"); return; }
        if (kind == Machine.Borer && !inPit) { Banner("O TATU SÓ FUNCIONA SOBRE A MINA"); return; }
        if (kind == Machine.Extractor && inPit) { Banner("O EXTRATOR VAI FORA DA MINA, EM CHÃO FIRME"); return; }
        // Limite das máquinas que produzem sozinhas: sem isso, o fim do jogo virava spam.
        if (Machine.Limit(kind) > 0)
        {
            int count = 0;
            foreach (var other in Machine.All)
                if (other.Data.kind == kind) count++;
            if (count >= Machine.Limit(kind)) { Banner($"LIMITE ATINGIDO: {Machine.Limit(kind)} desse tipo"); return; }
        }
        // Uma máquina por lugar (esteiras podem passar por baixo).
        if (kind != Machine.Belt)
            foreach (var other in Machine.All)
                if (other.Data.kind != Machine.Belt && Vector3.Distance(other.transform.position, point + Vector3.up * 0.2f) < 0.7f) return;
        if (kind == Machine.Belt)
        {
            // Instalar sobre uma esteira só muda a direção dela, sem custo.
            var existing = Belts.At(point, 0.3f);
            if (existing)
            {
                // Arrastando, não troca a direção do que já existe.
                if (dragging) return;
                // Trocar a peça devolve o que a antiga custou.
                Save.ore += Factory.Costs[existing.Data.part];
                Save.copper += Factory.Copper[existing.Data.part];
                Save.machines.Remove(existing.Data);
                Destroy(existing.gameObject);
            }
        }
        Save.ore -= price;
        if (usesCopper) Save.copper -= material;
        else Save.coal -= material;
        var data = new MachineData { kind = kind, position = point + Vector3.up * 0.2f, direction = Belts.Facing(view.forward), part = piece };
        Save.machines.Add(data);
        Spawn(data);
        if (!dragging) Persist();
    }

    Machine NearestMachine(bool belts = true)
    {
        Machine nearest = null;
        float best = 4;
        foreach (var machine in Machine.All)
        {
            if (!belts && machine.Data.kind == Machine.Belt) continue;
            float distance = Vector3.Distance(Player.transform.position, machine.transform.position);
            if (distance < best) { best = distance; nearest = machine; }
        }
        return nearest;
    }

    // Esteiras sobem de nível a linha inteira de uma vez (Mk2, Mk3).
    void ImproveLine(Machine start)
    {
        if (!start || start.Data.level >= Machine.MaxLevel) return;
        int level = start.Data.level;
        var line = new System.Collections.Generic.List<Machine> { start };
        for (int i = 0; i < line.Count; i++)
            foreach (var other in Machine.All)
                if (other.Data.kind == Machine.Belt && other.Data.level == level && !line.Contains(other) &&
                    Vector3.Distance(other.transform.position, line[i].transform.position) < 1.3f)
                    line.Add(other);
        int cost = 30 * (level + 1) * line.Count;
        if (Save.ore < cost) { Banner($"ESTEIRA Mk{level + 2}: {cost} minério"); return; }
        Save.ore -= cost;
        foreach (var belt in line)
        {
            belt.Data.spent += cost / line.Count;
            belt.Upgrade();
        }
        Banner($"{line.Count} TRECHOS AGORA SÃO Mk{level + 2}");
        Sound.Sting();
        Persist();
    }

    void Improve()
    {
        var machine = NearestMachine(false);
        if (!machine) { ImproveLine(NearestMachine()); return; }
        if (machine.Data.level >= Machine.MaxLevel) return;
        int cost = Machine.UpgradeCost(machine.Data.level);
        if (Save.ore < cost || Save.copper < 5) return;
        Save.ore -= cost;
        Save.copper -= 5;
        machine.Data.spent += cost;
        machine.Upgrade();
        Sound.Sting();
        Persist();
    }

    // Recolhe a máquina mais próxima e devolve o que ela custou (melhorias voltam em cobre).
    void Recall()
    {
        var nearest = NearestMachine();
        if (!nearest) return;
        int kind = nearest.Data.kind;
        bool isBelt = kind == Machine.Belt;
        Save.ore += isBelt ? Factory.Costs[nearest.Data.part] : Machine.Costs[kind];
        if (isBelt) Save.copper += Factory.Copper[nearest.Data.part];
        else if (Machine.UsesCopper(kind)) Save.copper += Machine.Materials[kind];
        else Save.coal += Machine.Materials[kind];
        Save.ore += nearest.Data.spent;
        if (!isBelt) Save.copper += 5 * nearest.Data.level;
        Save.machines.Remove(nearest.Data);
        Destroy(nearest.gameObject);
        Persist();
    }

    float Multiplier => 1 + Mathf.Min(combo / 25f, 2 + SkillTree.ComboCap);

    // Só o que o jogador quebra alimenta o combo; drones rendem o valor base.
    public void Reward(BlockType type, bool byPlayer, Vector3 position)
    {
        Save.blocksMined++;
        if (byPlayer && !type.Gas)
        {
            combo++;
            Save.bestCombo = Mathf.Max(Save.bestCombo, combo);
            comboTimer = 2.5f + SkillTree.ComboTime;
            Progress(Blocks, 1);
            Progress(Combo, combo);
        }
        if (type.Artifact) Unearth(position);
        if (type.Treasure)
        {
            Save.chests++;
            Save.coal += 5;
            Save.copper += 4;
            Player.Health = Player.MaxHealth;
            Banner("ARCA DE CRISTAL!");
            Effects.Flash(position, type.Color, 8);
            Effects.Burst(position, type.Color, 50, 8);
        }
        if (type.Relic >= 0 && !Relics.Has(Sector.Index, type.Relic))
        {
            Save.relics |= Relics.Bit(Sector.Index, type.Relic);
            Banner($"{type.Name}: {Relics.Effects[type.Relic]}");
            Sound.Sting();
            Effects.Flash(position, type.Color, 10);
            Effects.Burst(position, type.Color, 60, 9);
            Persist();
        }
        int gain = Mathf.RoundToInt(type.Value * Relics.Value * Works.Value * SkillTree.Value * (1 + TargetBonus * TargetsReached) * Sector.Current.ValueMultiplier * (byPlayer ? Multiplier : 1) * (Modules.Has(Modules.Fortune) ? 1.25f : 1));
        if (type.Ore && Modules.Has(Modules.Siphon)) Player.Health = Mathf.Min(Player.MaxHealth, Player.Health + 2);
        if (byPlayer && type.Ore && !type.Treasure)
        {
            if (SkillTree.Roll(SkillTree.Fortune)) { gain *= 2; }
            if (SkillTree.Roll(SkillTree.AlloyFind)) Save.alloy++;
        }
        if (byPlayer && !type.Ore && SkillTree.Roll(SkillTree.CoalFind)) Save.coal += 3;
        if (type.Value > 0)
        {
            Collect(gain);
            if (byPlayer && type.Ore) Bag(gain);
        }
        var belt = Feeding && type.Ore && BeltItem.All.Count < 80 ? Belts.Intake(Feeding.transform.position) : null;
        if (belt)
        {
            var item = BeltItem.Get(Feeding.transform.position, type.Color, type.Glow + 0.3f);
            item.Value = gain;
            item.Launch(Feeding.transform.position + Vector3.up, belt);
        }
        else
        {
            bool couldCalibrate = Progression.CanCalibrate;
            Save.ore += gain;
            if (byPlayer && type.Ore && !type.Treasure) Critter.MaybeWake(position, gain);
            if (!couldCalibrate && Progression.CanCalibrate) Banner("CALIBRAGEM DA BROCA DISPONÍVEL (Tab)");
            if (!byPlayer) Meter.Add(Meter.Ore, gain);
        }
        if (type.Ore && !belt) Popup(position, $"+{gain}", type.Color.maxColorComponent < 0.2f ? Color.gray : type.Color);
        Sound.Break(type.Ore);
        if (type.Name == Sector.Current.Ore && !World.Echoing) CountObjective();
        bool plain = !type.Ore && !type.Gas && !type.Lava && !type.Anchor && !type.Core && !type.Geode && type.Relic < 0;
        if (byPlayer && plain && Prototypes.Has(Prototypes.Transmuter) && ++Save.rocks % Prototypes.TransmuteEvery == 0)
        {
            CountObjective();
            Popup(position, "+1 objetivo", Color.white);
        }
        if (type.Name == "Carvão") { Save.coal++; if (!byPlayer) Meter.Add(Meter.Coal, 1); }
        if (type.Name == "Cobre") { Save.copper++; if (!byPlayer) Meter.Add(Meter.Copper, 1); }
        if (type.Anchor) World.AnchorBroken();
        if (type.Core) World.CoreBroken();
        if (type.Geode) Progression.FoundGeode();
        if (Boss == null) Charge = Mathf.Min(1, Charge + (type.Ore ? 0.006f : 0.002f));
    }

    void CountObjective()
    {
        if (++Save.quotaOre == Sector.Current.Quota) Banner("OBJETIVO COMPLETO");
    }

    // O que ainda falta para chamar o guardião, com a espera estimada pelo ritmo atual.
    public string Missing
    {
        get
        {
            var need = new System.Collections.Generic.List<string>();
            if (!Save.heart) need.Add("o Coração");
            if (Save.quotaOre < Sector.Current.Quota) need.Add($"{Sector.Current.Quota - Save.quotaOre} de {Sector.Current.Ore}");
            int alloy = Sector.Current.Alloy - Save.alloy, rate = Meter.PerMinute(Meter.Alloy);
            if (alloy > 0) need.Add(rate > 0 ? $"{alloy} ligas (~{(alloy + rate - 1) / rate} min)" : $"{alloy} ligas (nada produzindo)");
            return need.Count > 0 ? "Falta: " + string.Join(" · ", need) : "Guardião pronto para ser chamado";
        }
    }

    void SummonBoss()
    {
        Charge = 0;
        Boss = new GameObject("Boss").AddComponent<Boss>();
        Player.Respawn();
        Banner("O GUARDIÃO DESPERTOU");
    }

    public void BossDefeated()
    {
        // As ligas só são gastas na vitória: cair na luta não custa nada.
        Save.alloy = Mathf.Max(0, Save.alloy - Sector.Current.Alloy);
        Save.sectorMinutes.Add((Save.playSeconds - Save.sectorStart) / 60);
        Save.sectorStart = Save.playSeconds;
        Save.bossTier++;
        Save.choosing = true;
        offer = null;
        Save.quotaOre = 0;
        Save.heart = false;
        Save.calib = 0;
        Save.laser += Progression.GiftLaser;
        Save.giftLaser += Progression.GiftLaser;
        Save.ore += 100 * Save.bossTier;
        string[] rewards = { "CANHÃO DE PULSO OBTIDO (tecla V)", "IMPACTO OBTIDO (Ctrl no ar)", "PLANADOR OBTIDO (segure Espaço)", "DASH DUPLO OBTIDO",
            "O ABISMO SE ABRIU", "A FORNALHA SE ABRIU", "O CORAÇÃO SE ABRIU", "GUARDIÃO DESTRUÍDO" };
        Banner(Save.bossTier > Sector.All.Length ? $"PROFUNDIDADE +{Sector.Endless} SE ABRIU" : rewards[Save.bossTier - 1]);
        Sound.Boom();
        Boss = null;
        if (Save.bossTier == Sector.All.Length) { won = true; Lock(false); }
        NewMine();
    }

    // Gera outra mina no setor atual; as máquinas voltam para a superfície.
    void NewMine()
    {
        World.Build();
        foreach (var machine in Machine.All)
        {
            var position = machine.transform.position;
            position.y = Mathf.Max(position.y, 0.2f);
            machine.transform.position = machine.Data.position = position;
        }
        foreach (var e in Enemy.All.ToArray()) Destroy(e.gameObject);
        CollectBeltItems();
        Shot.Clear();
        Player.Respawn();
        Persist();
        System.GC.Collect(); // na troca de mina ninguém nota; no meio da ação, sim
    }

    void AddDrone() => new GameObject("Drone").AddComponent<Drone>().Index = drones++;

    public void Persist()
    {
        var temp = SavePath + ".tmp";
        File.WriteAllText(temp, JsonUtility.ToJson(Save));
        if (File.Exists(SavePath)) File.Copy(SavePath, SavePath + ".bak", true);
        File.Copy(temp, SavePath, true);
        File.Delete(temp);
        Settings.Save();
    }

    void CollectBeltItems()
    {
        foreach (var item in BeltItem.All.ToArray())
        {
            Save.ore += item.Value;
            item.Value = 0;
            Destroy(item.gameObject);
        }
    }

    void OnApplicationQuit()
    {
        Pad.Stop();
        CollectBeltItems();
        Persist();
    }

    // Trocar de janela no meio de uma luta não pode custar uma queda. No editor, clicar no
    // Console também tira o foco, então lá não pausa.
    void OnApplicationFocus(bool focused)
    {
        AudioListener.volume = focused || !Settings.S.muteUnfocused ? Settings.S.master : 0;
        if (!focused && Settings.S.pauseOnFocus && !Application.isEditor && !MenuOpen) SetPaused(true);
    }

    public static void Lock(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    public bool MenuOpen => menu || title || won || paused || Save.choosing;
    public bool Title => title;

    void SetPaused(bool value)
    {
        paused = value;
        page = 0;
        capturing = -1;
        Controls.Release();
        menu = false;
        Time.timeScale = paused ? 0 : 1;
        Lock(!paused);
        Sound.Click();
    }

    public void Popup(Vector3 position, string text, Color color)
    {
        if (popups.Count > 30) popups.RemoveAt(0);
        popups.Add((position, text, color, Time.time));
    }

    void Banner(string text)
    {
        banner = text;
        bannerTime = Time.time + 2.5f;
        Sound.Sting();
    }

    static readonly System.Collections.Generic.Dictionary<(Color, float, Skin), Material> materials = new System.Collections.Generic.Dictionary<(Color, float, Skin), Material>();

    public static GameObject Shape(PrimitiveType type, Vector3 pos, Vector3 scale, Color color, float glow = 0, Transform parent = null, Skin skin = Skin.Metal)
    {
        var go = GameObject.CreatePrimitive(type);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = Paint(color, glow, skin);
        // Caixas pequenas ganham quinas chanfradas, que pegam a luz.
        if (type == PrimitiveType.Cube && Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z)) <= 4)
            go.GetComponent<MeshFilter>().sharedMesh = Models.Chamfered(scale);
        return go;
    }

    static readonly System.Collections.Generic.Dictionary<(Color, float), Material> beams = new System.Collections.Generic.Dictionary<(Color, float), Material>();

    // Feixes dividem material: um novo por máquina nunca era liberado.
    public static Material Beam(Color color, float glow = -1)
    {
        if (beams.TryGetValue((color, glow), out var material) && material) return material;
        material = new Material(Resources.Load<Shader>("Beam")) { color = color };
        if (glow >= 0) material.SetFloat("_Glow", glow);
        return beams[(color, glow)] = material;
    }

    // Um material por combinação de cor, brilho e textura.
    public static Material Paint(Color color, float glow, Skin skin = Skin.Metal)
    {
        if (!materials.TryGetValue((color, glow, skin), out var mat) || !mat)
        {
            mat = Models.Surface(color, glow, skin);
            materials[(color, glow, skin)] = mat;
        }
        return mat;
    }

    void Buy(int i, int cost)
    {
        Save.ore -= cost;
        if (i == 0) Save.laser++;
        if (i == 1) Save.radius++;
        if (i == 2) Save.mobility++;
        if (i == 3) { Save.drones++; AddDrone(); }
        if (i == 4) { Save.health++; Player.Health = Player.MaxHealth; }
        Sound.Sting();
        Persist();
    }
}
