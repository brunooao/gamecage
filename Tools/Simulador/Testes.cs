// Testes de fumaça e um robô que joga. Uso: dotnet run -c Release
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

public static class Sim
{
    public const float Dt = 0.05f;
    public static int Failures;

    public static void Frame()
    {
        Time.unscaledDeltaTime = Dt;
        Time.unscaledTime += Dt;
        Time.deltaTime = Dt * Time.timeScale;
        Time.time += Time.deltaTime;
        var frame = MonoBehaviour.live.ToArray();
        foreach (var m in frame)
            if (!m.dead && !m.started && m.gameObject.Active) { m.started = true; m.Call("Start"); }
        foreach (var m in frame)
            if (!m.dead && m.started && m.enabled && m.gameObject.Active) m.Call("Update");
        GUI.Drawn.Clear();
        foreach (var m in frame)
            if (!m.dead) m.Call("OnGUI");
        UnityEngine.Object.Flush();
        Input.Pressed.Clear();
        Input.Mouse1Down = false;
    }

    public static void Run(float seconds) { for (int i = 0; i < seconds / Dt; i++) Frame(); }

    // Fecha o jogo atual e abre outro, como fechar e abrir o executável.
    public static void Boot(bool play = true)
    {
        if (Game.I) foreach (var m in MonoBehaviour.live.ToArray()) if (m is Game) m.Call("OnApplicationQuit");
        foreach (var go in GameObject.all.ToArray()) UnityEngine.Object.Destroy(go);
        UnityEngine.Object.Flush();
        Time.timeScale = 1;
        Input.Held.Clear();
        Input.Mouse0 = Input.Mouse1 = false;
        typeof(Game).GetMethod("Boot", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
        Frame();
        if (play) Click("JOGAR", "CONTINUAR");
    }

    public static bool Click(params string[] labels)
    {
        foreach (var label in labels)
        {
            GUI.Click = label;
            Frame();
            if (GUI.Click == null) return true;
        }
        GUI.Click = null;
        return false;
    }

    public static void Press(KeyCode key) { Input.Pressed.Add(key); Frame(); }

    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    public static T Get<T>(object o, string name) =>
        o.GetType().GetField(name, Any) is FieldInfo f ? (T)f.GetValue(o) : (T)o.GetType().GetProperty(name, Any).GetValue(o);
    public static void Set(object o, string name, object value) => o.GetType().GetField(name, Any).SetValue(o, value);
    public static object Call(object o, string name, params object[] args) => o.GetType().GetMethod(name, Any).Invoke(o, args);

    public static void Teleport(Vector3 position)
    {
        Game.I.Player.transform.position = position;
        Set(Game.I.Player, "velocity", Vector3.zero);
    }

    public static void Aim(Vector3 target)
    {
        var d = (target - Camera.main.transform.position).normalized;
        Game.I.Player.transform.rotation = Quaternion.Euler(0, Mathf.RoundToInt(0) + MathF.Atan2(d.x, d.z) * 180 / MathF.PI, 0);
        float pitch = -MathF.Asin(Mathf.Clamp(d.y, -1, 1)) * 180 / MathF.PI;
        Set(Game.I.Player, "pitch", pitch);
        Camera.main.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
    }

    public static void Check(bool ok, string what)
    {
        if (!ok) Failures++;
        Console.WriteLine((ok ? "  ok    " : "  FALHA ") + what);
    }

    public static void Rich()
    {
        var s = Game.I.Save;
        s.ore = 100000; s.coal = 500; s.copper = 500;
    }
}

public static partial class Testes
{
    public static int Main(string[] args)
    {
        Application.persistentDataPath = System.IO.Directory.CreateTempSubdirectory("cb").FullName;
        if (args.Length > 1 && args[0] == "retrato") { Portraits(args[1]); return 0; }
        Basics();
        Explosions();
        RelicHunt();
        DepositHeart();
        Milestones();
        GuardianGift();
        Gadgets();
        Resonance();
        Town();
        Construction();
        Explosives();
        Ambitions();
        Secrets();
        Evolution();
        Skills();
        Production();
        Anomalies();
        WeakSpots();
        Geodes();
        Critters();
        Machines();
        Automation();
        Foundry();
        Grottoes();
        BossSpecials();
        Laboratory();
        BorerMachine();
        EndlessDepths();
        CameraOptions();
        GraphicsDetection();
        Persistence();
        Load();
        Vaults();
        Menus();
        Bosses();
        Playthrough();
        Factory();
        foreach (var e in MonoBehaviour.Errors) Console.WriteLine($"EXCEÇÃO x{e.Value}: {e.Key}");
        Console.WriteLine($"\n{Sim.Failures} falhas, {MonoBehaviour.Errors.Count} exceções diferentes");
        return Sim.Failures + MonoBehaviour.Errors.Count == 0 ? 0 : 1;
    }

    static void Fresh()
    {
        System.IO.Directory.Delete(Application.persistentDataPath, true);
        System.IO.Directory.CreateDirectory(Application.persistentDataPath);
        foreach (var go in GameObject.all.ToArray()) UnityEngine.Object.Destroy(go);
        UnityEngine.Object.Flush();
        Game.I = null;
        Sim.Boot();
    }

    static void Basics()
    {
        Console.WriteLine("Básico");
        Fresh();
        var player = Game.I.Player;
        Sim.Run(2);
        Sim.Check(Mathf.Abs(player.transform.position.y - 0.9f) < 0.3f, $"jogador parado no chão ({player.transform.position})");
        var start = player.transform.position;
        Input.Held.Add(KeyCode.W);
        Sim.Run(0.5f);
        Sim.Check(player.transform.position.z > start.z + 1, $"andar para a frente ({player.transform.position})");
        Input.Held.Clear();
        Sim.Press(KeyCode.Space);
        Sim.Run(0.2f);
        Sim.Check(player.transform.position.y > 1.5f, "pular");
        Sim.Run(1.5f);
        Sim.Press(KeyCode.Q);
        Sim.Run(0.3f);

        // Cavar reto para baixo.
        Sim.Teleport(new Vector3(0.5f, 1, 0.5f));
        Sim.Run(0.5f);
        Input.Mouse0 = true;
        Sim.Aim(new Vector3(0.5f, -5, 0.6f));
        float deepest = 0;
        for (int i = 0; i < 200; i++) { Sim.Frame(); Sim.Aim(player.transform.position + new Vector3(0.05f, -3, 0.05f)); deepest = Math.Min(deepest, player.transform.position.y); }
        Input.Mouse0 = false;
        Sim.Check(Game.I.Save.blocksMined >= 4 && deepest < -4, $"10 s de laser para baixo: {Game.I.Save.blocksMined} blocos, profundidade {-deepest:0.0} m, minério {Game.I.Save.ore}");

        // Gancho de volta para cima e R.
        Sim.Press(KeyCode.R);
        Sim.Run(0.5f);
        Sim.Check(player.transform.position.y > 0, "R volta ao topo");
    }

    // Explodir um gás não pode levar a mina junto.
    static void Explosions()
    {
        Console.WriteLine("Explosões");
        for (int sector = 0; sector < 3; sector++)
        {
            Fresh();
            Game.I.Save.bossTier = sector;
            var world = Game.I.World;
            int worst = 0;
            for (int i = 0; i < 40; i++)
            {
                world.Build();
                UnityEngine.Object.Flush();
                var volatileCell = world.OresNear(new Vector3(UnityEngine.Random.Range(-6f, 6f), -20, UnityEngine.Random.Range(-6f, 6f)), 8).FirstOrDefault(o => o.type.Gas);
                if (volatileCell.type == null) continue;
                var p = volatileCell.position;
                var cell = new Vector3Int(Mathf.RoundToInt(p.x + World.Size / 2f - 0.5f), Mathf.RoundToInt(-p.y - 0.5f), Mathf.RoundToInt(p.z + World.Size / 2f - 0.5f));
                int before = Game.I.Save.blocksMined;
                world.DamageAt(cell, 100000, 0, false);
                worst = Math.Max(worst, Game.I.Save.blocksMined - before);
                UnityEngine.Object.Flush();
            }
            Sim.Check(worst > 0 && worst < 300, $"setor {sector + 1}: a pior explosão quebrou {worst} blocos");
        }
    }

