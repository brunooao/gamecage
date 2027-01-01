using System.Collections.Generic;
using UnityEngine;

// Um monumento em volta do poço para cada guardião vencido: a base conta a história da partida.
public class Monuments : MonoBehaviour
{
    const float Radius = 15.5f, RiseTime = 4;
    static readonly Color[] Colors =
    {
        new Color(1f, 0.55f, 0.15f), new Color(0.3f, 0.8f, 1f), new Color(0.75f, 0.35f, 1f), new Color(0.35f, 1f, 0.5f),
        new Color(1f, 0.25f, 0.35f), new Color(1f, 0.9f, 0.3f), new Color(0.35f, 0.45f, 1f), new Color(1f, 1f, 1f),
    };

    class Monument
    {
        public Transform Root, Gem;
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
            monument.Root.localPosition = new Vector3(p.x, -6 * (1 - up) * (1 - up), p.z);
            monument.Gem.localPosition = Vector3.up * (4.4f + Mathf.Sin(Time.time * 1.3f + i) * 0.18f);
            monument.Gem.localRotation = Quaternion.Euler(45, Time.time * 45 + i * 40, 45);
        }
    }

    Monument Raise(int index)
    {
        float a = (index + 0.5f) * Mathf.PI / 4;
        var root = new GameObject("Monumento " + (index + 1)).transform;
        root.SetParent(transform, false);
        root.localPosition = new Vector3(Mathf.Cos(a) * Radius, -6, Mathf.Sin(a) * Radius);
        var color = Colors[index];
        var stone = new Color(0.2f, 0.21f, 0.25f);
        Piece(root, new Vector3(0, 0.25f, 0), new Vector3(1.9f, 0.5f, 1.9f), stone, 0);
        Piece(root, new Vector3(0, 0.65f, 0), new Vector3(1.4f, 0.3f, 1.4f), stone, 0);
        var spire = Piece(root, new Vector3(0, 0.75f, 0), new Vector3(1.1f, 3, 1.1f), stone, 0);
        spire.GetComponent<MeshFilter>().sharedMesh = Flora.Spike(index);
        // Frisos acesos nas quatro faces da base.
        for (int side = 0; side < 4; side++)
        {
            var turn = Quaternion.Euler(0, side * 90, 0);
            var strip = Piece(root, turn * new Vector3(0, 0.25f, 0.96f), new Vector3(1.4f, 0.09f, 0.04f), color, 1.2f);
            strip.transform.localRotation = turn;
        }
        var gem = Piece(root, new Vector3(0, 4.4f, 0), Vector3.one * 0.6f, color, 1.4f).transform;

        var beam = new GameObject("Feixe").AddComponent<LineRenderer>();
        beam.transform.SetParent(root, false);
        beam.sharedMaterial = Game.Beam(color * 0.5f);
        var foot = new Vector3(root.position.x, 0, root.position.z); // o feixe já nasce no lugar final
        beam.positionCount = 2;
        beam.SetPosition(0, foot + Vector3.up * 4.8f);
        beam.SetPosition(1, foot + Vector3.up * 40);
        beam.widthMultiplier = 0.09f;
        return new Monument { Root = root, Gem = gem, Born = Time.time };
    }

    static GameObject Piece(Transform parent, Vector3 at, Vector3 scale, Color color, float glow)
    {
        var piece = Game.Shape(PrimitiveType.Cube, Vector3.zero, scale, color, glow, parent, Skin.Rock);
        Destroy(piece.GetComponent<Collider>());
        piece.transform.localPosition = at;
        return piece;
    }
}
