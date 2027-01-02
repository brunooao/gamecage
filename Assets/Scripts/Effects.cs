using System.Collections.Generic;
using UnityEngine;

// Estilhaços e clarões reaproveitados, sem criar física para cada pedaço.
public class Effects : MonoBehaviour
{
    class Chunk
    {
        public Transform View;
        public Vector3 Velocity, Spin;
        public float Life, Size;
        public bool Rise;
    }

    const int Limit = 220;
    static Effects instance;
    readonly List<Chunk> chunks = new List<Chunk>();
    Light flash;
    int next;

    static Effects I
    {
        get
        {
            if (!instance) instance = new GameObject("Efeitos").AddComponent<Effects>();
            return instance;
        }
    }

    public static int Alive
    {
        get
        {
            int count = 0;
            if (instance)
                foreach (var chunk in instance.chunks)
                    if (chunk.View.gameObject.activeSelf) count++;
            return count;
        }
    }

    public static void Burst(Vector3 position, Color color, int count, float speed = 5, float size = 0.16f)
    {
        if (Settings.S.particles < 2) count = Mathf.Max(1, count * (Settings.S.particles + 1) / 3);
        for (int i = 0; i < count; i++) I.Emit(position, color, speed, size);
    }

    // Fumaça das refinarias: cubinhos escuros que sobem e somem.
    public static void Smoke(Vector3 position)
    {
        for (int i = 0; i < 3; i++)
        {
            I.Emit(position, new Color(0.25f, 0.23f, 0.25f), 0.5f, 0.14f);
            var chunk = I.last;
            chunk.Velocity = Vector3.up * Random.Range(0.6f, 1.1f) + Random.insideUnitSphere * 0.2f;
            chunk.Rise = true;
            chunk.Life = 1.4f;
        }
    }

    Chunk last;

    public static void Flash(Vector3 position, Color color, float intensity)
    {
        var effects = I;
        if (!effects.flash)
        {
            effects.flash = new GameObject("Clarão").AddComponent<Light>();
            effects.flash.type = LightType.Point;
            effects.flash.range = 9;
        }
        effects.flash.transform.position = position;
        effects.flash.color = color;
        effects.flash.intensity = Settings.S.reduceFlashes ? intensity * 0.25f : intensity;
    }

    void Emit(Vector3 position, Color color, float speed, float size)
    {
        Chunk chunk;
        if (chunks.Count < Limit)
        {
            var go = Game.Shape(PrimitiveType.Cube, position, Vector3.one, color, 0.6f, transform);
            Destroy(go.GetComponent<Collider>());
            go.GetComponent<MeshFilter>().sharedMesh = Models.Shard();
            Models.NoShadow(go.transform);
            chunk = new Chunk { View = go.transform };
            chunks.Add(chunk);
        }
        else
        {
            // Cheio: recicla o mais antigo.
            chunk = chunks[next];
            next = (next + 1) % Limit;
        }
        last = chunk;
        chunk.Rise = false;
        chunk.View.gameObject.SetActive(true);
        chunk.View.GetComponent<Renderer>().sharedMaterial = Game.Paint(color, 0.6f);
        chunk.View.position = position + Random.insideUnitSphere * 0.3f;
        chunk.Velocity = Random.insideUnitSphere * speed + Vector3.up * speed * 0.5f;
        chunk.Spin = Random.insideUnitSphere * 600;
        chunk.Size = size * Random.Range(0.6f, 1.4f);
        chunk.Life = Random.Range(0.45f, 0.9f);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (flash) flash.intensity = Mathf.MoveTowards(flash.intensity, 0, 14 * dt);
        foreach (var chunk in chunks)
        {
            if (chunk.Life <= 0) continue;
            chunk.Life -= dt;
            if (chunk.Life <= 0)
            {
                chunk.View.gameObject.SetActive(false);
                continue;
            }
            if (!chunk.Rise) chunk.Velocity += Vector3.down * 16 * dt;
            chunk.View.position += chunk.Velocity * dt;
            chunk.View.Rotate(chunk.Spin * dt, chunk.Spin.magnitude * dt);
            chunk.View.localScale = Vector3.one * chunk.Size * Mathf.Clamp01(chunk.Life * 2.5f);
        }
    }
}