    static void Machines()
    {
        Console.WriteLine("Máquinas");
        Fresh();
        Sim.Rich();
        var player = Game.I.Player;
        void PlaceAt(Vector3 stand, Vector3 aim, KeyCode key)
        {
            Sim.Teleport(stand);
            Sim.Run(0.3f);
            Sim.Aim(aim);
            Sim.Press(key);
            Sim.Run(0.1f);
        }
        PlaceAt(new Vector3(-2.5f, 1, -3.5f), new Vector3(-2.3f, 0, -0.3f), KeyCode.Alpha1);
        Sim.Check(Machine.All.Count == 1, "instalar perfuratriz");
        PlaceAt(new Vector3(-2.5f, 1, -3.5f), new Vector3(-2.3f, 0, -0.3f), KeyCode.Alpha1);
        Sim.Check(Machine.All.Count == 1, "não empilhar duas no mesmo lugar");
        // Linha de esteiras saindo de perto da perfuratriz até a refinaria, no sentido +x.
        for (int x = -2; x < 2; x++) PlaceAt(new Vector3(x - 1.5f, 1, 1.5f), new Vector3(x + 0.5f, 0, 1.5f), KeyCode.Alpha5);
        PlaceAt(new Vector3(-1.5f, 1, 2.5f), new Vector3(2.5f, 0, 2.5f), KeyCode.Alpha4);
        Sim.Check(Machine.All.Count == 6, $"esteiras e refinaria ({Machine.All.Count} máquinas)");
        int copper = Game.I.Save.coal;
        Sim.Teleport(new Vector3(0, 1, -10));
        int before = Game.I.Save.ore, items = 0;
        for (int i = 0; i < 2400; i++) { Sim.Frame(); items = Math.Max(items, BeltItem.All.Count); }
        var drill = Machine.All.Find(m => m.Data.kind == Machine.Drill);
        Sim.Check(drill != null && drill.transform.position.y < -1, $"perfuratriz desceu ({drill.transform.position})");
        Sim.Check(Game.I.Save.ore > before, $"2 min de automação renderam {Game.I.Save.ore - before}; itens na esteira: até {items}");

        // U melhora a máquina mesmo com esteira mais perto.
        Sim.Teleport(new Vector3(2.5f, 1, 1.5f));
        Sim.Press(KeyCode.U);
        var refinery = Machine.All.Find(m => m.Data.kind == Machine.Refinery);
        Sim.Check(refinery.Data.level == 1, "U melhora a refinaria ao lado de uma esteira");
        int count = Machine.All.Count;
        Sim.Press(KeyCode.X);
        Sim.Run(0.1f);
        Sim.Check(Machine.All.Count == count - 1, "X recolhe");

        // Fechar e abrir: máquinas voltam, nenhuma dentro da rocha.
        int saved = Game.I.Save.machines.Count;
        Sim.Boot();
        Sim.Run(3);
        Sim.Check(Machine.All.Count == saved && Machine.All.All(m => m.transform.position.y > -1.5f),
            $"recarregar mantém {saved} máquinas acima da rocha ({string.Join(" ", Machine.All.Select(m => m.transform.position.y.ToString("0.0")))})");

        // Save corrompido cai na cópia.
        int ore = Game.I.Save.ore;
        Game.I.Persist();
        Game.I.Persist();
        System.IO.File.WriteAllText(System.IO.Path.Combine(Application.persistentDataPath, "savegame.json"), "{lixo");
        foreach (var go in GameObject.all.ToArray()) UnityEngine.Object.Destroy(go);
        UnityEngine.Object.Flush();
        Game.I = null;
        Sim.Boot();
        Sim.Check(Game.I.Save.ore == ore, "save corrompido recupera a cópia");
    }

    static void RelicHunt()
    {
        Console.WriteLine("Relíquias");
        Fresh();
        var world = Game.I.World;
        var relics = world.OresNear(Vector3.zero, 999).Where(o => o.type.Relic >= 0).ToList();
        Sim.Check(relics.Count == 3, $"três relíquias enterradas no setor (há {relics.Count})");
        foreach (var (position, type) in relics)
        {
            var cell = new Vector3Int(Mathf.RoundToInt(position.x + World.Size / 2f - 0.5f), Mathf.RoundToInt(-position.y - 0.5f), Mathf.RoundToInt(position.z + World.Size / 2f - 0.5f));
            world.DamageAt(cell, 1e9f, 0, false);
        }
        Sim.Run(0.2f);
        Sim.Check(Relics.Found == 3 && Relics.Damage > 1.09f && Relics.Value > 1.09f && Relics.Heat < 0.93f, "quebrar as três dá os três bônus");
        world.Build();
        Sim.Check(world.OresNear(Vector3.zero, 999).All(o => o.type.Relic < 0), "relíquia achada não volta numa mina nova");
        Game.I.Save.bossTier = 1;
        world.Build();
        Sim.Check(world.OresNear(Vector3.zero, 999).Count(o => o.type.Relic >= 0) == 3, "o setor seguinte tem as próprias relíquias");
    }

    static void DepositHeart()
    {
        Console.WriteLine("Coração da jazida");
        Fresh();
        var world = Game.I.World;
        var save = Game.I.Save;
        var all = world.OresNear(Vector3.zero, 999);
        Sim.Check(all.Count(o => o.type.Anchor) == World.Anchors && all.Count(o => o.type.Core) == 27, "a mina nasce com quatro âncoras e o coração");
        var core = World.CellAt(all.First(o => o.type.Core).position);
        world.DamageAt(core, 1e9f, 0, true);
        Sim.Check(world.Has(core), "selado, o coração não quebra");
        foreach (var anchor in all.Where(o => o.type.Anchor)) world.DamageAt(World.CellAt(anchor.position), 1e9f, 0, true);
        Sim.Check(world.AnchorsLeft == 0, "as âncoras quebram");
        world.Build();
        all = world.OresNear(Vector3.zero, 999);
        core = World.CellAt(all.First(o => o.type.Core).position);
        Sim.Check(world.IsSealed(core), "a automação enxerga o selo");
        foreach (var anchor in all.Where(o => o.type.Anchor)) world.DamageAt(World.CellAt(anchor.position), 1e9f, 0, true);
        foreach (var piece in all.Where(o => o.type.Core)) world.DamageAt(World.CellAt(piece.position), 1e9f, 0, true);
        Sim.Check(save.heart, "minerar o coração cumpre o objetivo");
        world.Build();
        Sim.Check(world.OresNear(Vector3.zero, 999).All(o => !o.type.Anchor && !o.type.Core), "colhido, não volta até o próximo setor");
    }

    static void Milestones()
    {
        Console.WriteLine("Marcos de produção");
        Fresh();
        var save = Game.I.Save;
        int coal = save.coal;
        float speed = Progression.Machines;
        Meter.Add(Meter.Ore, 4500);
        Sim.Check(Progression.Milestones == 2 && save.coal == coal + 30 && Progression.Machines > speed * 1.19f, "dois marcos: máquinas +20% e carvão");
        Meter.Add(Meter.Coal, -5);
        Sim.Check(save.autoOre == 4500, "gasto de carvão não conta como produção");
        Sim.Boot();
        Sim.Check(Game.I.Save.autoOre == 4500, "a produção volta do save");
    }

    static void GuardianGift()
    {
        Console.WriteLine("Presente do guardião");
        Fresh();
        var save = Game.I.Save;
        save.laser = 5;
        int price = Game.Price(0, Progression.LaserPriceLevel);
        Game.I.BossDefeated();
        Sim.Check(save.laser == 5 + Progression.GiftLaser && Game.Price(0, Progression.LaserPriceLevel) == price, "laser sobe de graça sem encarecer a loja");
        Sim.Run(0.2f);
        var monuments = UnityEngine.Object.FindObjectsByType<Monuments>(FindObjectsSortMode.None).FirstOrDefault();
        Sim.Check(monuments && monuments.Count == 1, "um monumento se ergue para o guardião vencido");
    }

