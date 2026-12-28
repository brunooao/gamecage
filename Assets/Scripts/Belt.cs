using System.Collections.Generic;
using UnityEngine;

// Esteiras: a perfuratriz lança o minério nelas. Na refinaria ele vale o dobro;
// no fim de uma linha sem refinaria, 25% a mais. Também carregam o jogador.
public static class Belts
{
    public static readonly Vector3[] Directions = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };

    public static int Facing(Vector3 forward) =>
        Mathf.Abs(forward.x) > Mathf.Abs(forward.z) ? (forward.x > 0 ? 1 : 3) : (forward.z > 0 ? 0 : 2);

    public static Vector3 Snap(Vector3 point) => new Vector3(Mathf.Floor(point.x) + 0.5f, point.y, Mathf.Floor(point.z) + 0.5f);

    static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

    // Esteira que ocupa o ponto, se houver.
    public static Machine At(Vector3 point, float reach = 0.6f)
    {
        Machine best = null;
        foreach (var machine in Machine.All)
        {
            if (machine.Data.kind != Machine.Belt) continue;
            float distance = Flat(machine.transform.position, point);
            if (distance < reach && Mathf.Abs(machine.transform.position.y - point.y) < 2.5f) { best = machine; reach = distance; }
        }
        return best;
    }

    // A perfuratriz alcança esteiras a até 6 m na horizontal, em qualquer altura.
    public static Machine Intake(Vector3 drill)
    {
        Machine best = null;
        float reach = 6;
        foreach (var machine in Machine.All)
        {
            if (machine.Data.kind != Machine.Belt) continue;
            float distance = Flat(machine.transform.position, drill);
            if (distance < reach) { best = machine; reach = distance; }
        }
        return best;
    }

    public static Machine RefineryNear(Vector3 point)
    {
        foreach (var machine in Machine.All)
            if (machine.Data.kind == Machine.Refinery && Flat(machine.transform.position, point) < 1.4f && Mathf.Abs(machine.transform.position.y - point.y) < 2.5f) return machine;
        return null;
    }
}

public class BeltItem : MonoBehaviour
{
    public static readonly List<BeltItem> All = new List<BeltItem>();
    public int Value;
    Machine belt;
    Vector3 goal, start;
    float throwTime = 1, age;

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    static readonly Stack<BeltItem> pool = new Stack<BeltItem>();

    // Reaproveita os cubos entregues: criar e destruir a toda hora gera engasgos.
    public static BeltItem Get(Vector3 position, Color color, float glow)
    {
        while (pool.Count > 0)
        {
            var old = pool.Pop();
            if (!old) continue;
            old.transform.position = position;
            old.GetComponent<Renderer>().sharedMaterial = Game.Paint(color, glow);
            old.gameObject.SetActive(true);
            return old;
        }
        var cube = Game.Shape(PrimitiveType.Cube, position, Vector3.one * 0.28f, color, glow);
        Destroy(cube.GetComponent<Collider>());
        Models.NoShadow(cube.transform);
        return cube.AddComponent<BeltItem>();
    }

    public void Launch(Vector3 from, Machine target)
    {
        age = 0;
        belt = target;
        start = from;
        throwTime = 0;
    }

    void Update()
    {
        if (Game.I.MenuOpen) return;
        // Em circuito fechado o item seria eterno: entrega depois de um tempo.
        age += Time.deltaTime;
        if (!belt || age > 60) { Deliver(1); return; }
        var top = belt.transform.position + Vector3.up * 0.12f;
        if (throwTime < 1)
        {
            // Arco da perfuratriz até a esteira.
            throwTime += Time.deltaTime * 1.6f;
            transform.position = Vector3.Lerp(start, top, Mathf.Clamp01(throwTime)) + Vector3.up * Mathf.Sin(Mathf.Clamp01(throwTime) * Mathf.PI) * 2;
            if (throwTime >= 1) goal = top + Belts.Directions[belt.Data.direction];
            return;
        }
        float speed = (belt.Powered ? 4 : 2) * (1 + 0.5f * Research.Level(Research.Logistics));
        transform.position = Vector3.MoveTowards(transform.position, goal, speed * Time.deltaTime);
        if (Vector3.Distance(transform.position, goal) > 0.05f) return;

        if (Belts.RefineryNear(goal)) { Deliver(2); return; }
        var next = Belts.At(goal);
        if (!next || next == belt) { Deliver(1.25f); return; }
        belt = next;
        goal = belt.transform.position + Vector3.up * 0.12f + Belts.Directions[belt.Data.direction];
    }

    void Deliver(float multiplier)
    {
        int gain = Mathf.RoundToInt(Value * multiplier);
        Game.I.Save.ore += gain;
        Meter.Add(Meter.Ore, gain);
        if (multiplier > 1) Game.I.Popup(transform.position, $"+{gain}", multiplier >= 2 ? new Color(1f, 0.4f, 0.8f) : Color.white);
        Value = 0;
        gameObject.SetActive(false);
        pool.Push(this);
    }
}
