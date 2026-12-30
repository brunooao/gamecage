using UnityEngine;

// Braços e mãos em primeira pessoa: ombro fora da tela, antebraço, luva e dedos com duas falanges.
public class Arms
{
    static readonly Color Suit = new Color(0.55f, 0.24f, 0.07f), Glove = new Color(0.2f, 0.21f, 0.26f), Plate = new Color(0.32f, 0.36f, 0.44f);

    readonly Transform left, trigger;
    readonly Vector3 leftRest;

    public Arms(Transform tool)
    {
        // Mão direita no punho da arma; a esquerda apoia por baixo do cano.
        var right = Hand(tool, "Mão direita", new Vector3(0.016f, -0.08f, -0.075f), new Vector3(0.21f, -0.25f, -0.34f), 1, out trigger);
        left = Hand(tool, "Mão esquerda", new Vector3(-0.035f, -0.075f, 0.055f), new Vector3(-0.34f, -0.25f, -0.2f), -1, out _);
        leftRest = left.localPosition;
    }

    // side: 1 = direita, -1 = esquerda.
    static Transform Hand(Transform tool, string name, Vector3 wrist, Vector3 elbow, int side, out Transform index)
    {
        var hand = Joint(tool, name, wrist);
        var toElbow = elbow - wrist;
        Limb(hand, Vector3.zero, toElbow * 0.9f, 0.062f, Suit);
        Limb(hand, toElbow * 0.55f, toElbow, 0.078f, Suit * 0.85f);
        Limb(hand, toElbow * 0.04f, toElbow * 0.2f, 0.072f, Plate); // punho da manga
        Box(hand, toElbow * 0.14f + Vector3.up * 0.037f, new Vector3(0.032f, 0.006f, 0.046f), new Color(0.15f, 0.6f, 0.7f), 0.35f);
        Box(hand, new Vector3(side * 0.012f, 0.004f, 0.006f), new Vector3(0.036f, 0.066f, 0.062f), Glove, 0);
        Box(hand, new Vector3(side * 0.032f, 0.008f, 0.008f), new Vector3(0.008f, 0.05f, 0.04f), Plate, 0);

        index = null;
        for (int i = 0; i < 4; i++)
        {
            // Os dedos saem da palma, passam pela frente do punho e voltam do outro lado.
            var knuckle = Joint(hand, "Dedo", new Vector3(side * 0.018f, 0.026f - i * 0.018f, 0.036f));
            var tip = new Vector3(-side * 0.036f, 0, 0.012f);
            Limb(knuckle, Vector3.zero, tip, 0.017f - i * 0.001f, Glove);
            var second = Joint(knuckle, "Falange", tip);
            Limb(second, Vector3.zero, new Vector3(-side * 0.02f, -0.002f, -0.026f), 0.015f - i * 0.001f, Glove);
            if (i == 0) index = knuckle;
        }
        var thumb = Joint(hand, "Polegar", new Vector3(-side * 0.004f, 0.036f, 0));
        Limb(thumb, Vector3.zero, new Vector3(-side * 0.034f, 0.004f, 0.022f), 0.02f, Glove);
        return hand;
    }

    static Transform Joint(Transform parent, string name, Vector3 position)
    {
        var joint = new GameObject(name).transform;
        joint.SetParent(parent, false);
        joint.localPosition = position;
        return joint;
    }

    static void Limb(Transform parent, Vector3 from, Vector3 to, float width, Color color)
    {
        var piece = Game.Shape(PrimitiveType.Capsule, (from + to) / 2, new Vector3(width, (to - from).magnitude / 2 + width * 0.25f, width), color, 0, parent);
        piece.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (to - from).normalized);
        Object.Destroy(piece.GetComponent<Collider>());
    }

    static void Box(Transform parent, Vector3 position, Vector3 size, Color color, float glow)
    {
        var piece = Game.Shape(PrimitiveType.Cube, position, size, color, glow, parent);
        Object.Destroy(piece.GetComponent<Collider>());
    }

    // Gatilho aperta ao atirar; a mão esquerda acompanha o êmbolo do canhão no coice.
    public void Animate(float squeeze, float pump)
    {
        trigger.localRotation = Quaternion.Euler(0, -squeeze * 22, 0);
        left.localPosition = leftRest + new Vector3(0, -pump * 0.012f, -pump * 0.06f);
    }
}