    static void Town()
    {
        Console.WriteLine("Distritos");
        Fresh();
        Sim.Check(Enumerable.Range(0, 4).All(i => Districts.Near(Districts.Station(i) + Vector3.up) == i), "cada balcão é reconhecido no seu lugar");
        Sim.Check(Districts.Near(new Vector3(0, 1, -10)) < 0, "no pátio não há balcão ao alcance");
        Sim.Teleport(Districts.Station(Districts.Laboratory) + Vector3.up);
        Sim.Run(0.3f);
        Sim.Press(KeyCode.E);
        Sim.Check(Game.I.Station == Districts.Laboratory && Game.I.MenuOpen, "E no balcão abre a tela do lugar");
        Sim.Check(Game.I.Player.transform.position.y > -0.5f, $"o chão do distrito segura o jogador (y {Game.I.Player.transform.position.y:0.0})");
        Sim.Press(KeyCode.E);
        Sim.Check(!Game.I.MenuOpen, "E de novo fecha");
    }

    static void Construction()
    {
        Console.WriteLine("Obras");
        Fresh();
        var save = Game.I.Save;
        save.ore = Works.Costs[0] + 500;
        float mining = Progression.Mining;
        Sim.Teleport(Works.Pad(Districts.Workshop) + Vector3.up);
        Sim.Run(2);
        Sim.Check(save.worksPaid[1] > 0 && save.works[1] == 0, $"o minério escoa aos poucos ({save.worksPaid[1]})");
        Sim.Run(3);
        Sim.Check(save.works[1] == 1 && save.ore == 500, $"a etapa fica pronta e cobra o preço exato (sobrou {save.ore})");
        Sim.Check(Progression.Mining > mining * 1.07f, "a obra da Oficina aumenta a mineração");
        Sim.Check(Enumerable.Range(0, 4).All(i => Districts.Near(Works.Pad(i) + Vector3.up) < 0), "a plataforma fica fora do balcão");
    }

    static void Explosives()
    {
        Console.WriteLine("Pólvora e prisma");
        foreach (var type in new[] { World.Keg, World.Mirror })
        {
            Fresh();
            var world = Game.I.World;
            var save = Game.I.Save;
            var found = world.OresNear(Vector3.zero, 999).Where(o => o.type == type).ToList();
            Sim.Check(found.Count > 10, $"{type.Name}: espalhado pela mina ({found.Count})");
            int before = save.blocksMined, quota = save.quotaOre;
            world.DamageAt(World.CellAt(found[found.Count / 2].position), 1e9f, 0, true);
            Sim.Check(save.blocksMined - before >= 5, $"um tiro derruba vários blocos ({save.blocksMined - before})");
            Sim.Check(save.quotaOre == quota, "sem adiantar a cota do guardião");
        }
    }

    static void Secrets()
    {
        Console.WriteLine("Artefato e mochila a jato");
        Fresh();
        var world = Game.I.World;
        var save = Game.I.Save;
        var idol = world.OresNear(Vector3.zero, 999).Where(o => o.type.Artifact).ToList();
        Sim.Check(idol.Count == 1 && idol[0].position.y < -World.Depth + 4, $"um artefato no fundo da mina ({idol.Count})");
        Sim.Check(Game.I.Player.MaxFuel == 0, "sem meta não há mochila a jato");
        int money = save.ore;
        world.DamageAt(World.CellAt(idol[0].position), 1e9f, 0, true);
        Sim.Check(save.ore >= money + Game.I.ArtifactPrize && save.artifacts != 0, "o artefato paga e fica registrado");
        world.Build();
        Sim.Check(!world.OresNear(Vector3.zero, 999).Any(o => o.type.Artifact), "não volta numa mina nova");
        save.lifetime = Game.Targets[0];
        Sim.Check(Game.I.Player.MaxFuel > 1, "a primeira meta libera a mochila");
    }

    static Machine Tile(Vector3 at, int direction, int part)
    {
        var machine = new GameObject("Machine").AddComponent<Machine>();
        machine.transform.position = at;
        machine.Data = new MachineData { kind = Machine.Belt, position = at, direction = direction, part = part };
        return machine;
    }

    static int Feed(Machine first, int value, float seconds)
    {
        var item = BeltItem.Get(first.transform.position, Color.white, 0.3f);
        item.Value = value;
        item.Launch(first.transform.position + Vector3.up, first);
        int before = Game.I.Save.ore;
        Sim.Run(seconds);
        return Game.I.Save.ore - before;
    }

    static void Production()
    {
        Console.WriteLine("Linha de produção");
        Fresh();
        // Uma fileira no pátio, fora da mina, indo para +z.
        var parts = new[] { global::Factory.Plain, global::Factory.Smelter, global::Factory.Press, global::Factory.Assembler };
        var line = parts.Select((p, i) => Tile(new Vector3(-17.5f, 0.2f, i + 0.5f), 0, p)).ToList();
        Sim.Run(0.5f);
        int made = Feed(line[0], 100, 8);
        int expected = Mathf.RoundToInt(Mathf.RoundToInt(Mathf.RoundToInt(Mathf.RoundToInt(100 * 1.3f) * 1.3f) * 1.4f) * 1.25f);
        Sim.Check(made == expected, $"fundidora, prensa e montadora somam valor ({made} de 100)");
        var busy = Tile(new Vector3(-15.5f, 0.2f, 0.5f), 0, global::Factory.Smelter);
        Sim.Run(0.5f);
        int both = 0, money = Game.I.Save.ore;
        for (int i = 0; i < 2; i++)
        {
            var item = BeltItem.Get(busy.transform.position, Color.white, 0.3f);
            item.Value = 100;
            item.Launch(busy.transform.position + Vector3.up, busy);
        }
        Sim.Run(6);
        both = Game.I.Save.ore - money;
        Sim.Check(both < 2 * Mathf.RoundToInt(130 * 1.25f), $"a fundidora só trabalha um item por vez ({both})");
        UnityEngine.Object.Destroy(busy.gameObject);
        foreach (var m in line) UnityEngine.Object.Destroy(m.gameObject);

        // Divisor: itens saem por lados diferentes.
        var split = Tile(new Vector3(-17.5f, 0.2f, 8.5f), 0, global::Factory.Splitter);
        Tile(new Vector3(-17.5f, 0.2f, 9.5f), 0, global::Factory.Plain);
        Tile(new Vector3(-16.5f, 0.2f, 8.5f), 1, global::Factory.Plain);
        Sim.Run(0.5f);
        Feed(split, 10, 5);
        int first = split.Data.turn;
        Feed(split, 10, 5);
        Sim.Check(split.Data.turn != first, "o divisor reveza as saídas");
        Sim.Check(global::Factory.Names.Length == global::Factory.Costs.Length && global::Factory.Names.Length == global::Factory.Copper.Length, "toda peça tem preço");
        int stage = 0, value = 100;
        Sim.Check(!global::Factory.Process(global::Factory.Press, ref stage, ref value), "a prensa não aceita minério cru");

        // G troca a peça escolhida.
        int chosen = Game.I.Part;
        Sim.Press(KeyCode.G);
        Sim.Check(Game.I.Part != chosen && Game.I.Part != global::Factory.Plain, "G troca a peça");
    }

