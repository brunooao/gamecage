using UnityEngine;

// Cristal que sustenta o escudo do boss final.
public class Pylon : MonoBehaviour
{
    public float Health;

    public void Hurt(float damage)
    {
        Health -= damage;
        Game.I.HitMarker();
        if (Health > 0) return;
        Effects.Burst(transform.position, new Color(0.4f, 1f, 1f), 30, 7);
        Effects.Flash(transform.position, new Color(0.4f, 1f, 1f), 7);
        Game.I.Sound.Boom();
        gameObject.SetActive(false);
    }
}

public static class Arena
{
    // Cada guardião monta um campo diferente: coberturas param os projéteis.
    public static Transform Build(int tier)
    {
        var root = new GameObject("Arena").transform;
        var stone = new Color(0.16f, 0.17f, 0.26f);
        int count = new[] { 4, 6, 8, 5, 4 }[Mathf.Min(tier, 4)];
        for (int i = 0; i < count; i++)
        {
            float a = (i + 0.5f) * 2 * Mathf.PI / count + tier * 0.3f;
            var position = new Vector3(Mathf.Cos(a) * 12.5f, 0, Mathf.Sin(a) * 12.5f);
            // Nada em cima do ponto onde o jogador reaparece.
            if (Vector3.Distance(position, new Vector3(0, 0, -10)) < 4) continue;
            float height = tier % 2 == 0 ? 3 : 2 + (i % 3) * 2;
            Game.Shape(PrimitiveType.Cube, position + Vector3.up * height / 2, new Vector3(2, height, 2), stone, 0, root, Skin.Floor);
            Game.Shape(PrimitiveType.Cube, position + Vector3.up * (height + 0.1f), new Vector3(2.1f, 0.2f, 2.1f), new Color(0.8f, 0.2f, 0.5f), 0.7f, root);
        }
        return root;
    }

    public static Pylon[] Pylons(Transform root, float health)
    {
        var pylons = new Pylon[3];
        var places = new[] { new Vector3(14, 3, 14), new Vector3(-14, 5, 10), new Vector3(2, 4, 15) };
        for (int i = 0; i < pylons.Length; i++)
        {
            var go = Game.Shape(PrimitiveType.Cube, places[i], new Vector3(1.2f, 2.2f, 1.2f), new Color(0.4f, 1f, 1f), 1.2f, root);
            pylons[i] = go.AddComponent<Pylon>();
            pylons[i].Health = health;
        }
        return pylons;
    }
}
