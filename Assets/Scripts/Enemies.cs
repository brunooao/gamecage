using System.Collections.Generic;
using UnityEngine;

// Vermes de rocha: atravessam a pedra e perseguem quem desce fundo.
public class Enemy : MonoBehaviour
{
    public static readonly List<Enemy> All = new List<Enemy>();
    public float Health;
    public int Level;
    public bool Spitter, Bomber, Splitter, Phantom;
    float blink = 4;
    float biteTimer, spitTimer = 3;

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    void Update()
    {
        if (Game.I.MenuOpen) return;
        Vector3 to = Game.I.Player.transform.position - transform.position;
        biteTimer -= Time.deltaTime;
        spitTimer -= Time.deltaTime;
        transform.LookAt(Game.I.Player.transform.position);
        // Espectros do Núcleo saltam para perto de tempos em tempos.
        blink -= Time.deltaTime;
        if (Phantom && blink <= 0 && to.magnitude > 4)
        {
            blink = 4;
            Effects.Burst(transform.position, new Color(0.7f, 0.4f, 1f), 10);
            transform.position += to * 0.6f;
            Effects.Burst(transform.position, new Color(0.7f, 0.4f, 1f), 10);
        }
        if (Spitter && spitTimer <= 0 && to.magnitude < 12)
        {
            spitTimer = 3;
            var shot = Game.Shape(PrimitiveType.Sphere, transform.position, Vector3.one * 0.3f, new Color(0.6f, 1f, 0.2f), 1f);
            Destroy(shot.GetComponent<Collider>());
            shot.AddComponent<Shot>().Velocity = to.normalized * 9;
        }
        float keep = Spitter ? 6 : 1;
        if (to.magnitude > keep) transform.position += to.normalized * (1.8f + Level * 0.4f) * Time.deltaTime;
        else if (Bomber && to.magnitude <= 1.3f) { Explode(); return; }
        else if (to.magnitude <= 1f && biteTimer <= 0) { biteTimer = 1; Game.I.Player.Hurt(8 + Level * 4); }
        // De volta à superfície, os vermes desistem.
        if (Game.I.Player.transform.position.y > 0.5f) Destroy(gameObject);
    }

    void Explode()
    {
        Game.I.Player.Hurt(28);
        Game.I.Sound.Boom();
        Effects.Flash(transform.position, new Color(1f, 0.5f, 0.1f), 8);
        Effects.Burst(transform.position, new Color(1f, 0.5f, 0.1f), 30, 7);
        Destroy(gameObject);
    }

    public void Hurt(float damage)
    {
        if (Health <= 0) return;
        Health -= damage;
        Game.I.HitMarker();
        // Recuo: o impacto empurra o verme.
        transform.position += (transform.position - Game.I.Player.transform.position).normalized * 0.25f;
        if (Health > 0) return;
        Game.I.Progress(Game.Kills, 1);
        Game.I.Save.kills++;
        Game.I.Save.ore += 10 * (Level + 1) * Sector.Current.ValueMultiplier;
        World.Burst(transform.position, new Color(1f, 0.3f, 0.5f), 12);
        if (Splitter) Split();
        Destroy(gameObject);
    }

    // Vermes de cristal viram dois pequenos e rápidos.
    void Split()
    {
        foreach (int s in new[] { -1, 1 })
        {
            var body = Game.Shape(PrimitiveType.Sphere, transform.position + Vector3.right * s * 0.6f, Vector3.one * 0.45f, new Color(0.3f, 0.9f, 1f), 0.9f);
            var small = body.AddComponent<Enemy>();
            small.Level = Level + 1;
            small.Health = 15 * (Level + 1) * Sector.Current.Hardness;
        }
    }
}

public class Spawner : MonoBehaviour
{
    float timer = 10;

    void Update()
    {
        if (Game.I.MenuOpen || Game.I.Boss) return;
        var player = Game.I.Player.transform.position;
        if (player.y > -5) return;
        timer -= Time.deltaTime;
        if (timer > 0) return;
        int level = Mathf.Clamp((int)(-player.y / World.LayerHeight), 0, 4);
        timer = 12 - level * 1.5f;
        if (Enemy.All.Count >= 3 + level) return;

        var position = player + Random.onUnitSphere * 7;
        float limit = World.Size / 2f - 1;
        position.x = Mathf.Clamp(position.x, -limit, limit);
        position.z = Mathf.Clamp(position.z, -limit, limit);
        position.y = Mathf.Clamp(position.y, -World.Depth + 1, -1);
        // Do setor 2 em diante há blindados; do 3 em diante, cuspidores.
        bool armored = Sector.Index >= 1 && Random.value < 0.25f;
        bool spitter = !armored && Sector.Index >= 2 && Random.value < 0.3f;
        // Abaixo de 16 m aparecem os explosivos: acerte antes que encostem.
        bool bomber = !armored && !spitter && level >= 2 && Random.value < 0.2f;
        // Geodo tem vermes que se dividem; o Núcleo, espectros.
        bool splitter = !armored && !spitter && !bomber && Sector.Index >= 2 && Random.value < 0.25f;
        bool phantom = !armored && !spitter && !bomber && !splitter && Sector.Index >= 4 && Random.value < 0.4f;
        var color = splitter ? new Color(0.3f, 0.9f, 1f) : phantom ? new Color(0.7f, 0.4f, 1f) : bomber ? new Color(1f, 0.55f, 0.05f) : armored ? new Color(0.55f, 0.6f, 0.7f) : spitter ? new Color(0.5f, 0.9f, 0.2f) : new Color(1f, 0.2f, 0.45f);
        var body = Game.Shape(armored ? PrimitiveType.Cube : PrimitiveType.Sphere, position, Vector3.one * (armored ? 1f : 0.7f), color, armored ? 0.15f : 0.5f, null, armored ? Skin.Metal : Skin.Rock);
        var enemy = body.AddComponent<Enemy>();
        if (!armored)
        {
            body.GetComponent<MeshFilter>().sharedMesh = Models.Rock(Random.Range(0, 6));
            // Espinhos nas costas.
            for (int i = 0; i < 5; i++)
            {
                var out_ = new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(0.3f, 1f), Random.Range(-1f, 0.2f)).normalized;
                var spine = Game.Shape(PrimitiveType.Cube, out_ * 0.45f, new Vector3(0.12f, 0.36f, 0.12f), color * 0.6f, 0.3f, body.transform);
                spine.transform.localRotation = Quaternion.FromToRotation(Vector3.up, out_);
                spine.GetComponent<MeshFilter>().sharedMesh = Models.Shard();
                Destroy(spine.GetComponent<Collider>());
            }
        }
        body.AddComponent<Tail>().Build(color);
        // Olhos, sempre voltados para onde o verme olha.
        foreach (int s in new[] { -1, 1 })
        {
            var eye = Game.Shape(PrimitiveType.Sphere, new Vector3(0.18f * s, 0.12f, 0.45f), Vector3.one * 0.17f, new Color(1f, 0.95f, 0.5f), 1.6f, body.transform);
            Destroy(eye.GetComponent<Collider>());
        }
        enemy.Level = level;
        enemy.Spitter = spitter;
        enemy.Bomber = bomber;
        enemy.Splitter = splitter;
        enemy.Phantom = phantom;
        enemy.Health = 30 * (level + 1) * Sector.Current.Hardness * (armored ? 3 : 1);
    }
}