    static void Skills()
    {
        Console.WriteLine("Árvore de habilidades");
        Fresh();
        var save = Game.I.Save;
        Sim.Check(SkillTree.Names.Length == SkillTree.Count && SkillTree.Effects.Length == SkillTree.Count, "todo nó tem nome e efeito");
        save.ore = 100000000;
        Sim.Check(!SkillTree.Buy(1), "nó filho começa bloqueado");
        float mining = Progression.Mining, health = Game.I.Player.MaxHealth;
        Sim.Check(SkillTree.Buy(0) && SkillTree.Buy(1), "comprar o pai abre o filho");
        Sim.Check(Progression.Mining > mining, "Força aumenta a mineração");
        SkillTree.Buy(40);
        Sim.Check(Game.I.Player.MaxHealth == health + 15, "Vitalidade aumenta a vida");
        long spent = 100000000 - save.ore;
        for (int pass = 0; pass < 8; pass++)
            for (int i = 0; i < SkillTree.Count; i++)
                while (SkillTree.Buy(i)) spent += 0;
        Sim.Check(Enumerable.Range(0, SkillTree.Count).All(SkillTree.Maxed), "dá para completar a árvore inteira");
        Console.WriteLine($"        árvore completa custa {100000000 - save.ore:N0} de minério");
        Sim.Check(World.Goal >= 5 && SkillTree.Heat > 0.4f && SkillTree.Armor > 0.6f, "no máximo, os limites continuam sãos");
        Sim.Press(KeyCode.T);
        Sim.Check(Game.I.TreeOpen, "T abre a árvore");
        Sim.Run(0.2f);
        Sim.Press(KeyCode.T);
        Sim.Check(!Game.I.MenuOpen, "T fecha");
    }

    static void Evolution()
    {
        Console.WriteLine("Evolução da ferramenta");
        Fresh();
        var tool = UnityEngine.Object.FindObjectsByType<ViewModel>(FindObjectsSortMode.None).First();
        Sim.Run(0.2f);
        Sim.Check(tool.Tier == 0, "começa simples");
        Game.I.Save.laser = ViewModel.TierLevels[2];
        Sim.Run(0.2f);
        Sim.Check(tool.Tier == 3, $"o laser forte muda a ferramenta ({tool.Tier})");
        Game.I.Save.laser = 0;
        Game.I.Player.NewTool();
        Sim.Run(0.2f);
        var tools = UnityEngine.Object.FindObjectsByType<ViewModel>(FindObjectsSortMode.None);
        Sim.Check(tools.Count() == 1 && tools.First().Tier == 0, "apagar o save volta à ferramenta simples");
    }

    static void Ambitions()
    {
        Console.WriteLine("Sacola, escavação e metas");
        Fresh();
        var world = Game.I.World;
        var save = Game.I.Save;
        var ore = world.OresNear(Vector3.zero, 999).First(o => o.type.Ore && !o.type.Treasure);
        world.DamageAt(World.CellAt(ore.position), 1e9f, 0, true);
        Sim.Check(save.bag > 0 && save.lifetime > 0, $"o minério de mão enche a sacola ({save.bag})");
        int money = save.ore, bag = save.bag;
        Sim.Teleport(Districts.Station(Districts.Shop) + Vector3.up);
        Sim.Run(0.3f);
        Sim.Check(save.bag == 0 && save.ore >= money + bag, "chegar à Loja vende a sacola");
        Sim.Check(world.Total > 20000 && world.Dug > 0, $"a mina conta o que foi escavado ({world.Dug}/{world.Total})");
        for (int x = 0; x < World.Size && world.Dug * 100 < world.Total * 5; x++)
            world.DamageAt(new Vector3Int(x, 2, 12), 1e9f, 5, true);
        Sim.Run(0.3f);
        Sim.Check(Game.I.DigStage >= 1, $"5% escavado paga prêmio (etapa {Game.I.DigStage})");
        save.lifetime = Game.Targets[0] - 1;
        Game.I.Collect(5);
        Sim.Check(Game.I.TargetsReached == 1, "a primeira meta conta");
    }

    static void Resonance()
    {
        Console.WriteLine("Ressonância");
        Fresh();
        var world = Game.I.World;
        var save = Game.I.Save;
        // Procura um filão com pelo menos dois blocos encostados e quatro soltos do mesmo tipo.
        var ores = world.OresNear(Vector3.zero, 999).Where(o => o.type.Ore && !o.type.Treasure).ToList();
        var type = ores.GroupBy(o => o.type).OrderByDescending(g => g.Count()).First().Key;
        var cells = ores.Where(o => o.type == type).Select(o => World.CellAt(o.position)).ToList();
        var set = new HashSet<Vector3Int>(cells);
        var sides = new[] { new Vector3Int(1, 0, 0), new Vector3Int(-1, 0, 0), new Vector3Int(0, 1, 0), new Vector3Int(0, -1, 0), new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1) };
        var pair = cells.First(c => sides.Any(s => set.Contains(c + s)));
        foreach (var c in cells.Where(c => c != pair && sides.All(s => c + s != pair)))
            if (world.Resonating != type || world.Resonance < World.ResonanceGoal - 1) world.DamageAt(c, 1e9f, 0, true);
        int before = save.blocksMined, quota = save.quotaOre;
        world.DamageAt(pair, 1e9f, 0, true);
        int fell = save.blocksMined - before;
        Sim.Check(fell >= 2 && fell <= 1 + World.ResonanceReach + 6, $"o oitavo veio leva o filão junto ({fell} blocos)");
        Sim.Check(save.quotaOre <= quota + 1, "o eco não adianta a cota do guardião");
        Sim.Check(world.Resonance < World.ResonanceGoal, "a carga recomeça depois");
    }

    static void Gadgets()
    {
        Console.WriteLine("Protótipos");
        Fresh();
        var save = Game.I.Save;
        save.ore = 1000000; save.alloy = 100;
        Sim.Check(Prototypes.Buy(Prototypes.Forge) && !Prototypes.Buy(Prototypes.Forge), "compra uma vez só");
        Sim.Check(!Prototypes.Buy(Prototypes.Nova), "a Nova exige guardiões");
        Sim.Check(Prototypes.HeatBonus(1) == 2 && Prototypes.HeatBonus(0) == 1, "a Forja dobra a mineração no calor máximo");
        save.bossTier = 3;
        for (int p = 1; p < Prototypes.Count; p++) Prototypes.Buy(p);
        Sim.Check(Enumerable.Range(0, Prototypes.Count).All(Prototypes.Has), "todos instalados");
        var world = Game.I.World;
        world.Build();
        var ore = world.OresNear(Vector3.zero, 999).First(o => o.type.Ore && !o.type.Treasure);
        int before = save.blocksMined;
        world.DamageAt(World.CellAt(ore.position), 1e9f, 0, true);
        Sim.Check(save.blocksMined >= before + 2, $"o arco salta entre veios ({save.blocksMined - before} blocos num tiro)");
        var a = Place(Machine.Excavator, new Vector3(0.5f, 0.2f, 0.5f));
        Place(Machine.Excavator, new Vector3(2.5f, 0.2f, 0.5f));
        Sim.Check(Prototypes.Neighbors(a) > 1.1f, "a Malha acelera máquinas vizinhas");
        var gas = world.OresNear(Vector3.zero, 999).Count(o => o.type.Gas);
        var bag = world.OresNear(Vector3.zero, 999).FirstOrDefault(o => o.type.Gas);
        if (bag.type != null)
        {
            world.Nova(World.CellAt(bag.position), 1e9f);
            Sim.Check(world.Has(World.CellAt(bag.position)), "a Nova não acende gás");
        }
        before = save.blocksMined;
        Sim.Teleport(new Vector3(0.5f, 1.2f, -2.5f));
        Sim.Aim(new Vector3(0.5f, 0, 0.5f));
        Input.Mouse0 = true;
        Sim.Run(8);
        Input.Mouse0 = false;
        var aimed = Game.I.World.Blocks.First(b => b.Cell.x == 3 && b.Cell.y == 0 && b.Cell.z == 3);
        Game.I.World.Damage(aimed, 1, 0, false);
        Sim.Teleport(aimed.transform.position + new Vector3(0, 2, -1));
        Sim.Aim(aimed.transform.position);
        Sim.Run(0.2f);
        Sim.Check(Shader.crack.w > 0, $"o bloco mirado e ferido mostra rachaduras ({Shader.crack.w:0.00})");
        Sim.Check(save.blocksMined > before + 20, $"disparando com eco, calor e nova ({save.blocksMined - before} blocos)");
        Sim.Press(KeyCode.Tab);
        Sim.Check(Sim.Click("Protótipos") && Sim.Click("Voltar"), "a página abre e volta");
        Sim.Boot();
        Sim.Check(Prototypes.Has(Prototypes.Nova), "protótipos voltam do save");
    }

