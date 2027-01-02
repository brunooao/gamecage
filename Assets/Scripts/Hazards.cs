using UnityEngine;

// Desabamentos (do 2º setor em diante) e gêiseres de magma (do 4º): sempre avisam antes.
public class Hazards : MonoBehaviour
{
    float timer = 15;

    void Update()
    {
        if (Game.I.MenuOpen || Game.I.Boss || Sector.Index < 1) return;
        var player = Game.I.Player.transform.position;
        if (player.y > -5) return;
        timer -= Time.deltaTime;
        if (timer > 0) return;
        bool geyser = Sector.Index >= 3 && Random.value < 0.5f;
        timer = 14 - Sector.Index * 1.5f;

        var marker = Game.Shape(PrimitiveType.Cylinder, player + Vector3.down * 0.85f, new Vector3(2.4f, 0.03f, 2.4f),
            geyser ? new Color(1f, 0.4f, 0f) : Color.red, 1.4f);
        Destroy(marker.GetComponent<Collider>());
        var danger = marker.AddComponent<Danger>();
        danger.Geyser = geyser;
    }
}

public class Danger : MonoBehaviour
{
    public bool Geyser, FromBoss; // meteoro de guardião some junto com a luta
    float fuse = 1.3f;
    Transform rock;

    void Update()
    {
        if (FromBoss && !Game.I.Boss)
        {
            if (rock) Destroy(rock.gameObject);
            Destroy(gameObject);
            return;
        }
        if (Game.I.MenuOpen) return;
        fuse -= Time.deltaTime;
        if (!Geyser)
        {
            if (!rock)
            {
                var go = Game.Shape(PrimitiveType.Cube, transform.position, Vector3.one * 1.3f, new Color(0.25f, 0.2f, 0.18f), 0, null, Skin.Rock);
                Destroy(go.GetComponent<Collider>());
                go.GetComponent<MeshFilter>().sharedMesh = Models.Rock(Random.Range(0, 6));
                rock = go.transform;
            }
            rock.position = transform.position + Vector3.up * (0.6f + Mathf.Max(0, fuse) * 6);
        }
        if (fuse > 0) return;

        var color = Geyser ? new Color(1f, 0.45f, 0.05f) : new Color(0.35f, 0.3f, 0.25f);
        for (int i = 0; i < (Geyser ? 4 : 1); i++)
            Effects.Burst(transform.position + Vector3.up * i * 0.8f, color, 12, Geyser ? 7 : 4);
        if (Geyser) Effects.Flash(transform.position + Vector3.up, color, 7);
        var to = Game.I.Player.transform.position - transform.position;
        if (new Vector2(to.x, to.z).magnitude < 1.4f && Mathf.Abs(to.y) < 3) Game.I.Player.Hurt(15 + Sector.Index * 5);
        Game.I.Sound.BoomAt(transform.position);
        Destroy(gameObject);
    }

    void OnDestroy() { if (rock) Destroy(rock.gameObject); }
}
