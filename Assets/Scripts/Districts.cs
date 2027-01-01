using UnityEngine;

// Quatro áreas além das muralhas, cada uma atrás de um portão. Lá dentro, E abre a tela do lugar.
public class Districts : MonoBehaviour
{
    public const int Shop = 0, Workshop = 1, Laboratory = 2, Foundry = 3;
    public const float Gate = 7, Depth = 14, Width = 16, Reach = 4, Discount = 0.85f;
    public static readonly string[] Names = { "LOJA", "OFICINA", "LABORATÓRIO", "PROTÓTIPOS" };
    public static readonly string[] Hints = { "upgrades 15% mais baratos", "calibragem 15% mais barata", "pesquisas permanentes", "upgrades únicos" };
    public static readonly Color[] Colors = { new Color(1f, 0.6f, 0.15f), new Color(0.25f, 0.7f, 1f), new Color(0.3f, 1f, 0.45f), new Color(0.75f, 0.35f, 1f) };
    static readonly Vector3[] Out = { new Vector3(1, 0, 0), new Vector3(-1, 0, 0), new Vector3(0, 0, 1), new Vector3(0, 0, -1) };

    static float wall;
    readonly Transform[] icons = new Transform[4];
    readonly GameObject[] barriers = new GameObject[4];

    public static Vector3 Station(int kind) => Out[kind] * (wall + 8);

    // Qual balcão está ao alcance, ou -1.
    public static int Near(Vector3 p)
    {
        if (wall <= 0 || p.y < -1 || p.y > 5) return -1;
        for (int i = 0; i < 4; i++)
        {
            var d = p - Station(i);
            d.y = 0;
            if (d.magnitude < Reach) return i;
        }
        return -1;
    }

    public static void Build(Transform parent, float wallAt)
    {
        wall = wallAt;
        var root = new GameObject("Distritos").AddComponent<Districts>();
        root.transform.SetParent(parent, false);
        for (int i = 0; i < 4; i++) root.Raise(i);
        root.gameObject.AddComponent<Works>();
    }