    static void Anomalies()
    {
        Console.WriteLine("Anomalias");
        Fresh();
        var save = Game.I.Save;
        float mining = Progression.Mining;
        Anomaly.Spawn(Anomaly.Gold, new Vector3(0, 2, -13)).Hurt(1e9f);
        Sim.Check(save.ore == 400, "a dourada paga minério");
        Anomaly.Spawn(Anomaly.Fury, new Vector3(0, 2, -13)).Hurt(1e9f);
        Sim.Check(Anomaly.Furious && Progression.Mining > mining * 1.9f, "a fúria dobra a mineração");
        int coal = save.coal;
        Anomaly.Spawn(Anomaly.Supply, new Vector3(0, 2, -13)).Hurt(1e9f);
        Sim.Check(save.coal == coal + 30, "a azul entrega suprimentos");
        Sim.Run(Anomaly.FuryTime + 1);
        Sim.Check(!Anomaly.Furious, "a fúria acaba");
        Anomaly.Spawn(Anomaly.Gold, new Vector3(0, 2, -13));
        Sim.Run(Anomaly.Lifetime + 2);
        Sim.Check(!Anomaly.Current && save.ore == 400, "quem demora, perde");
        save.blocksMined = 100;
        bool came = false;
        for (int i = 0; i < 40 && !came; i++) { Sim.Run(5); came = Anomaly.Current; }
        Sim.Check(came, "surgem sozinhas durante o jogo");
    }

    static void WeakSpots()
    {
        Console.WriteLine("Pontos fracos");
        Fresh();
        var spot = WeakSpot.Create();
        var block = Game.I.World.Blocks.First();
        var up = Vector3.up;
        var away = block.transform.position + up * 0.5f + Vector3.right * 9;
        Sim.Check(spot.Strike(block, away, up, 1) == 1 && spot.Visible, "o brilho surge no bloco duro");
        Sim.Check(spot.Strike(block, away, up, 1) == 1, "tiro fora do brilho é normal");
        var before = spot.Point;
        Sim.Check(spot.Strike(block, spot.Point, up, 1) == WeakSpot.Bonus && spot.Point != before, "acertar triplica e o brilho muda de lugar");
        Sim.Check(spot.Strike(block, spot.Point, up, 1e6f) == 1 && !spot.Visible, "bloco fraco dispensa mira");
    }

    static void Geodes()
    {
        Console.WriteLine("Geodos");
        Fresh();
        var world = Game.I.World;
        var save = Game.I.Save;
        var found = world.OresNear(Vector3.zero, 999).Where(o => o.type.Geode).ToList();
        Sim.Check(found.Count == World.GeodesPerMine, "a mina nasce com geodos, visíveis no scanner");
        float mining = Progression.Mining;
        foreach (var geode in found.Take(5)) world.DamageAt(World.CellAt(geode.position), 1e9f, 0, true);
        Sim.Check(save.geodes >= 5 && Progression.Mining > mining * 1.015f && save.ore > 0, "cinco geodos: mineração +2% e minério");
        Sim.Boot();
        Sim.Check(Game.I.Save.geodes >= 5, "a coleção volta do save");
    }

    static void Critters()
    {
        Console.WriteLine("Cristalino");
        Fresh();
        var save = Game.I.Save;
        var start = new Vector3(0.5f, -5.5f, 0.5f);
        var critter = Critter.Spawn(start, 4);
        Sim.Run(2);
        Sim.Check(critter && (critter.transform.position - start).magnitude > 1, $"foge cavando ({(critter.transform.position - start).magnitude:0.0} m)");
        int ore = save.ore;
        critter.Hurt(1e9f);
        Sim.Check(save.ore >= ore + 100, "capturado, paga o prêmio");
        Sim.Run(0.2f);
        Critter.Spawn(start, 4);
        Sim.Run(Critter.Lifetime + 2);
        Sim.Check(!Critter.Current, "quem demora deixa escapar");
    }

    static void Automation()
    {
        Console.WriteLine("Automação");
        Fresh();
        var save = Game.I.Save;
        save.coal = 5;
        var rig = Place(Machine.Excavator, new Vector3(0.5f, 0.2f, 0.5f));
        int blocks = save.blocksMined;
        Sim.Run(20);
        Sim.Check(save.blocksMined > blocks + 15, $"escavadeira cava sozinha ({save.blocksMined - blocks} blocos em 20 s)");
        Sim.Check(Mathf.Abs(rig.transform.position.y - 0.2f) < 0.05f, "escavadeira continua apoiada sobre o buraco");
        // Ela pode cavar carvão e se reabastecer sozinha; aqui o carvão é retirado sempre.
        for (int second = 0; second < 30 * 4; second++) { save.coal = 0; Sim.Run(0.25f); }
        Sim.Check(rig.Idle, "sem carvão a escavadeira para");
        int copper = save.copper;
        Place(Machine.Extractor, new Vector3(0.5f, 0.2f, -15));
        Sim.Run(30);
        Sim.Check(save.coal > 0 && save.copper > copper, $"extrator produz carvão e cobre ({save.coal}, {save.copper - copper})");
        Sim.Check(!rig.Idle, "o extrator volta a abastecer a escavadeira");
        Sim.Check(Meter.PerMinute(Meter.Copper) > 0 && Meter.PerMinute(Meter.Ore) > 0, $"medidor conta a automação (minério {Meter.PerMinute(Meter.Ore)}, carvão {Meter.PerMinute(Meter.Coal)}, cobre {Meter.PerMinute(Meter.Copper)} por minuto)");
        foreach (var machine in Machine.All.ToArray()) UnityEngine.Object.Destroy(machine.gameObject);
        Sim.Run(70);
        Sim.Check(Meter.PerMinute(Meter.Copper) == 0, "sem máquinas o medidor zera depois de um minuto");
    }

    static void Foundry()
    {
        Console.WriteLine("Fundição");
        Fresh();
        var save = Game.I.Save;
        save.coal = 20; save.copper = 5;
        Place(Machine.Foundry, new Vector3(0.5f, 0.2f, -15));
        Sim.Run(35);
        Sim.Check(save.alloy >= 3 && save.coal <= 14, $"fundição transforma carvão e cobre em ligas ({save.alloy})");
        save.bossTier = 1; save.quotaOre = 9999; save.heart = true; save.charge = 1; save.alloy = 7;
        Game.I.World.Build();
        Sim.Press(KeyCode.B);
        Sim.Check(Game.I.Boss == null, "sem ligas o guardião não aparece");
        save.alloy = 8;
        Sim.Press(KeyCode.B);
        Sim.Check(Game.I.Boss != null && save.alloy == 8, "com ligas o guardião aparece, sem gastar antes da vitória");
    }

