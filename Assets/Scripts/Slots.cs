using System.IO;
using UnityEngine;

// Três espaços de save. O primeiro é o arquivo de sempre, para ninguém perder o progresso.
public partial class Game
{
    public const int Slots = 3;

    static string PathOf(int slot) => Path.Combine(Application.persistentDataPath, slot == 0 ? "savegame.json" : $"savegame{slot + 1}.json");

    static bool HasSave(int slot) => File.Exists(PathOf(slot));

    // Ler o arquivo a cada quadro gastaria disco: a descrição é guardada até algo mudar.
    readonly string[] descriptions = new string[Slots];

    string Describe(int slot)
    {
        if (slot == Settings.S.slot) return $"Setor {Sector.Index + 1 + Sector.Endless}  ·  {(int)(Save.playSeconds / 60)} min";
        if (descriptions[slot] != null) return descriptions[slot];
        var data = HasSave(slot) ? Read(PathOf(slot)) : null;
        if (data == null) return descriptions[slot] = "vazio";
        return descriptions[slot] = $"Setor {data.bossTier + 1}  ·  {(int)(data.playSeconds / 60)} min  ·  {File.GetLastWriteTime(PathOf(slot)):dd/MM HH:mm}";
    }

    void CopyTo(int slot)
    {
        File.WriteAllText(PathOf(slot), JsonUtility.ToJson(Save));
        descriptions[slot] = null;
    }

    void Erase(int slot)
    {
        File.Delete(PathOf(slot));
        File.Delete(PathOf(slot) + ".bak");
        descriptions[slot] = null;
    }

    public void LoadSlot(int slot)
    {
        if (slot == Settings.S.slot || !HasSave(slot) || Boss != null) return;
        CollectBeltItems();
        Persist();
        descriptions[Settings.S.slot] = null;
        Settings.S.slot = slot;
        Settings.Save();
        Rebuild(Load());
    }

    // Troca o jogo inteiro por outro save: usado ao carregar um espaço e ao apagar.
    void Rebuild(SaveData data)
    {
        Shot.Clear();
        popups.Clear();
        scanTimer = 0;
        combo = 0;
        tip = -1;
        offer = null;
        won = false;
        foreach (var d in FindObjectsByType<Drone>(FindObjectsSortMode.None)) Destroy(d.gameObject);
        drones = 0;
        foreach (var item in BeltItem.All.ToArray()) Destroy(item.gameObject);
        foreach (var m in FindObjectsByType<Machine>(FindObjectsSortMode.None)) Destroy(m.gameObject);
        foreach (var e in Enemy.All.ToArray()) Destroy(e.gameObject);
        if (Boss) Destroy(Boss.gameObject);
        Boss = null;
        Save = data;
        Meter.Reset();
        World.Build();
        while (drones < Save.drones) AddDrone();
        foreach (var machine in Save.machines)
        {
            machine.position.y = Mathf.Max(machine.position.y, 0.2f);
            Spawn(machine);
        }
        Player.Cannon = false;
        Player.Respawn();
        Player.NewTool();
    }
}
