using System.IO;
using UnityEngine;

[System.Serializable]
public class SaveData
{
    public int version = 1;
    public int ore;
    public int laser, radius, mobility, drones, health;
    public int bossTier;
}

public class Game : MonoBehaviour
{
    public static Game I;
    public SaveData Save = new SaveData();
    public Player Player;
    public Boss Boss;
    public World World;
    public float Charge;
    bool menu;
    int drones;
    AudioSource audioSource;
    AudioClip mineSound, hurtSound, upgradeSound;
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
        sun.transform.rotation = Quaternion.Euler(55, -30, 0);
        RenderSettings.ambientLight = new Color(0.3f, 0.35f, 0.5f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.03f, 0.05f, 0.08f);
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.015f;

        audioSource = gameObject.AddComponent<AudioSource>();
        mineSound = Tone(180, 0.07f);
        hurtSound = Tone(70, 0.2f);
        upgradeSound = Tone(660, 0.18f);

        World = new GameObject("World").AddComponent<World>();
        Player = new GameObject("Player").AddComponent<Player>();
    }

    void Start()
    {
        while (drones < Save.drones) AddDrone();
        Lock(true);
    }

    void Update()
    {
        if (Controls.Menu) { menu = !menu; Lock(!menu); }
        if (Controls.Boss && Charge >= 1 && Boss == null) SummonBoss();
    }

    void SummonBoss()
    {
        Charge = 0;
        Boss = new GameObject("Boss").AddComponent<Boss>();
    }

    public void BossDefeated()
    {
        Save.bossTier++;
        Save.ore += 100 * Save.bossTier;
        Boss = null;
        World.Build();
        Player.Respawn();
        Persist();
    }

    void AddDrone() => new GameObject("Drone").AddComponent<Drone>().Index = drones++;

    public void Persist() => File.WriteAllText(SavePath, JsonUtility.ToJson(Save));

    void OnApplicationQuit() => Persist();

    public static void Lock(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    public bool MenuOpen => menu;

    public void PlayMine() => audioSource.PlayOneShot(mineSound, 0.3f);
    public void PlayHurt() => audioSource.PlayOneShot(hurtSound, 0.6f);

    static AudioClip Tone(float hz, float seconds)
    {
        const int rate = 22050;
        var data = new float[(int)(rate * seconds)];
        for (int i = 0; i < data.Length; i++)
            data[i] = Mathf.Sin(2 * Mathf.PI * hz * i / rate) * (1f - (float)i / data.Length);
        var clip = AudioClip.Create("tone", data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    public static GameObject Shape(PrimitiveType type, Vector3 pos, Vector3 scale, Color color, float glow = 0, Transform parent = null)
    {
        var go = GameObject.CreatePrimitive(type);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        var mat = new Material(Resources.Load<Shader>("Flat"));
        mat.color = color;
        mat.SetFloat("_Glow", glow);
        go.GetComponent<Renderer>().material = mat;
        return go;
    }

    void OnGUI()
    {
        float w = Screen.width, h = Screen.height;
        GUI.Label(new Rect(w / 2 - 4, h / 2 - 10, 20, 20), "+");
        GUI.Box(new Rect(10, 10, 260, 70), $"Vida {Mathf.CeilToInt(Player.Health)}/{Player.MaxHealth}\nMinério {Save.ore}   Tier {Save.bossTier + 1}\nTAB: upgrades");
        string boss = Boss != null ? $"GUARDIÃO {Mathf.CeilToInt(Boss.Health)}" : Charge >= 1 ? "Aperte B para invocar o boss" : $"Carga do boss {(int)(Charge * 100)}%";
        GUI.Box(new Rect(w / 2 - 150, 10, 300, 25), boss);
        if (!menu)
        {
            GUI.Label(new Rect(10, h - 30, w - 20, 25), "WASD andar | Shift correr | Espaço pular | Ctrl deslizar | Q dash | Botão direito gancho | Tab upgrades");
            return;
        }

        GUILayout.BeginArea(new Rect(w / 2 - 180, h / 2 - 120, 360, 260), GUI.skin.box);
        int[] levels = { Save.laser, Save.radius, Save.mobility, Save.drones, Save.health };
        for (int i = 0; i < Names.Length; i++)
        {
            int cost = 20 * (levels[i] + 1) * (levels[i] + 1);
            GUI.enabled = Save.ore >= cost;
            if (GUILayout.Button($"{Names[i]}  nv {levels[i]}  ({cost})", GUILayout.Height(32))) Buy(i, cost);
        }
        GUI.enabled = true;
        if (GUILayout.Button("Apagar save"))
        {
            File.Delete(SavePath);
            Save = new SaveData();
            foreach (var d in FindObjectsByType<Drone>(FindObjectsSortMode.None)) Destroy(d.gameObject);
            drones = 0;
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
        audioSource.PlayOneShot(upgradeSound, 0.5f);
        Persist();
    }
}
