// Robô minerador: estima quanto tempo leva cada setor. Modelo simplificado: ele sabe onde
// está o minério e anda direto, então um jogador de verdade leva bem mais (2 a 3 vezes).
using System;
using System.Linq;
using UnityEngine;

public static partial class Testes
{
    static void Playthrough()
    {
        Console.WriteLine("Robô minerador (tempo de máquina perfeita)");
        Fresh();
        var save = Game.I.Save;
        var world = Game.I.World;
        float total = 0;
        for (int sector = 0; sector < Sector.All.Length; sector++)
        {
            float time = 0;
            int mines = 1, earned = 0;
            var at = new Vector3(0, 0, 0);
            float Hits() => new[] { 20, 45, 80, 130, 200 }[Math.Min(sector, 4)] * Sector.Current.Hardness * Progression.Toughness(Math.Min(sector, 4) * World.LayerHeight) / ((10 + save.laser * 6) * Progression.Mining);
            float entry = Hits();
            while ((save.quotaOre < Sector.Current.Quota || Game.I.Charge < 1 || !save.heart) && time < 7200)
            {
                var goal = !save.heart ? world.HeartTarget(at) : world.OresNear(at, 60).Where(o => o.type.Name == Sector.Current.Ore)
                    .OrderBy(o => (o.position - at).sqrMagnitude).Select(o => (Vector3?)o.position).FirstOrDefault();
                if (goal == null) { world.Build(); mines++; at = Vector3.zero; continue; }
                // Quebra o primeiro bloco exposto mais perto do caminho até o minério.
                Block block = null;
                float best = float.MaxValue;
                foreach (var b in world.Blocks)
                {
                    if (world.IsSealed(b.Cell)) continue;
                    float d = (b.transform.position - goal.Value).magnitude * 3 + (b.transform.position - at).magnitude;
                    if (d < best) { best = d; block = b; }
                }
                float walk = (block.transform.position - at).magnitude / 8;
                at = block.transform.position;
                float damage = 10 + save.laser * 6;
                int before = save.ore;
                float radius = Player.BlastRadius[Math.Min(save.radius, Player.BlastRadius.Length - 1)];
                int ticks = 0;
                while (block && world.Blocks.Contains(block) && ticks < 500)
                {
                    world.Damage(block, damage, radius, true, Player.Splash);
                    ticks++;
                    UnityEngine.Object.Flush();
                }
                earned += save.ore - before;
                // 0,12 s por disparo, 80% do tempo sem superaquecer, mais mirar.
                time += ticks * 0.12f / 0.8f + 0.35f + walk;
                Time.time += 1;
                Buy(save);
            }
            total += time / 60;
            Console.WriteLine($"        setor {sector + 1} {Sector.Current.Name}: {time / 60:0.0} min, {mines} mina(s), ganhou {earned}, tiros na rocha nova {entry:0.0} -> {Hits():0.0}, calib {save.calib}, laser {save.laser} raio {save.radius} vida {save.health}");
            save.bossTier++;
            save.laser += Progression.GiftLaser;
            save.giftLaser += Progression.GiftLaser;
            save.quotaOre = 0;
            save.heart = false;
            save.calib = 0;
            Game.I.Charge = 0;
            world.Build();
            UnityEngine.Object.Flush();
        }
        Console.WriteLine($"        mineração mínima total: {total:0} min");
    }

    // Quanto uma base automática comum entrega: 2 escavadeiras, 1 Tatu, 2 extratores e 1 refinaria.
    static void Factory()
    {
        Console.WriteLine("Base automática (10 min por setor, com carvão à vontade no começo)");
        foreach (int sector in new[] { 0, 2, 4, 7 })
        {
            Fresh();
            var save = Game.I.Save;
            save.bossTier = sector;
            save.laser = 12 + sector * 3;
            Game.I.World.Build();
            UnityEngine.Object.Flush();
            save.coal = 60;
            Place(Machine.Excavator, new Vector3(-5.5f, 0.2f, -5.5f));
            Place(Machine.Excavator, new Vector3(5.5f, 0.2f, 5.5f));
            var borer = Place(Machine.Borer, new Vector3(0.5f, 0.2f, 0.5f));
            Place(Machine.Extractor, new Vector3(-15.5f, 0.2f, 0.5f));
            Place(Machine.Extractor, new Vector3(-15.5f, 0.2f, 3.5f));
            Place(Machine.Refinery, new Vector3(-15.5f, 0.2f, 6.5f));
            Sim.Teleport(new Vector3(0, 1, -15));
            var marks = "";
            for (int minute = 1; minute <= 10; minute++)
            {
                Sim.Run(60);
                if (minute == 1 || minute == 5 || minute == 10) marks += $"  {minute} min: {save.autoOre} (marco {Progression.Milestones}, carvão {save.coal})";
            }
            Console.WriteLine($"        setor {sector + 1}:{marks}");
        }
    }

    // Compra sempre o upgrade mais barato entre laser, raio e vida.
    static void Buy(SaveData s)
    {
        while (true)
        {
            if (Progression.CanCalibrate) { s.ore -= Progression.Cost; s.calib++; continue; }
            int laser = Game.Price(0, s.laser - s.giftLaser);
            int radius = s.radius < Game.Caps[1] ? Game.Price(1, s.radius) : int.MaxValue;
            int health = s.health < Game.Caps[4] ? Game.Price(4, s.health) * 2 : int.MaxValue;
            int min = Math.Min(laser, Math.Min(radius, health));
            if (s.ore < min) return;
            s.ore -= min;
            if (min == laser) s.laser++; else if (min == radius) s.radius++; else s.health++;
        }
    }
}
