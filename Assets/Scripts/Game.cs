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
    public int coal, copper;
    public int modules;
    public bool choosing;
    public int vaultsOpened;
    public float charge;
    public float sectorStart;
    public System.Collections.Generic.List<float> sectorMinutes = new System.Collections.Generic.List<float>();
    public System.Collections.Generic.List<MachineData> machines = new System.Collections.Generic.List<MachineData>();
}

public class Game : MonoBehaviour
{
    public static Game I;
    public SaveData Save = new SaveData();
    public Player Player;
    public Boss Boss;
    public World World;
    public float Charge { get => Save.charge; set => Save.charge = value; }
    bool menu, title = true, won;
    bool BossReady => Charge >= 1 && Save.quotaOre >= Sector.Current.Quota;
    float bombCooldown, saveTimer = 30, kitCooldown, hitTime;
    int combo;
    float comboTimer, scanTimer, scanCooldown;
    System.Collections.Generic.List<(Vector3 position, BlockType type)> scan;
    int drones;
    public Sound Sound;
    bool paused;
    float bannerTime;
    string banner;
    System.Collections.Generic.List<int> offer;
    readonly System.Collections.Generic.List<(Vector3 position, string text, Color color, float born)> popups = new System.Collections.Generic.List<(Vector3, string, Color, float)>();
    static readonly string[] Names = { "Dano do laser", "Raio de explosão", "Mobilidade (dash/gancho)", "Mini-drone", "Vida máxima" };

    static string SavePath => Path.Combine(Application.persistentDataPath, "savegame.json");

    // Monta o jogo em qualquer cena: basta apertar Play.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() => new GameObject("Game").AddComponent<Game>();

    void Awake()
    {
        I = this;
        if (File.Exists(SavePath)) Save = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
        foreach (var cam in FindObjectsByType<Camera>(FindObjectsSortMode.None)) Destroy(cam.gameObject);
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) Destroy(l.gameObject);

