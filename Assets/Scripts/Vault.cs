using System.Collections.Generic;
using UnityEngine;

// Alvo que fica aceso por alguns segundos depois de levar um tiro.
public class Switch : MonoBehaviour
{
    public float Duration, Lit;

    public void Activate()
    {
        if (Lit <= 0) Game.I.Sound.Click();
        Lit = Duration;
    }
}

// Cofre: um puzzle diferente em cada setor. Todas as placas pesadas e todos os alvos
// acesos ao mesmo tempo abrem o cofre (um módulo extra por setor).
public class Vault : MonoBehaviour
{
    readonly List<(Vector3 position, Renderer view)> plates = new List<(Vector3, Renderer)>();
    readonly List<(Switch target, Renderer view)> switches = new List<(Switch, Renderer)>();
    Transform root, core;
    readonly Transform[] rings = new Transform[2];
    int built = -1;

    static readonly string[] Hints =
    {
        "Duas placas, um peso em cada",
        "Duas torres de pedra: de cima de uma, alcance a outra",
        "Três placas: máquinas são peso",
        "Três alvos: acenda todos antes que apaguem",
        "O último selo: placas e alvos juntos",
    };

    public string Hint => Game.I.Save.vaultsOpened <= Sector.Index ? "COFRE: " + Hints[Mathf.Min(Sector.Index, Hints.Length - 1)] : "";

    void Build()
    {
        if (root) Destroy(root.gameObject);
        plates.Clear();
        switches.Clear();
        built = Sector.Index;
        root = new GameObject("Peças do cofre").transform;
        root.SetParent(transform, false);
        core = Game.Shape(PrimitiveType.Sphere, new Vector3(16, 1.2f, 10), Vector3.one, new Color(1f, 0.8f, 0.2f), 1.2f, root).transform;
        // Dois anéis de fragmentos girando em eixos diferentes marcam o prêmio de longe.
        for (int r = 0; r < rings.Length; r++)
        {
            rings[r] = new GameObject("Anel").transform;
            rings[r].SetParent(core, false);
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI / 5, radius = 0.85f + r * 0.25f;
                var bit = Game.Shape(PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius), Vector3.one * 0.12f,
                    r == 0 ? new Color(1f, 0.95f, 0.6f) : new Color(1f, 0.55f, 0.15f), 1.5f, rings[r]);
                Destroy(bit.GetComponent<Collider>());
            }
        }

        switch (built)
        {
            case 0:
                Tower(16, 16, 6);
                Plate(new Vector3(14, 0, 13));
                break;
            case 1:
                Tower(16, 16, 7);
                Tower(16, 11.5f, 5);
                break;
            case 2:
                Tower(16, 16, 8);
                Plate(new Vector3(14, 0, 13));
                Plate(new Vector3(-15, 0, 14));
                break;
            case 3:
                Target(new Vector3(17, 7, 17), 4);
                Target(new Vector3(-17, 4, -17), 4);
                Target(new Vector3(-17, 9, 17), 4);
                break;
            default:
                Tower(16, 16, 9);
                Plate(new Vector3(14, 0, 13));
                Target(new Vector3(-17, 9, 17), 5);
                Target(new Vector3(-14, 6, -9), 5);
                break;
        }
    }

    // Pilar com uma placa no topo.
    void Tower(float x, float z, float height)
    {
        Game.Shape(PrimitiveType.Cube, new Vector3(x, height / 2, z), new Vector3(2.4f, height, 2.4f), new Color(0.14f, 0.16f, 0.24f), 0, root);
        Plate(new Vector3(x, height, z));
    }

    void Plate(Vector3 position)
    {
        var view = Game.Shape(PrimitiveType.Cube, position + Vector3.up * 0.05f, new Vector3(1.8f, 0.1f, 1.8f), Color.red, 0.5f, root);
        plates.Add((position, view.GetComponent<Renderer>()));
    }

    void Target(Vector3 position, float duration)
    {
        var view = Game.Shape(PrimitiveType.Sphere, position, Vector3.one * 1.1f, Color.red, 0.5f, root);
        var target = view.AddComponent<Switch>();
        target.Duration = duration;
        switches.Add((target, view.GetComponent<Renderer>()));
    }

    static bool Near(Vector3 thing, Vector3 plate) =>
        Vector2.Distance(new Vector2(thing.x, thing.z), new Vector2(plate.x, plate.z)) < 1.2f && thing.y > plate.y - 0.2f && thing.y < plate.y + 2;

    static bool Weighted(Vector3 plate)
    {
        if (Near(Game.I.Player.transform.position, plate)) return true;
        foreach (var machine in Machine.All)
            if (machine.Data.kind != Machine.Belt && Near(machine.transform.position, plate)) return true;
        return false;
    }

    void Update()
    {
        if (built != Sector.Index) Build();
        bool available = Game.I.Save.vaultsOpened <= Sector.Index;
        core.gameObject.SetActive(available);
        core.localPosition = new Vector3(16, 1.3f + Mathf.Sin(Time.time * 2) * 0.2f, 10);
        for (int r = 0; r < rings.Length; r++)
            rings[r].localRotation = Quaternion.Euler(r == 0 ? 25 : -40, Time.time * (r == 0 ? 90 : -130), 0);

        bool solved = true;
        foreach (var (position, view) in plates)
        {
            bool on = Weighted(position);
            view.sharedMaterial = State(on);
            solved &= on;
        }
        foreach (var (target, view) in switches)
        {
            if (!Game.I.MenuOpen) target.Lit -= Time.deltaTime;
            view.sharedMaterial = State(target.Lit > 0);
            solved &= target.Lit > 0;
        }
        if (available && solved && !Game.I.MenuOpen) Game.I.OpenVault();
    }

    static Material State(bool on) => Game.Paint(on ? new Color(0.2f, 1f, 0.5f) : Color.red, on ? 1f : 0.5f);
}
