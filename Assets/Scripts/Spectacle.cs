using UnityEngine;

// Linhas de luz de vida curta para os protótipos: o raio do Arco e as ondas do Eco e da Nova.
public class Spectacle : MonoBehaviour
{
    const int Points = 33;
    LineRenderer line;
    Vector3 from, to;
    float born, life, radius;

    public static void Bolt(Vector3 from, Vector3 to) => Create(new Color(0.5f, 0.8f, 1f), 9, 0.25f, from, to, 0);
    public static void Ring(Vector3 center, Color color, float radius) => Create(color, Points, 0.45f, center, center, radius);

    static void Create(Color color, int points, float life, Vector3 from, Vector3 to, float radius)
    {
        var effect = new GameObject("Efeito").AddComponent<Spectacle>();
        effect.line = effect.gameObject.AddComponent<LineRenderer>();
        effect.line.sharedMaterial = Game.Beam(color);
        effect.line.positionCount = points;
        effect.from = from;
        effect.to = to;
        effect.life = life;
        effect.radius = radius;
        effect.born = Time.time;
        effect.Shape(0);
    }

    void Update()
    {
        float age = (Time.time - born) / life;
        if (age >= 1) Destroy(gameObject);
        else Shape(age);
    }

    void Shape(float age)
    {
        line.widthMultiplier = (radius > 0 ? 0.18f : 0.07f) * (1 - age);
        int last = line.positionCount - 1;
        for (int i = 0; i <= last; i++)
        {
            float t = i / (float)last;
            if (radius > 0)
            {
                // Anel que abre rápido e perde força.
                float a = t * Mathf.PI * 2, r = radius * Mathf.Pow(age, 0.5f);
                line.SetPosition(i, from + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r));
            }
            else
            {
                // Raio: treme a cada quadro, preso nas duas pontas.
                var jitter = i == 0 || i == last ? Vector3.zero : Random.insideUnitSphere * 0.25f;
                line.SetPosition(i, Vector3.Lerp(from, to, t) + jitter);
            }
        }
    }
}
