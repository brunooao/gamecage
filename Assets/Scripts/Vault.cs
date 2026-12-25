using UnityEngine;

// Cofre: duas placas precisam de peso ao mesmo tempo. Uma fica no alto de um pilar
// (só o jogador chega) e a outra no chão (deixe uma máquina nela). Um cofre por setor.
public class Vault : MonoBehaviour
{
    static readonly Vector3 High = new Vector3(16, 6, 16), Low = new Vector3(12, 0, 13);
    Renderer highPlate, lowPlate, core;
    Material off, on;

    void Start()
    {
        var stone = new Color(0.14f, 0.16f, 0.24f);
        Game.Shape(PrimitiveType.Cube, new Vector3(High.x, High.y / 2, High.z), new Vector3(2.4f, High.y, 2.4f), stone, 0, transform);
        highPlate = Plate(High);
        lowPlate = Plate(Low);
        core = Game.Shape(PrimitiveType.Sphere, new Vector3(16, 1, 10), Vector3.one, new Color(1f, 0.8f, 0.2f), 1.2f, transform).GetComponent<Renderer>();
        off = highPlate.sharedMaterial;
        on = Game.Shape(PrimitiveType.Cube, Vector3.down * 100, Vector3.one, new Color(0.2f, 1f, 0.5f), 1f, transform).GetComponent<Renderer>().sharedMaterial;
    }

    Renderer Plate(Vector3 position) =>
        Game.Shape(PrimitiveType.Cube, position + Vector3.up * 0.05f, new Vector3(1.8f, 0.1f, 1.8f), new Color(0.8f, 0.2f, 0.2f), 0.5f, transform).GetComponent<Renderer>();

    static bool Near(Vector3 thing, Vector3 plate) =>
        Vector2.Distance(new Vector2(thing.x, thing.z), new Vector2(plate.x, plate.z)) < 1.2f && thing.y > plate.y - 0.2f && thing.y < plate.y + 2;

    static bool Weighted(Vector3 plate)
    {
        if (Near(Game.I.Player.transform.position, plate)) return true;
        foreach (var machine in Machine.All)
            if (Near(machine.transform.position, plate)) return true;
        return false;
    }

    void Update()
    {
        bool available = Game.I.Save.vaultsOpened <= Sector.Index;
        core.enabled = available;
        core.transform.Rotate(0, 60 * Time.deltaTime, 0);
        bool high = Weighted(High), low = Weighted(Low);
        highPlate.sharedMaterial = high ? on : off;
        lowPlate.sharedMaterial = low ? on : off;
        if (available && high && low && !Game.I.MenuOpen) Game.I.OpenVault();
    }
}
