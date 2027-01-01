using UnityEngine;

// O silo do pátio: enche conforme a próxima grande meta se aproxima e ganha um anel por meta batida.
public class Silo : MonoBehaviour
{
    const float Height = 9;
    Transform fill;
    readonly Transform[] rings = new Transform[5];

    void Start()
    {
        var at = transform.position;
        var steel = new Color(0.3f, 0.33f, 0.42f);
        var gold = new Color(1f, 0.8f, 0.2f);
        Piece(at + Vector3.up * 0.4f, new Vector3(3.4f, 0.8f, 3.4f), steel, 0);
        foreach (int x in new[] { -1, 1 })
            foreach (int z in new[] { -1, 1 })
                Piece(at + new Vector3(x * 1.2f, Height / 2 + 0.8f, z * 1.2f), new Vector3(0.22f, Height, 0.22f), steel, 0);
        Piece(at + Vector3.up * (Height + 1), new Vector3(3, 0.4f, 3), steel, 0);
        fill = Piece(at, new Vector3(2, 0.1f, 2), gold, 0.9f);
        for (int i = 0; i < rings.Length; i++)
        {
            rings[i] = Piece(at + Vector3.up * (Height + 1.6f + i * 0.55f), new Vector3(1.8f - i * 0.25f, 0.25f, 1.8f - i * 0.25f), gold, 1.4f);
            rings[i].gameObject.SetActive(false);
        }
    }

    void Update()
    {
        float height = Mathf.Max(0.05f, Game.I.TargetProgress * Height);
        fill.localScale = new Vector3(2, height, 2);
        fill.position = transform.position + Vector3.up * (0.8f + height / 2);
        int reached = Game.I.TargetsReached;
        for (int i = 0; i < rings.Length; i++)
            if (rings[i].gameObject.activeSelf != i < reached) rings[i].gameObject.SetActive(i < reached);
    }

    Transform Piece(Vector3 at, Vector3 scale, Color color, float glow)
    {
        var piece = Game.Shape(PrimitiveType.Cube, at, scale, color, glow, transform);
        piece.transform.position = at;
        Destroy(piece.GetComponent<Collider>());
        return piece.transform;
    }
}
