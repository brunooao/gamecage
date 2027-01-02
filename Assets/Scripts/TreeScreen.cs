using UnityEngine;

// A tela da árvore: tudo cabe de uma vez, sem arrastar.
public partial class Game
{
    bool tree;
    int picked = -1;
    GUIStyle blank;
    public bool TreeOpen => menu && tree;

    void DrawTree()
    {
        const float design = 1200;
        float k = Mathf.Min(1, W / design), left = (W - design * k) / 2;
        Box(new Rect(0, 0, W, H), new Color(0.02f, 0.03f, 0.07f, 0.94f));
        Write(new Rect(W / 2 - 300, 12, 600, 34), $"ÁRVORE DE HABILIDADES  ·  {Save.ore} minério", big, Accent);
        int hover = -1;
        var mouse = Pointer;
        for (int node = 0; node < SkillTree.Count; node++)
        {
            var area = NodeRect(node, k, left);
            var color = SkillTree.BranchColors[node / SkillTree.PerBranch];
            int level = SkillTree.Level(node), above = SkillTree.Above(node);
            bool open = SkillTree.Open(node);
            if (above >= 0)
            {
                // Ligação em cotovelo com o nó de cima.
                var from = NodeRect(above, k, left);
                var line = SkillTree.Level(above) > 0 ? color : new Color(0.3f, 0.32f, 0.4f);
                float x0 = from.x + from.width / 2, x1 = area.x + area.width / 2, middle = area.y - 8;
                Box(new Rect(x0 - 1, from.y + from.height, 2, middle - from.y - from.height), line);
                Box(new Rect(Mathf.Min(x0, x1) - 1, middle, Mathf.Abs(x1 - x0) + 2, 2), line);
                Box(new Rect(x1 - 1, middle, 2, area.y - middle), line);
            }
            if (node % SkillTree.PerBranch == 0)
                Write(new Rect(area.x - 40, 52, area.width + 80, 22), SkillTree.BranchNames[node / SkillTree.PerBranch], center, color);
            var fill = SkillTree.Maxed(node) ? color * 0.75f : level > 0 ? color * 0.4f : SkillTree.CanBuy(node) ? new Color(0.2f, 0.24f, 0.34f) : new Color(0.08f, 0.09f, 0.13f);
            fill.a = 1;
            if (SkillTree.CanBuy(node)) Box(new Rect(area.x - 2, area.y - 2, area.width + 4, area.height + 4), color);
            Box(area, fill);
            Write(new Rect(area.x, area.y + 6, area.width, 22), SkillTree.Names[node], tiny, open ? Color.white : Soft);
            Write(new Rect(area.x, area.y + area.height - 24, area.width, 20), $"{level}/{SkillTree.Max(node)}", tiny, open ? color : Soft);
            if (mouse.x >= area.x && mouse.x < area.x + area.width && mouse.y >= area.y && mouse.y < area.y + area.height) hover = node;
            bool clicked = GUI.Button(area, "", blank ??= new GUIStyle());
            if ((clicked || PadClicked(area)) && SkillTree.Buy(node))
            {
                Sound.Click();
                Player.Health = Mathf.Min(Player.Health, Player.MaxHealth);
            }
        }
        if (hover >= 0) picked = hover;
        var info = new Rect(W / 2 - 330, 606, 660, 96);
        Box(info, Panel);
        if (picked < 0)
        {
            Write(new Rect(info.x, info.y + 34, info.width, 24), Pad.Active ? "Leve o ponteiro a um nó; A compra, B fecha." : $"Passe o mouse num nó para ver o que ele faz.  {K(Controls.Act.Tree)} fecha.", center, Soft);
            return;
        }
        var tint = SkillTree.BranchColors[picked / SkillTree.PerBranch];
        Write(new Rect(info.x, info.y + 8, info.width, 26), SkillTree.Names[picked], big, tint);
        Write(new Rect(info.x, info.y + 40, info.width, 22), $"{SkillTree.Effects[picked]} por nível", center, Color.white);
        string price = SkillTree.Maxed(picked) ? "COMPLETO" : !SkillTree.Open(picked) ? "bloqueado: compre o nó de cima" : $"próximo nível: {SkillTree.Cost(picked)} minério";
        Write(new Rect(info.x, info.y + 66, info.width, 22), price, center, SkillTree.CanBuy(picked) ? Accent : Soft);
    }

    static Rect NodeRect(int node, float k, float left)
    {
        int branch = node / SkillTree.PerBranch, slot = node % SkillTree.PerBranch;
        float x = left + (100 + branch * 200 + SkillTree.Column[slot] * 48) * k;
        return new Rect(x - 46 * k, 84 + SkillTree.Row[slot] * 102, 92 * k, 66);
    }
}
