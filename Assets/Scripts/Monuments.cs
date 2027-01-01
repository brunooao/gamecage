using System.Collections.Generic;
using UnityEngine;

// Um monumento em volta do poço para cada guardião vencido: a base conta a história da partida.
public class Monuments : MonoBehaviour
{
    const float Radius = 15.5f, RiseTime = 4, GemHeight = 8.1f, Depth = 10;
    static readonly Color[] Colors =
    {
        new Color(1f, 0.55f, 0.15f), new Color(0.3f, 0.8f, 1f), new Color(0.75f, 0.35f, 1f), new Color(0.35f, 1f, 0.5f),
        new Color(1f, 0.25f, 0.35f), new Color(1f, 0.9f, 0.3f), new Color(0.35f, 0.45f, 1f), new Color(1f, 1f, 1f),
    };

    class Monument
    {
        public Transform Root, Gem, Halo;
        public float Born;
    }

    readonly List<Monument> built = new List<Monument>();

    public int Count => built.Count;

    void Update()
    {
        int wanted = Mathf.Min(Game.I.Save.bossTier, Colors.Length);
        // Partida apagada: os monumentos vão junto.
        while (built.Count > wanted)
        {
            Destroy(built[built.Count - 1].Root.gameObject);
            built.RemoveAt(built.Count - 1);
        }
        while (built.Count < wanted) built.Add(Raise(built.Count));

        for (int i = 0; i < built.Count; i++)
        {
            var monument = built[i];
            float up = Mathf.Clamp01((Time.time - monument.Born) / RiseTime);
            var p = monument.Root.localPosition;
            monument.Root.localPosition = new Vector3(p.x, -Depth * (1 - up) * (1 - up), p.z);
            monument.Gem.localPosition = Vector3.up * (GemHeight + Mathf.Sin(Time.time * 1.3f + i) * 0.25f);
            monument.Halo.localRotation = Quaternion.Euler(0, -Time.time * 30 - i * 40, 0);
            monument.Gem.localRotation = Quaternion.Euler(45, Time.time * 45 + i * 40, 45);
        }
    }

    Monument Raise(int index)
    {
        float a = (index + 0.5f) * Mathf.PI / 4;
        var root = new GameObject("Monumento " + (index + 1)).transform;
        root.SetParent(transform, false);
        root.localPosition = new Vector3(Mathf.Cos(a) * Radius, -Depth, Mathf.Sin(a) * Radius);
        var color = Colors[index];
        var stone = new Color(0.36f, 0.38f, 0.45f);
        Piece(root, new Vector3(0, 0.25f, 0), new Vector3(2.4f, 0.5f, 2.4f), stone, 0);
        Piece(root, new Vector3(0, 0.7f, 0), new Vector3(1.8f, 0.4f, 1.8f), stone, 0);
        // Obelisco em três lances que afinam, com um anel aceso entre eles.
        float height = 0.9f;
        for (int tier = 0; tier < 3; tier++)
        {
            float width = 1.25f - tier * 0.28f;
            Piece(root, new Vector3(0, height + 0.9f, 0), new Vector3(width, 1.8f, width), stone, 0);
            Piece(root, new Vector3(0, height + 1.9f, 0), new Vector3(width + 0.14f, 0.16f, width + 0.14f), color, 1.2f);
            height += 2;
        }
        // Frisos acesos nas quatro faces: na base e subindo pelo primeiro lance.
        for (int side = 0; side < 4; side++)
        {
            var turn = Quaternion.Euler(0, side * 90, 0);
            var strip = Piece(root, turn * new Vector3(0, 0.25f, 1.21f), new Vector3(1.8f, 0.1f, 0.04f), color, 1.2f);
            strip.transform.localRotation = turn;
            var rune = Piece(root, turn * new Vector3(0, 1.8f, 0.64f), new Vector3(0.14f, 1.2f, 0.04f), color, 1.2f);
            rune.transform.localRotation = turn;
        }
        var gem = Piece(root, new Vector3(0, GemHeight, 0), Vector3.one * 0.95f, color, 1.4f).transform;
        // Estilhaços girando em volta da joia.
        var halo = new GameObject("Halo").transform;
        halo.SetParent(root, false);
        halo.localPosition = new Vector3(0, GemHeight, 0);
        for (int i = 0; i < 6; i++)
        {
            var at = Quaternion.Euler(0, i * 60, 0) * new Vector3(0, i % 2 * 0.3f - 0.15f, 1.35f);
            Piece(halo, at, new Vector3(0.14f, 0.42f, 0.14f), color, 1.2f);
        }

        var beam = new GameObject("Feixe").AddComponent<LineRenderer>();
        beam.transform.SetParent(root, false);
        beam.sharedMaterial = Game.Beam(color * 0.5f);
        var foot = new Vector3(root.position.x, 0, root.position.z); // o feixe já nasce no lugar final
        beam.positionCount = 2;
        beam.SetPosition(0, foot + Vector3.up * (GemHeight + 0.7f));
        beam.SetPosition(1, foot + Vector3.up * 40);
        beam.widthMultiplier = 0.22f;
        return new Monument { Root = root, Gem = gem, Halo = halo, Born = Time.time };
    }

    static GameObject Piece(Transform parent, Vector3 at, Vector3 scale, Color color, float glow)
    {
        var piece = Game.Shape(PrimitiveType.Cube, Vector3.zero, scale, color, glow, parent, Skin.Rock);
        Destroy(piece.GetComponent<Collider>());
        piece.transform.localPosition = at;
        return piece;
    }
}
