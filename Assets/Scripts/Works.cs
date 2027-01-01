using UnityEngine;

// Obras dos distritos, no estilo tycoon: pare na plataforma, o minério escoa e a construção sobe.
public class Works : MonoBehaviour
{
    public const int Max = 4;
    public const float PadRadius = 1.6f, Seconds = 4; // tempo para pagar uma etapa inteira
    public static readonly int[] Costs = { 3000, 25000, 200000, 1500000 };
    public static readonly string[] Effects = { "+5% de valor do minério", "+8% de mineração", "+10% de velocidade das máquinas", "-7% de aquecimento" };

    public static int Level(int kind) => Game.I.Save.works[kind];
    public static int Cost(int kind) => Level(kind) < Max ? Mathf.RoundToInt(Costs[Level(kind)] * SkillTree.WorksPrice) : 0;

    public static float Value => 1 + 0.05f * Level(Districts.Shop);
    public static float Mining => 1 + 0.08f * Level(Districts.Workshop);
    public static float Machines => 1 + 0.1f * Level(Districts.Laboratory);
    public static float Heat => 1 - 0.07f * Level(Districts.Foundry);

    public static Vector3 Pad(int kind)
    {
        var station = Districts.Station(kind);
        var forward = station.normalized;
        return station - forward * 4 + new Vector3(forward.z, 0, -forward.x) * 4.5f;
    }

    // Plataforma sob os pés, ou -1.
    public static int Under(Vector3 p)
    {
        if (p.y < -1 || p.y > 3) return -1;
        for (int i = 0; i < 4; i++)
        {
            var d = p - Pad(i);
            d.y = 0;
            if (d.magnitude < PadRadius) return i;
        }
        return -1;
    }

    readonly Transform[] built = new Transform[4];
    readonly int[] shown = { -1, -1, -1, -1 };
    readonly Transform[] fills = new Transform[4];
    float leftover;
    int finished = -1; // depois de concluir, é preciso sair antes de pagar a próxima

    void Start()
    {
        for (int i = 0; i < 4; i++)
        {
            var color = Districts.Colors[i];
            Piece(transform, Pad(i) + Vector3.up * 0.04f, new Vector3(2.8f, 0.08f, 2.8f), color * 0.35f, 0.3f);
            // Coluna que enche conforme a etapa é paga.
            fills[i] = Piece(transform, Pad(i), new Vector3(0.3f, 0.1f, 0.3f), color, 1.3f);
        }
    }

    void Update()
    {
        var save = Game.I.Save;
        for (int i = 0; i < 4; i++)
        {
            if (shown[i] != save.works[i]) Raise(i);
            float part = Cost(i) > 0 ? save.worksPaid[i] / (float)Cost(i) : 0;
            float height = Mathf.Max(0.02f, part * 2.5f);
            fills[i].localScale = new Vector3(0.3f, height, 0.3f);
            fills[i].localPosition = Pad(i) + Vector3.up * (height / 2 + 0.08f);
        }

        if (Game.I.MenuOpen) return;
        int kind = Under(Game.I.Player.transform.position);
        if (kind != finished) finished = -1;
        if (kind < 0 || kind == finished || Level(kind) >= Max || save.ore <= 0) { leftover = 0; return; }
        leftover += Cost(kind) / Seconds * Time.deltaTime;
        int paid = Mathf.Min((int)leftover, Mathf.Max(0, Mathf.Min(save.ore, Cost(kind) - save.worksPaid[kind])));
        if (paid <= 0 && save.worksPaid[kind] < Cost(kind)) return;
        leftover -= paid;
        save.ore -= paid;
        save.worksPaid[kind] += paid;
        if (save.worksPaid[kind] < Cost(kind)) return;
        save.worksPaid[kind] = 0;
        save.works[kind]++;
        leftover = 0;
        finished = kind;
        Game.I.Announce($"OBRA CONCLUÍDA: {Effects[kind]}");
        Game.I.Sound.Sting();
    }

    // Uma torre no fundo do distrito para cada etapa, cada vez mais alta.
    void Raise(int kind)
    {
        shown[kind] = Game.I.Save.works[kind];
        if (built[kind]) Destroy(built[kind].gameObject);
        var root = built[kind] = new GameObject("Obra " + Districts.Names[kind]).transform;
        root.SetParent(transform, false);
        var forward = Districts.Station(kind).normalized;
        var side = new Vector3(forward.z, 0, -forward.x);
        var steel = new Color(0.33f, 0.36f, 0.46f);
        var color = Districts.Colors[kind];
        for (int t = 0; t < shown[kind]; t++)
        {
            var at = Districts.Station(kind) + forward * 4.6f + side * (-5.4f + t * 3.6f);
            float height = 4 + t * 1.5f;
            Piece(root, at + Vector3.up * height / 2, new Vector3(1.3f, height, 1.3f), steel, 0);
            Piece(root, at + Vector3.up * (height * 0.7f), new Vector3(1.45f, 0.18f, 1.45f), color, 1.2f);
            Piece(root, at + Vector3.up * (height + 0.6f), Vector3.one * 0.7f, color, 1.4f).localRotation = Quaternion.Euler(45, 0, 45);
        }
    }

    static Transform Piece(Transform parent, Vector3 at, Vector3 scale, Color color, float glow)
    {
        var piece = Game.Shape(PrimitiveType.Cube, at, scale, color, glow, parent);
        Destroy(piece.GetComponent<Collider>());
        return piece.transform;
    }
}