        var sun = new GameObject("Sol").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.Soft;
        sun.color = new Color(1f, 0.82f, 0.65f);
        sun.intensity = 1.2f;
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowDistance = 60;
        sun.transform.rotation = Quaternion.Euler(55, -30, 0);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.3f, 0.35f, 0.5f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.03f, 0.05f, 0.08f);
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.015f;

        Sound = gameObject.AddComponent<Sound>();

        World = new GameObject("World").AddComponent<World>();
        Player = new GameObject("Player").AddComponent<Player>();
        gameObject.AddComponent<Spawner>();
        new GameObject("Cofre").AddComponent<Vault>();
    }

    void Start()
    {
        while (drones < Save.drones) AddDrone();
        foreach (var data in Save.machines) Spawn(data);
        Lock(false);
    }

    void Update()
    {
        if (title || won) return;
        if (Save.choosing) { Lock(false); return; }
        if (Controls.Pause) { SetPaused(!paused); return; }
        if (paused) return;
        if (Controls.Menu) { menu = !menu; Lock(!menu); }
        if (Controls.Boss && BossReady && Boss == null) SummonBoss();
        if (menu) return;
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

    public void HitMarker() => hitTime = Time.time + 0.12f;

    // Carga sísmica: abre uma cratera no ponto mirado.
    void Bomb()
    {
        var view = Camera.main.transform;
        if (!Physics.Raycast(view.position, view.forward, out var hit, 25)) return;
        bombCooldown = 10;
        Sound.Boom();
        Player.Shake(0.4f);
        float damage = 120 + Save.laser * 30;
        var block = hit.collider.GetComponent<Block>();
        if (block) World.Damage(block, damage, 2.5f);
        var boss = hit.collider.GetComponentInParent<Boss>();
        if (boss) boss.Hurt(damage);
        foreach (var enemy in Enemy.All.ToArray())
            if (Vector3.Distance(enemy.transform.position, hit.point) < 4) enemy.Hurt(damage);
        World.Burst(hit.point, new Color(1f, 0.6f, 0.1f), 30);
    }

    void Spawn(MachineData data)
    {
        var machine = new GameObject("Machine").AddComponent<Machine>();
        machine.transform.position = data.position;
        machine.Data = data;
    }

    // Instala no chão que o jogador está mirando.
    void Place(int kind)
    {
        var view = Camera.main.transform;
        bool usesCopper = kind == Machine.Turret;
        if (Save.ore < Machine.Costs[kind] || (usesCopper ? Save.copper : Save.coal) < Machine.Materials[kind]) return;
        if (!Physics.Raycast(view.position, view.forward, out var hit, 6) || hit.normal.y < 0.5f) return;
        Save.ore -= Machine.Costs[kind];
        if (usesCopper) Save.copper -= Machine.Materials[kind];
        else Save.coal -= Machine.Materials[kind];
        var data = new MachineData { kind = kind, position = hit.point + Vector3.up * 0.2f };
        Save.machines.Add(data);
        Spawn(data);
        Persist();
    }

    // Recolhe a máquina mais próxima e devolve o que ela custou.
    void Recall()
    {
        Machine nearest = null;
        float best = 4;
        foreach (var machine in Machine.All)
        {
            float distance = Vector3.Distance(Player.transform.position, machine.transform.position);
            if (distance < best) { best = distance; nearest = machine; }
        }
        if (!nearest) return;
        int kind = nearest.Data.kind;
        Save.ore += Machine.Costs[kind];
        if (kind == Machine.Turret) Save.copper += Machine.Materials[kind];
        else Save.coal += Machine.Materials[kind];
        Save.machines.Remove(nearest.Data);
        Destroy(nearest.gameObject);
        Persist();
    }

    float Multiplier => 1 + Mathf.Min(combo, 50) / 25f;

    // Só o que o jogador quebra alimenta o combo; drones rendem o valor base.
    public void Reward(BlockType type, bool byPlayer, Vector3 position)
    {
        if (byPlayer && !type.Gas) { combo++; comboTimer = 2.5f; }
        int gain = Mathf.RoundToInt(type.Value * Sector.Current.ValueMultiplier * (byPlayer ? Multiplier : 1) * (Modules.Has(Modules.Fortune) ? 1.25f : 1));
        if (type.Ore && Modules.Has(Modules.Siphon)) Player.Health = Mathf.Min(Player.MaxHealth, Player.Health + 2);
        Save.ore += gain;
        if (type.Ore) Popup(position, $"+{gain}", type.Color.maxColorComponent < 0.2f ? Color.gray : type.Color);
        Sound.Break(type.Ore);
        if (type.Name == Sector.Current.Ore && ++Save.quotaOre == Sector.Current.Quota) Banner("OBJETIVO COMPLETO");
        if (type.Name == "Carvão") Save.coal++;
        if (type.Name == "Cobre") Save.copper++;
        if (Boss == null) Charge = Mathf.Min(1, Charge + (type.Ore ? 0.006f : 0.002f));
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
        Save.sectorMinutes.Add((Save.playSeconds - Save.sectorStart) / 60);
        Save.sectorStart = Save.playSeconds;
        Save.bossTier++;
        Save.choosing = true;
        offer = null;
        Save.quotaOre = 0;
        Save.ore += 100 * Save.bossTier;
        Banner(Save.bossTier == 1 ? "CANHÃO DE PULSO OBTIDO (tecla V)" : "GUARDIÃO DESTRUÍDO");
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
        Player.Respawn();
        Persist();
    }

    void AddDrone() => new GameObject("Drone").AddComponent<Drone>().Index = drones++;

    public void Persist()
    {
        File.WriteAllText(SavePath, JsonUtility.ToJson(Save));
        PlayerPrefs.SetFloat("volume", AudioListener.volume);
        PlayerPrefs.SetFloat("sensitivity", Player.Sensitivity);
    }

    void OnApplicationQuit() => Persist();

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
        menu = false;
        Time.timeScale = paused ? 0 : 1;
        Lock(!paused);
        Sound.Click();
    }

    void Popup(Vector3 position, string text, Color color)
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

    static readonly System.Collections.Generic.Dictionary<(Color, float), Material> materials = new System.Collections.Generic.Dictionary<(Color, float), Material>();

    public static GameObject Shape(PrimitiveType type, Vector3 pos, Vector3 scale, Color color, float glow = 0, Transform parent = null)
    {
        var go = GameObject.CreatePrimitive(type);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        if (!materials.TryGetValue((color, glow), out var mat) || !mat)
        {
            mat = new Material(Resources.Load<Shader>("Flat")) { color = color };
            mat.SetFloat("_Glow", glow);
            materials[(color, glow)] = mat;
        }
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static void Bar(Rect area, float fill, Color color)
    {
        GUI.color = new Color(0, 0, 0, 0.6f);
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = color;
        GUI.DrawTexture(new Rect(area.x, area.y, area.width * Mathf.Clamp01(fill), area.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    void OnGUI()
    {
        float w = Screen.width, h = Screen.height;
        if (title || won)
        {
            string text = won ? $"NÚCLEO PARTIDO\nTempo: {(int)(Save.playSeconds / 60)} min" : "CORE BREAKER";
            GUI.Box(new Rect(w / 2 - 150, h / 2 - 80, 300, 60), text);
            if (GUI.Button(new Rect(w / 2 - 80, h / 2, 160, 45), won ? "CONTINUAR" : "PLAY")) { title = won = false; Sound.Click(); Lock(true); }
            return;
        }
        if (paused)
        {
            GUILayout.BeginArea(new Rect(w / 2 - 150, h / 2 - 110, 300, 220), GUI.skin.box);
            GUILayout.Label("PAUSA");
            if (GUILayout.Button("Continuar")) SetPaused(false);
            GUILayout.Label("Volume");
            AudioListener.volume = GUILayout.HorizontalSlider(AudioListener.volume, 0, 1);
            GUILayout.Label("Sensibilidade do mouse");
            Player.Sensitivity = GUILayout.HorizontalSlider(Player.Sensitivity, 0.2f, 3);
            if (GUILayout.Button("Voltar ao título"))
            {
                SetPaused(false);
                title = true;
                Lock(false);
                Persist();
            }
            GUILayout.EndArea();
            return;
        }
        if (Save.choosing)
        {
            if (offer == null) offer = Modules.Offer();
            GUILayout.BeginArea(new Rect(w / 2 - 220, h / 2 - 90, 440, 180), GUI.skin.box);
            GUILayout.Label("ESCOLHA UM MÓDULO PERMANENTE");
            int chosen = -1;
            foreach (int module in offer)
                if (GUILayout.Button(Modules.Names[module], GUILayout.Height(38))) chosen = module;
            GUILayout.EndArea();
            if (chosen >= 0 || offer.Count == 0)
            {
                if (chosen >= 0) Save.modules |= 1 << chosen;
                Save.choosing = false;
                Sound.Sting();
                Lock(true);
                Persist();
            }
            return;
        }
        if (Camera.main)
            for (int i = popups.Count - 1; i >= 0; i--)
            {
                var popup = popups[i];
                float age = Time.time - popup.born;
                if (age > 0.6f) { popups.RemoveAt(i); continue; }
                var point = Camera.main.WorldToScreenPoint(popup.position + Vector3.up * age * 1.3f);
                if (point.z <= 0) continue;
                GUI.color = popup.color;
                GUI.Label(new Rect(point.x - 20, h - point.y, 80, 22), popup.text);
                GUI.color = Color.white;
            }
        if (Time.time < bannerTime) GUI.Box(new Rect(w / 2 - 160, h * 0.25f, 320, 28), banner);
        GUI.color = Time.time < hitTime ? Color.red : Color.white;
        GUI.Label(new Rect(w / 2 - 4, h / 2 - 10, 20, 20), Time.time < hitTime ? "X" : "+");
        GUI.color = Color.white;
        GUI.Label(new Rect(10, 105, 420, 22), (Player.Cannon ? "Arma: canhão de pulso" : "Arma: laser minerador") + "   H: kit de reparo (40 minério + 3 carvão)");
        if (Boss != null && Boss.Exposed) GUI.Box(new Rect(w / 2 - 100, 66, 200, 25), "NÚCLEO EXPOSTO: DANO x3");
        GUI.Label(new Rect(w / 2 + 20, h / 2 - 10, 220, 22), Player.Target);
        GUI.Box(new Rect(w / 2 - 100, h / 2 + 40, 200, 20), "");
        GUI.color = Player.Overheated ? Color.red : new Color(1f, 0.6f, 0.2f);
        GUI.DrawTexture(new Rect(w / 2 - 98, h / 2 + 42, 196 * Player.Heat, 16), Texture2D.whiteTexture);
        GUI.color = Color.white;
        int depth = Mathf.Max(0, Mathf.RoundToInt(-Player.transform.position.y));
        GUI.Box(new Rect(w - 210, 10, 200, 45), $"{Sector.Current.Name} | {depth} m\n" + (combo > 1 ? $"Combo {combo}  x{Multiplier:0.0}" : "Sem combo"));
        if (scanTimer > 0 && Camera.main)
            foreach (var (position, type) in scan)
            {
                var screen = Camera.main.WorldToScreenPoint(position);
                if (screen.z <= 0) continue;
                GUI.color = type.Color.maxColorComponent < 0.2f ? Color.gray : type.Color;
                GUI.Label(new Rect(screen.x - 8, h - screen.y - 10, 120, 22), type.Gas ? "! gás" : "◆");
                GUI.color = Color.white;
            }
        Bar(new Rect(10, 130, 260, 10), Player.Health / Player.MaxHealth, new Color(0.9f, 0.25f, 0.3f));
        if (Boss != null) Bar(new Rect(w / 2 - 200, 95, 400, 12), Boss.Health / Boss.MaxHealth, new Color(0.8f, 0.2f, 0.9f));
        GUI.Box(new Rect(10, 10, 260, 90), $"Vida {Mathf.CeilToInt(Player.Health)}/{Player.MaxHealth}\nMinério {Save.ore}   Tier {Save.bossTier + 1}\nCarvão {Save.coal}   Cobre {Save.copper}\nTAB: upgrades");
        string boss = Boss != null ? $"GUARDIÃO {Mathf.CeilToInt(Boss.Health)}" : BossReady ? "Aperte B para invocar o boss" : $"Carga do boss {(int)(Charge * 100)}%";
        GUI.Box(new Rect(w / 2 - 150, 10, 300, 25), boss);
        GUI.Box(new Rect(w / 2 - 150, 38, 300, 25), $"Objetivo: {Sector.Current.Ore} {Mathf.Min(Save.quotaOre, Sector.Current.Quota)}/{Sector.Current.Quota}");
        if (!menu)
        {
            GUI.Label(new Rect(10, h - 45, w - 20, 40), "WASD andar | Shift correr | Espaço pular | Ctrl deslizar | Q dash | Botão direito gancho | E scanner | V arma | H kit | Esc pausa | F carga | 1 perfuratriz (120 + 10 carvão) | 2 torre (200 + 10 cobre) | 3 gerador (150 + 20 carvão) | X recolher | R voltar ao topo | Tab upgrades");
            return;
        }

        GUILayout.BeginArea(new Rect(w / 2 - 180, h / 2 - 180, 360, 380), GUI.skin.box);
        int[] levels = { Save.laser, Save.radius, Save.mobility, Save.drones, Save.health };
        for (int i = 0; i < Names.Length; i++)
        {
            int cost = 20 * (levels[i] + 1) * (levels[i] + 1);
            GUI.enabled = Save.ore >= cost;
            if (GUILayout.Button($"{Names[i]}  nv {levels[i]}  ({cost})", GUILayout.Height(32))) Buy(i, cost);
        }
        GUI.enabled = true;
        GUILayout.Label($"Tempo de jogo: {(int)(Save.playSeconds / 60)} min");
        for (int i = 0; i < Save.sectorMinutes.Count; i++)
            GUILayout.Label($"Setor {i + 1} concluído em {Save.sectorMinutes[i]:0} min");
        GUI.enabled = Boss == null;
        if (GUILayout.Button("Nova escavação (refaz a mina)"))
        {
            menu = false;
            Lock(true);
            NewMine();
        }
        GUI.enabled = true;
        if (GUILayout.Button("Apagar save"))
        {
            File.Delete(SavePath);
            Save = new SaveData();
            foreach (var d in FindObjectsByType<Drone>(FindObjectsSortMode.None)) Destroy(d.gameObject);
            drones = 0;
            foreach (var m in FindObjectsByType<Machine>(FindObjectsSortMode.None)) Destroy(m.gameObject);
            foreach (var e in Enemy.All.ToArray()) Destroy(e.gameObject);
            if (Boss) Destroy(Boss.gameObject);
            Boss = null;
            Charge = 0;
            World.Build();
            Player.Respawn();
        }
        GUILayout.EndArea();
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