    static void Grottoes()
    {
        Console.WriteLine("Grutas");
        Fresh();
        var world = Game.I.World;
        var save = Game.I.Save;
        Sim.Check(world.Caverns >= 7, $"grutas escondidas na mina ({world.Caverns})");
        Sim.Check(world.OresNear(Vector3.zero, 999).Count(o => o.type.Name == Sector.Current.Ore) >= Sector.Current.Quota, "o objetivo do setor continua cabendo na mina");
        int lair = Enumerable.Range(0, world.Caverns).First(i => world.CavernKind(i) == World.Lair);
        Sim.Check(!world.CavernOpen(lair), "a gruta começa fechada");
        for (int i = 0; i < world.Caverns; i++)
            if (!world.CavernOpen(i)) world.DamageAt(world.CavernWall(i), 1e9f, 0, false);
        Sim.Run(0.5f);
        Sim.Check(Enumerable.Range(0, world.Caverns).All(world.CavernOpen), "quebrar a parede revela a gruta");
        var caps = UnityEngine.Object.FindObjectsByType<Glowcap>(FindObjectsSortMode.None).ToList();
        Sim.Check(caps.Count >= 1, $"cogumelos nas grutas de fungos ({caps.Count})");
        var player = Game.I.Player;
        player.Health = player.MaxHealth;
        caps[0].Hurt(1);
        Sim.Check(caps[0].Health > 0, "com a vida cheia o cogumelo fica");
        player.Health = 20;
        caps[0].Hurt(1);
        Sim.Check(player.Health >= 20 + Flora.Heal - 0.1f, "colhido, o cogumelo cura");
        var nests = UnityEngine.Object.FindObjectsByType<Nest>(FindObjectsSortMode.None).ToList();
        Sim.Check(nests.Count >= 1, $"há casulos nos ninhos ({nests.Count})");
        int ore = save.ore, coal = save.coal;
        nests[0].Hurt(1e9f);
        Sim.Run(0.2f);
        Sim.Check(save.ore > ore && save.coal >= coal + 6, "destruir o casulo dá o prêmio");
        world.Build();
        Sim.Run(0.2f);
        Sim.Check(UnityEngine.Object.FindObjectsByType<Nest>(FindObjectsSortMode.None).Length == 0, "mina nova começa sem casulos à solta");
    }

    static void BossSpecials()
    {
        Console.WriteLine("Ataques dos últimos guardiões");
        Fresh();
        var save = Game.I.Save;
        save.bossTier = Boss.CollapseTier;
        save.health = 40;
        save.charge = 1;
        save.quotaOre = 9999; save.heart = true;
        save.alloy = 999;
        Game.I.World.Build();
        var player = Game.I.Player;
        player.Respawn();
        Sim.Press(KeyCode.B);
        var boss = Game.I.Boss;
        var seen = new System.Collections.Generic.HashSet<int>();
        for (float time = 0; time < 40 && Game.I.Boss; time += Sim.Dt)
        {
            player.Health = player.MaxHealth;
            Sim.Frame();
            if (boss.Attack >= 0) seen.Add(boss.Attack);
        }
        Sim.Check(seen.Count == 3, $"o último guardião usa os três ataques especiais ({seen.Count})");
        UnityEngine.Object.Destroy(boss.gameObject);
        Game.I.Boss = null;
        Sim.Run(3);
        Sim.Check(UnityEngine.Object.FindObjectsByType<Danger>(FindObjectsSortMode.None).Length == 0, "meteoros não ficam para trás");
    }

    static void BorerMachine()
    {
        Console.WriteLine("Tatu");
        Fresh();
        Sim.Rich();
        var save = Game.I.Save;
        save.laser = 8;
        Sim.Teleport(new Vector3(0.5f, 1.2f, -2.5f));
        Sim.Aim(new Vector3(0.5f, 0, 0.5f));
        Sim.Run(0.2f);
        Sim.Aim(new Vector3(0.5f, 0, 0.5f));
        Sim.Frame();
        Sim.Press(KeyCode.Alpha9);
        var tatu = Machine.All.FirstOrDefault(m => m.Data.kind == Machine.Borer);
        Sim.Check(tatu, "instalar o Tatu sobre a mina");
        if (!tatu) return;
        Sim.Teleport(new Vector3(0, 1, -15));
        var start = tatu.Data.position;
        int coal = save.coal;
        Sim.Run(20);
        Sim.Check(Vector3.Distance(start, tatu.Data.position) > 3 && (save.coal < coal || Sim.Get<int>(tatu, "charges") > 0), $"anda cavando e queima carvão (andou {Vector3.Distance(start, tatu.Data.position):0.0})");
        // A primeira passada começa no meio; depois da volta completa a camada de cima tem de estar limpa.
        bool inside = true;
        for (int i = 0; i < 300 && tatu.Data.position.y > start.y - 1.5f; i++)
        {
            save.coal = 999;
            Sim.Run(10);
            inside &= Mathf.Abs(tatu.Data.position.x) < World.Size / 2 && Mathf.Abs(tatu.Data.position.z) < World.Size / 2;
        }
        Sim.Check(tatu.Data.position.y < start.y - 1.5f && inside, $"termina as camadas e desce (y {tatu.Data.position.y:0.0})");
        int left = 0;
        for (int x = 0; x < World.Size; x++)
            for (int z = 0; z < World.Size; z++)
                if (Game.I.World.Has(new Vector3Int(x, 0, z))) left++;
        Sim.Check(left <= World.Size, $"a primeira camada ficou limpa (sobraram {left})");
        save.coal = 999;
        Game.I.World.Build();
        Sim.Run(2);
        Sim.Check(tatu.Data.position.y > -0.5f, $"numa mina nova ele volta para a superfície (y {tatu.Data.position.y:0.0})");
        // O carvão que ele mesmo cava reabastece o estoque, então zeramos até ele gastar tudo.
        for (int i = 0; i < 30; i++)
        {
            save.coal = 0;
            Sim.Run(2);
        }
        save.coal = 0;
        var stopped = tatu.Data.position;
        Sim.Run(5);
        Sim.Check(tatu.Idle && tatu.Data.position.Equals(stopped), "sem carvão ele para");
    }

    static void Laboratory()
    {
        Console.WriteLine("Laboratório");
        Fresh();
        var save = Game.I.Save;
        Sim.Check(!Research.Buy(Research.Industry), "sem recursos não pesquisa");
        save.ore = save.coal = save.copper = save.alloy = 100000;
        int limit = Machine.Limit(Machine.Extractor);
        Sim.Press(KeyCode.Tab);
        Sim.Check(Sim.Click("Laboratório"), "abrir o Laboratório");
        Sim.Check(Sim.Click("Expansão industrial"), "comprar pesquisa pela tela");
        Sim.Check(Research.Level(Research.Industry) == 1 && Machine.Limit(Machine.Extractor) == limit + 2 && save.ore == 98500, $"Expansão industrial aumenta o limite ({Machine.Limit(Machine.Extractor)})");
        for (int project = 0; project < Research.Count; project++)
            while (Research.Buy(project)) { }
        Sim.Check(Enumerable.Range(0, Research.Count).All(p => Research.Level(p) == Research.Max(p)), "todas as pesquisas chegam ao máximo sem invadir os bits vizinhos");
        Sim.Check(Machine.Limit(Machine.Belt) == 0, "esteira continua sem limite");
        Sim.Check(Sim.Click("Voltar"), "voltar para os upgrades");
        Sim.Press(KeyCode.Tab);
    }

