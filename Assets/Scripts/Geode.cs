using UnityEngine;

// Geodos: cristais raros espalhados pela mina. Cada um paga minério na hora, e cada
// cinco colhidos, de qualquer setor, deixam a mineração 2% mais forte para sempre.
public partial class World
{
    public const int GeodesPerMine = 12;
    static readonly BlockType Geode = new BlockType("Geodo", new Color(0.72f, 0.38f, 1f), 90, 60, 1.1f) { Geode = true };

    void PlaceGeodes()
    {
        for (int i = 0, tries = 0; i < GeodesPerMine && tries < 500; tries++)
        {
            var p = new Vector3Int(Random.Range(0, Size), Random.Range(3, Depth), Random.Range(0, Size));
            var cell = Get(p);
            if (cell == null || cell.Type.Anchor || cell.Type.Core || !Free(p, 0) || cell.Type == Geode) continue;
            // Não tira minério do objetivo do setor.
            if (cell.Type.Name == Sector.Current.Ore) continue;
            Put(p, Geode);
            i++;
        }
    }
}
