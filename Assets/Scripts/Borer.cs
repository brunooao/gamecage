using UnityEngine;

// Tatu: tuneladora que cava a camada em vaivém e desce um nível quando termina.
// Abre um corredor de dois blocos de altura na direção em que foi instalada.
public partial class Machine
{
    void Crawl(float dt)
    {
        transform.rotation = Quaternion.Euler(0, Data.direction * 90, 0);
        transform.position = Vector3.MoveTowards(transform.position, Data.position, 4 * dt);
    }

    void Bore()
    {
        timer = 0.6f;
        if (charges <= 0)
        {
            Idle = Game.I.Save.coal <= 0;
            if (Idle) return;
            Game.I.Save.coal--;
            Meter.Add(Meter.Coal, -1);
            charges = 16 + Data.level * 4;
        }
        // Rocha onde ele está = a mina foi refeita em volta: volta para a superfície.
        var here = World.CellAt(Data.position + Vector3.up * 0.3f);
        // O coração selado não conta: o Tatu passa por ele sem cavar.
        if (Game.I.World.Has(here) && !Game.I.World.IsSealed(here))
        {
            Data.position = new Vector3(Data.position.x, 0.2f, Data.position.z);
            transform.position = Data.position;
        }
        var floor = World.CellAt(Data.position + Vector3.down * 0.7f);
        Idle = floor.y >= World.Depth; // chegou ao fundo
        if (Idle) return;

        // Data.lane guarda para que lado vão as faixas (direção + 1; zero = ainda não escolhido).
        if (Data.lane == 0) Data.lane = (Data.direction + 1) % 4 + 1;
        var next = World.CellAt(World.CellPosition(floor) + Belts.Directions[Data.direction]);
        bool turning = !World.Inside(next);
        if (turning)
        {
            next = World.CellAt(World.CellPosition(floor) + Belts.Directions[Data.lane - 1]);
            if (!World.Inside(next))
            {
                // Camada pronta: desce um nível e volta varrendo para o outro lado.
                Data.lane = (Data.lane + 1) % 4 + 1;
                Data.direction = (Data.direction + 2) % 4;
                Data.position += Vector3.down;
                charges--;
                return;
            }
        }
        charges--;
        var world = Game.I.World;
        var head = next + new Vector3Int(0, -1, 0); // y cresce para baixo
        var solid = world.Has(head) && !world.IsSealed(head) ? head : next;
        if (world.Has(solid) && !world.IsSealed(solid))
        {
            Fire(World.CellPosition(solid));
            Game.I.Feeding = this;
            world.DamageAt(solid, (30 + Game.I.Save.laser * 6) * Power, 0, false);
            Game.I.Feeding = null;
            return;
        }
        Data.position = World.CellPosition(next) + Vector3.up * 0.7f;
        if (turning) Data.direction = (Data.direction + 2) % 4;
        art.Work(Data.position);
    }
}