    void Raise(int kind)
    {
        var forward = Out[kind];
        var side = new Vector3(forward.z, 0, -forward.x);
        var color = Colors[kind];
        var floor = new Color(0.17f, 0.19f, 0.26f);
        var steel = new Color(0.3f, 0.33f, 0.42f);

        // Chão, três paredes e o tapete de luz que leva do portão ao balcão.
        Box(forward * (wall + Depth / 2) + Vector3.down * 0.5f, forward, Width, 1, Depth, floor, 0, Skin.Floor);
        Box(forward * (wall + Depth) + Vector3.up * 3, forward, Width + 1, 8, 1, floor * 1.3f, 0, Skin.Floor);
        foreach (int s in new[] { -1, 1 })
        {
            Box(forward * (wall + Depth / 2) + side * (s * Width / 2) + Vector3.up * 3, forward, 1, 8, Depth, floor * 1.3f, 0, Skin.Floor);
            Deco(Box(forward * (wall + 3) + side * (s * 1.6f) + Vector3.up * 0.03f, forward, 0.18f, 0.04f, 6, color, 0.9f));
            // Pilares do portão, altos o bastante para serem vistos do outro lado do pátio.
            var post = forward * wall + side * (s * (Gate / 2 + 0.3f));
            Box(post + Vector3.up * 5, forward, 0.8f, 10, 1.4f, steel, 0);
            Deco(Box(post - forward * 0.75f + Vector3.up * 4.5f, forward, 0.16f, 8, 0.08f, color, 1.3f));
        }
        Deco(Box(forward * wall + Vector3.up * 9.6f, forward, Gate + 1.6f, 0.7f, 0.9f, color, 1.1f));

        var at = Station(kind);
        // Balcão na frente e cobertura sobre ele.
        Box(at + forward * 1.4f + Vector3.up * 0.55f, forward, 4.5f, 1.1f, 1, steel, 0);
        Deco(Box(at + forward * 0.88f + Vector3.up * 0.9f, forward, 4.3f, 0.12f, 0.05f, color, 1.2f));
        foreach (int s in new[] { -1, 1 })
            Box(at + forward * 3 + side * (s * 2.8f) + Vector3.up * 2, forward, 0.35f, 4, 0.35f, steel, 0);
        Deco(Box(at + forward * 2.2f + Vector3.up * 4.15f, forward, 6.4f, 0.3f, 2.8f, color * 0.55f, 0.25f));

        // Enfeites que dizem o que o lugar faz.
        foreach (int s in new[] { -1, 1 })
        {
            var spot = at + forward * 2.5f + side * (s * 4.8f);
            if (kind == Shop)
            {
                Box(spot + Vector3.up * 0.6f, forward, 1.2f, 1.2f, 1.2f, new Color(0.45f, 0.3f, 0.16f), 0, Skin.Rock);
                Box(spot + Vector3.up * 1.6f + side * 0.2f, forward, 0.8f, 0.8f, 0.8f, new Color(0.5f, 0.34f, 0.18f), 0, Skin.Rock);
            }
            else if (kind == Workshop)
            {
                Box(spot + Vector3.up * 0.3f, forward, 1.4f, 0.6f, 1.4f, steel, 0);
                Box(spot + Vector3.up * 1.6f, forward, 0.4f, 2, 0.4f, steel, 0);
                Box(spot + Vector3.up * 2.7f - side * (s * 0.8f), forward, 2, 0.35f, 0.35f, color * 0.7f, 0.2f);
            }
            else if (kind == Laboratory)
            {
                Box(spot + Vector3.up * 0.2f, forward, 1.4f, 0.4f, 1.4f, steel, 0);
                var tank = Game.Shape(PrimitiveType.Cylinder, spot + Vector3.up * 1.5f, new Vector3(1, 1.1f, 1), color * 0.6f, 0.8f, transform);
                Box(spot + Vector3.up * 2.75f, forward, 1.3f, 0.25f, 1.3f, steel, 0);
            }
            else
            {
                Box(spot + Vector3.up * 0.4f, forward, 1.3f, 0.8f, 1.3f, steel, 0);
                var crystal = Deco(Box(spot + Vector3.up * 1.7f, forward, 0.7f, 0.7f, 0.7f, color, 1.2f));
                crystal.transform.localRotation = Quaternion.Euler(45, 0, 45);
            }
        }

        // Símbolo girando acima do balcão.
        icons[kind] = Deco(Box(at + forward * 1.4f + Vector3.up * 2.8f, forward, 0.7f, 0.7f, 0.7f, color, 1.4f)).transform;

        var light = new GameObject("Luz do distrito").AddComponent<Light>();
        light.type = LightType.Point;
        light.range = 14;
        light.intensity = 1.7f;
        light.color = color;
        light.transform.SetParent(transform, false);
        light.transform.localPosition = at + Vector3.up * 3;

        // Fecha o portão durante a luta: nada de atirar no guardião de dentro da loja.
        barriers[kind] = Box(forward * wall + Vector3.up * 4.5f, forward, Gate, 9, 0.25f, color * 0.5f, 0.6f);
        barriers[kind].SetActive(false);
    }

    void Update()
    {
        var p = Game.I.Player.transform.position;
        bool fighting = Game.I.Boss != null && Mathf.Abs(p.x) < wall - 1 && Mathf.Abs(p.z) < wall - 1;
        for (int i = 0; i < 4; i++)
        {
            if (barriers[i].activeSelf != fighting) barriers[i].SetActive(fighting);
            icons[i].localRotation = Quaternion.Euler(45, Time.time * 60 + i * 20, 45);
        }
    }

    // Caixa alinhada ao distrito: largura de lado, altura, profundidade para fora.
    GameObject Box(Vector3 at, Vector3 forward, float width, float height, float depth, Color color, float glow, Skin skin = Skin.Metal)
    {
        var size = Mathf.Abs(forward.z) > 0.5f ? new Vector3(width, height, depth) : new Vector3(depth, height, width);
        return Game.Shape(PrimitiveType.Cube, at, size, color, glow, transform, skin);
    }

    static GameObject Deco(GameObject piece)
    {
        Object.Destroy(piece.GetComponent<Collider>());
        return piece;
    }
}
