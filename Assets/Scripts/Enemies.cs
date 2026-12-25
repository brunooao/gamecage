using System.Collections.Generic;
using UnityEngine;

// Vermes de rocha: atravessam a pedra e perseguem quem desce fundo.
public class Enemy : MonoBehaviour
{
    public static readonly List<Enemy> All = new List<Enemy>();
    public float Health;
    public int Level;
    float biteTimer;

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    void Update()
    {
        if (Game.I.MenuOpen) return;
        Vector3 to = Game.I.Player.transform.position - transform.position;
        biteTimer -= Time.deltaTime;
        if (to.magnitude > 1f) transform.position += to.normalized * (1.8f + Level * 0.4f) * Time.deltaTime;
        else if (biteTimer <= 0) { biteTimer = 1; Game.I.Player.Hurt(8 + Level * 4); }
        // De volta à superfície, os vermes desistem.
        if (Game.I.Player.transform.position.y > 0.5f) Destroy(gameObject);
    }

    public void Hurt(float damage)
    {
        if (Health <= 0) return;
        Health -= damage;
        if (Health > 0) return;
        Game.I.Save.ore += 10 * (Level + 1);
        World.Burst(transform.position, new Color(1f, 0.3f, 0.5f), 12);
        Destroy(gameObject);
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
        var body = Game.Shape(PrimitiveType.Sphere, position, Vector3.one * 0.7f, new Color(1f, 0.2f, 0.45f), 0.8f);
        var enemy = body.AddComponent<Enemy>();
        enemy.Level = level;
        enemy.Health = 30 * (level + 1) * (1 + Game.I.Save.bossTier * 0.4f);
    }
}