    static void EndlessDepths()
    {
        Console.WriteLine("Profundidades sem fim");
        Fresh();
        var save = Game.I.Save;
        save.bossTier = Sector.All.Length - 1;
        var last = Sector.Current;
        save.bossTier = Sector.All.Length + 2;
        var deep = Sector.Current;
        Sim.Check(deep.Hardness > last.Hardness && deep.ValueMultiplier > last.ValueMultiplier && deep.Alloy > last.Alloy && deep.Ore == last.Ore, $"depois do fim o setor fica mais duro e mais valioso ({deep.Name})");
        typeof(Game).GetMethod("NewMine", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(Game.I, null);
        Sim.Run(1);
        Sim.Check(Game.I.World.OresNear(Vector3.zero, 999).Count(o => o.type.Name == deep.Ore) >= deep.Quota, "a mina do fundo sem fim comporta o objetivo");
    }

    static void CameraOptions()
    {
        Console.WriteLine("Opções");
        PlayerPrefs.DeleteAll();
        Fresh();
        Sim.Press(KeyCode.Escape);
        Sim.Check(Sim.Click("Opções") && Sim.Click("Controles") && Sim.Click("Inverter vertical"), "abrir a aba e inverter o mouse");
        Sim.Check(Settings.S.invertY, "o mouse fica invertido");
        foreach (var name in new[] { "Tela", "Gráficos", "Imagem", "Áudio", "Interface", "Jogo" }) Sim.Check(Sim.Click(name), "a aba " + name + " abre");
        Sim.Check(Sim.Click("Gráficos") && Sim.Click("Sombras das lâmpadas"), "mudar um gráfico");
        Sim.Check(Settings.S.custom, "a predefinição vira Personalizado");
        Sim.Check(Sim.Click("Controles") && Sim.Click("Teclas") && Sim.Click("Pular:"), "entrar na lista de teclas e escolher o pulo");
        Sim.Press(KeyCode.G);
        Sim.Check(Controls.Name(Controls.Act.Jump) == "G" && Controls.Name(Controls.Act.NextPart) == "Espaço", "a tecla nova troca de lugar com a antiga");
        Sim.Press(KeyCode.Escape);
        Sim.Press(KeyCode.Escape);
        Sim.Check(Sim.Click("Continuar"), "voltar para o jogo");
        Settings.Load();
        Sim.Check(Settings.S.invertY && Controls.Name(Controls.Act.Jump) == "G", "as opções ficam salvas");

        Settings.S.toggleFire = true;
        Input.Mouse0 = true;
        Input.Pressed.Add(KeyCode.W);
        Sim.Frame();
        Input.Mouse0 = false;
        Settings.S.toggleSprint = true;
        Sim.Press(KeyCode.LeftShift);
        Sim.Frame();
        Sim.Check(Controls.Sprint, "correr no modo apertar uma vez continua ligado");
        Sim.Press(KeyCode.LeftShift);
        Sim.Check(!Controls.Sprint, "e desliga no segundo aperto");

        // Espaços de save.
        Game.I.Save.ore = 777;
        Sim.Press(KeyCode.Escape);
        Sim.Check(Sim.Click("Opções") && Sim.Click("Jogo") && Sim.Click("Salvar 2") && Sim.Click("Salvar 2"), "copiar para o espaço 2");
        Game.I.Save.ore = 5;
        Sim.Check(Sim.Click("Carregar 2"), "carregar o espaço 2");
        Sim.Frame();
        Sim.Check(Game.I.Save.ore == 777 && Settings.S.slot == 1, "o jogo volta como estava no espaço 2");
        Game.I.LoadSlot(0);
        Sim.Frame();
        Sim.Check(Game.I.Save.ore == 5 && Settings.S.slot == 0, "o espaço 1 guardou o que tinha");
        PlayerPrefs.DeleteAll();
        Settings.Load();

        Console.WriteLine("Controle");
        Fresh();
        void Tap(Pad.Btn b) { Pad.RawHeld = 1 << (int)b; Sim.Frame(); Pad.RawHeld = 0; Sim.Frame(); }
        Pad.RawMove = new Vector2(0, 0.1f);
        Sim.Frame();
        Sim.Check(Controls.Move.magnitude == 0, "a zona morta ignora o drift");
        var start = Game.I.Player.transform.position;
        Pad.RawMove = new Vector2(0, 1);
        Sim.Run(0.6f);
        Pad.RawMove = Vector2.zero;
        Sim.Check(Pad.Active && Vector3.Distance(start, Game.I.Player.transform.position) > 1, "o analógico move o jogador");
        Tap(Pad.Btn.Start);
        Sim.Check(Game.I.MenuOpen, "Start pausa");
        Sim.Set(Game.I, "cursor", new Vector2(640, 255));
        Tap(Pad.Btn.A);
        Sim.Check(Sim.Get<int>(Game.I, "page") == 4, "A clica no botão sob o ponteiro");
        Tap(Pad.Btn.B);
        Sim.Check(Sim.Get<int>(Game.I, "page") == 0 && Game.I.MenuOpen, "B volta para a pausa");
        Tap(Pad.Btn.B);
        Sim.Check(!Game.I.MenuOpen, "B de novo volta ao jogo");
        int before = Sim.Get<int>(Game.I, "wheel");
        Tap(Pad.Btn.Right);
        Sim.Check(Sim.Get<int>(Game.I, "wheel") == before + 1, "o direcional troca o que construir");
        Sim.Press(KeyCode.W);
        Sim.Check(!Pad.Active, "o teclado volta a valer");
    }

    static void GraphicsDetection()
    {
        Console.WriteLine("Gráficos");
        Sim.Check(GraphicsLevel.Detect("Intel(R) UHD Graphics 620", 8000) == GraphicsLevel.Low, "Intel integrado começa no Notebook");
        Sim.Check(GraphicsLevel.Detect("AMD Radeon(TM) Graphics", 4000) == GraphicsLevel.Low, "AMD integrado começa no Notebook");
        Sim.Check(GraphicsLevel.Detect("AMD Radeon 780M", 4000) == GraphicsLevel.Low, "Radeon 780M é integrada");
        Sim.Check(GraphicsLevel.Detect("AMD Radeon RX 7800 XT", 16000) == GraphicsLevel.Ultra, "Radeon dedicada forte começa no Ultra");
        Sim.Check(GraphicsLevel.Detect("NVIDIA GeForce RTX 5070", 11994) == GraphicsLevel.Ultra, "RTX 5070 começa no Ultra");
        Sim.Check(GraphicsLevel.Detect("NVIDIA GeForce RTX 3060 Laptop GPU", 6000) == GraphicsLevel.High, "placa dedicada média começa no Altos");
        Sim.Check(GraphicsLevel.Detect("Intel(R) Arc(TM) A770 Graphics", 16000) == GraphicsLevel.Ultra, "Arc dedicada não é tratada como integrada");
    }

    static void Persistence()
    {
        Console.WriteLine("Salvar e recarregar");
        Fresh();
        var save = Game.I.Save;
        save.ore = 3000; save.autoOre = 10; save.tips = 0;
        for (int i = 0; i < 40; i++) Sim.Run(8);
        Sim.Check((save.tips & 0xE000) == 0xE000, "as dicas de calibragem, marcos e protótipos aparecem");
        save.alloy = 17; save.overclock = 3; save.relics = Relics.Bit(2, 1); save.bossTier = 2; save.coal = 100; save.ore = 5000; save.copper = 100;
        save.machines.Add(new MachineData { kind = Machine.Foundry, position = new Vector3(0, 0.2f, -15), level = 1 });
        Game.I.Persist();
        foreach (var go in GameObject.all.ToArray()) UnityEngine.Object.Destroy(go);
        UnityEngine.Object.Flush();
        Game.I = null;
        Sim.Boot();
        var loaded = Game.I.Save;
        Sim.Run(0.2f);
        Sim.Check(loaded.overclock == 3 && loaded.relics == Relics.Bit(2, 1) && loaded.bossTier == 2 && loaded.alloy >= 17, "ligas, overclock, relíquias e setor voltam do save");
        Sim.Check(Machine.All.Count == 1 && Machine.All[0].Data.kind == Machine.Foundry && Machine.All[0].Data.level == 1, "a fundição volta instalada e melhorada");
    }

    // Mede o que pesa por quadro e o que cresce com o tempo de jogo.
    static void Load()
    {
        Console.WriteLine("Carga e vazamentos");
        Fresh();
        Console.WriteLine($"        peças desenhadas na mina nova: {UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length}");
        var world = Game.I.World;
        for (int round = 0; round < 6; round++)
        {
            for (int i = 0; i < world.Caverns; i++)
                if (!world.CavernOpen(i)) world.DamageAt(world.CavernWall(i), 1e9f, 0, false);
            Sim.Run(0.2f);
            world.Build();
        }
        Sim.Check(Models.CachedBoxes < 150, $"cache de malhas não cresce com o tempo ({Models.CachedBoxes} após 6 minas)");
    }

    static Machine Place(int kind, Vector3 position)
    {
        var machine = new GameObject("Machine").AddComponent<Machine>();
        machine.transform.position = position;
        machine.Data = new MachineData { kind = kind, position = position };
        return machine;
    }

    static void Vaults()
    {
        Console.WriteLine("Cofres");
        for (int sector = 0; sector < 8; sector++)
        {
            Fresh();
            Sim.Rich();
            Game.I.Save.bossTier = sector;
            Game.I.Save.vaultsOpened = sector;
            Game.I.World.Build();
            Sim.Run(0.2f);
            var vault = GameObject.all.Select(g => g.GetComponent<Vault>()).First(v => v);
            var plates = Sim.Get<List<(Vector3 position, Renderer view)>>(vault, "plates").Select(p => p.position).ToList();
            var switches = Sim.Get<List<(Switch target, Renderer view)>>(vault, "switches").Select(p => p.target).ToList();
            var player = Game.I.Player;
            // Máquinas nas placas (todas menos a última, onde o jogador fica), mirando de perto.
            bool placed = true;
            for (int i = 0; i < plates.Count - 1; i++)
            {
                var p = plates[i];
                Sim.Teleport(p + new Vector3(0, 2.5f, -2.5f));
                Sim.Aim(p + Vector3.up * 0.1f);
                int n = Machine.All.Count;
                Sim.Press(i % 2 == 0 ? KeyCode.Alpha1 : KeyCode.Alpha3);
                placed &= Machine.All.Count == n + 1;
            }
            if (plates.Count > 0) Sim.Teleport(plates[plates.Count - 1] + Vector3.up * 1.2f);
            else Sim.Teleport(new Vector3(0, 1, -10));
            Sim.Run(1);
            // Alvos: gira e atira em cada um.
            float taken = 0;
            // Ordem de tiro: por tamanho nos enigmas de sequência, 2º-3º-4º no de fiação.
            var shots = sector == 6 ? new List<Switch> { switches[1], switches[2], switches[3] }
                : sector == 5 || sector == 7 ? switches.OrderBy(t => t.transform.localScale.x).ToList() : switches;
            if (sector == 5)
            {
                // Começar pelo maior não pode acender nada.
                Input.Mouse0 = true;
                for (int i = 0; i < 40; i++) { Sim.Aim(shots[shots.Count - 1].transform.position); Sim.Frame(); }
                Input.Mouse0 = false;
                Sim.Check(switches.All(t => t.Lit <= 0), "alvo fora da ordem não acende");
                Sim.Run(1);
            }
            // No último, os alvos ficam acesos: dá para atirar do meio e só depois subir na placa.
            if (sector == 7) { Sim.Teleport(new Vector3(0, 1, -10)); Sim.Run(0.5f); }
            foreach (var target in shots)
            {
                bool before = target.Lit > 0;
                Input.Mouse0 = true;
                for (int i = 0; i < 40 && (target.Lit > 0) == before; i++) { Sim.Aim(target.transform.position); Sim.Frame(); taken += Sim.Dt; }
                Input.Mouse0 = false;
                Sim.Run(0.5f);
            }
            if (sector == 7) Sim.Teleport(plates[plates.Count - 1] + Vector3.up * 1.2f);
            Sim.Run(1);
            Sim.Run(0.2f);
            Sim.Check(Game.I.Save.vaultsOpened == sector + 1, $"cofre {sector + 1}: {plates.Count} placas, {switches.Count} alvos" + (placed ? "" : " (não deu para instalar máquina numa placa)"));
        }
    }

    static void Menus()
    {
        Console.WriteLine("Menus");
        Fresh();
        Sim.Rich();
        Sim.Press(KeyCode.F3);
        Sim.Press(KeyCode.F4);
        Sim.Run(61);
        string pace = System.IO.File.Exists(Game.PacePath) ? System.IO.File.ReadAllText(Game.PacePath) : "";
        int columns = Game.PaceHeader.Split(';').Length;
        Sim.Check(Game.I.ShowDiagnostics && pace.Contains(";marcado_pelo_jogador;") && pace.Contains(";amostra;")
            && pace.Trim().Split('\n').All(line => line.Split(';').Length == columns), "F3 mostra o painel e o ritmo vai para o arquivo");
        Sim.Press(KeyCode.Escape);
        Sim.Check(Time.timeScale == 0 && Sim.Click("Controles") && Sim.Click("Voltar") && Sim.Click("Conquistas") && Sim.Click("Voltar") && Sim.Click("Continuar") && Time.timeScale == 1, "pausa, controles e conquistas");
        Sim.Press(KeyCode.Tab);
        for (int i = 0; i < 7; i++) Sim.Click("Raio de explosão");
        Sim.Check(Game.I.Save.radius == 4, $"raio para no nível 4 ({Game.I.Save.radius})");
        Sim.Check(Sim.Click("Mini-drone") && Sim.Click("Mobilidade") && Sim.Click("Dano do laser") && Sim.Click("Vida máxima"), "comprar os outros upgrades");
        Sim.Check(Sim.Click("Nova escavação"), "nova escavação");
        Sim.Run(1);
        Sim.Check(System.IO.File.ReadAllText(Game.PacePath).Contains(";primeiro_upgrade;"), "o primeiro upgrade vira marco");
        Sim.Run(20);
        Sim.Check(Game.I.Save.blocksMined > 0, $"drone minera sozinho ({Game.I.Save.blocksMined} blocos)");
        Sim.Press(KeyCode.Tab);
        Sim.Click("Apagar save");
        Sim.Check(Game.I.Save.radius == 4, "um clique não apaga");
        Sim.Click("Clique de novo");
        Sim.Run(0.5f);
        Sim.Check(Game.I.Save.radius == 0 && Game.I.Save.ore < 1000 && Machine.All.Count == 0, "segundo clique apaga");
    }

    // Luta parado andando de lado, com torres e sem esquivar de propósito: um jogador mediano.
    static void Bosses()
    {
        Console.WriteLine("Bosses (robô com laser nv = 7 + 4 x guardiões, vida nv 2 x guardiões, sem torres)");
        for (int tier = 0; tier < Sector.All.Length; tier++)
        {
            Fresh();
            var save = Game.I.Save;
            save.bossTier = tier;
            save.laser = 7 + tier * 4;
            save.health = tier * 2;
            save.charge = 1;
            save.quotaOre = 9999; save.heart = true;
            save.coal = 100; save.ore = 2000; save.copper = 100; save.alloy = 999;
            Game.I.World.Build();
            var player = Game.I.Player;
            player.Respawn();
            Sim.Press(KeyCode.B);
            Sim.Check(Game.I.Boss != null, $"invocar guardião {tier + 1}");
            float time = 0;
            int deaths = save.deaths, kits = 0;
            while (save.bossTier == tier && time < 600)
            {
                if (!Game.I.Boss)
                {
                    // Caiu: tenta de novo.
                    save.charge = 1;
                    Sim.Press(KeyCode.B);
                }
                var boss = Game.I.Boss;
                var target = boss.transform.position;
                if (boss.Shielded)
                {
                    var pylon = UnityEngine.Object.FindObjectsByType<Pylon>(FindObjectsSortMode.None).FirstOrDefault(p => p.gameObject.activeSelf);
                    if (pylon) target = pylon.transform.position;
                }
                Sim.Aim(target);
                Input.Mouse0 = true;
                Input.Held.Clear();
                Input.Held.Add((int)(time / 1.2f) % 2 == 0 ? KeyCode.A : KeyCode.D);
                if (player.Health < player.MaxHealth - 60 && save.ore >= 40 && save.coal >= 3) { int c = save.coal; Sim.Press(KeyCode.H); if (save.coal < c) kits++; }
                Sim.Frame();
                time += Sim.Dt;
            }
            Input.Mouse0 = false;
            Input.Held.Clear();
            Console.WriteLine($"        guardião {tier + 1}: {(save.bossTier > tier ? "vencido" : "NÃO vencido")} em {time:0} s, quedas {save.deaths - deaths}, kits {kits}");
            if (save.bossTier > tier && save.choosing) { Sim.Frame(); if (tier == Sector.All.Length - 1) Sim.Click("CONTINUAR"); Sim.Check(Sim.Click("Laser", "Dissipador", "Sifão", "Veio", "Propulsor", "Fortuna", "Mestre", "Couraça", "Alquimia"), "escolher módulo"); }
        }
    }
}
