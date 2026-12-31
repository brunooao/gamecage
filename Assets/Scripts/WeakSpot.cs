using UnityEngine;

// Ponto fraco: nos blocos duros surge um brilho na face. Acertar nele bate três vezes mais forte
// e o brilho pula para outro lugar, então minerar bem pede mira, não só segurar o botão.
public class WeakSpot : MonoBehaviour
{
    public const float Bonus = 3, Aim = 0.2f;
    Vector3Int cell;
    Vector3 face;
    float seen = -9;
    Renderer view;

    public Vector3 Point => transform.position;
    public bool Visible => view.enabled;

    public static WeakSpot Create()
    {
        var body = Game.Shape(PrimitiveType.Cube, Vector3.zero, Vector3.one * 0.13f, new Color(1f, 0.95f, 0.6f), 1.8f);
        Destroy(body.GetComponent<Collider>());
        var spot = body.AddComponent<WeakSpot>();
        spot.view = body.GetComponent<Renderer>();
        spot.view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        spot.view.enabled = false;
        return spot;
    }

    // Um tiro do laser num bloco: devolve o multiplicador de dano.
    public float Strike(Block block, Vector3 point, Vector3 normal, float damage)
    {
        seen = Time.time;
        // Bloco que cai em menos de três tiros não precisa de mira.
        if (Game.I.World.HealthOf(block.Cell) < damage * Progression.Mining * 3 || Game.I.World.IsSealed(block.Cell))
        {
            view.enabled = false;
            return 1;
        }
        if (!view.enabled || block.Cell != cell || normal != face)
        {
            Move(block, normal);
            return 1;
        }
        if ((point - transform.position).magnitude > Aim) return 1;
        Effects.Burst(transform.position, new Color(1f, 0.95f, 0.6f), 10, 4, 0.06f);
        Game.I.Sound.Click();
        Move(block, normal);
        return Bonus;
    }

    void Move(Block block, Vector3 normal)
    {
        cell = block.Cell;
        face = normal;
        // Dois eixos no plano da face.
        var side = Mathf.Abs(normal.y) > 0.5f ? Vector3.right : new Vector3(normal.z, 0, -normal.x);
        var up = Mathf.Abs(normal.y) > 0.5f ? Vector3.forward : Vector3.up;
        transform.position = block.transform.position + normal * 0.52f
            + side * Random.Range(-0.32f, 0.32f) + up * Random.Range(-0.32f, 0.32f);
        view.enabled = true;
    }

    void Update()
    {
        if (!view.enabled) return;
        transform.rotation = Quaternion.Euler(45, Time.time * 160, 45);
        transform.localScale = Vector3.one * (0.13f + Mathf.Sin(Time.time * 9) * 0.025f);
        if (Time.time - seen > 0.35f || !Game.I.World.Has(cell)) view.enabled = false;
    }
}
