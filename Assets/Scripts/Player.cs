using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class Player : MonoBehaviour
{
    public float Health;
    public float MaxHealth => 100 + Game.I.Save.health * 25 + SkillTree.Health;

    // Raio da explosão por nível: vizinhos, arestas, cantos e depois a segunda camada.
    public static readonly float[] BlastRadius = { 0, 1f, 1.42f, 1.75f, 2f };
    // Os vizinhos levam só parte do dano: o raio ajuda, mas não varre a mina.
    public const float Splash = 0.35f;

    CharacterController body;
    Camera cam;
    Light headlamp;
    Transform tool;
    ViewModel view;
    LineRenderer beam, rope;
    Vector3 velocity, hookPoint, wallNormal;
    Vector2 smoothed;
    public Vector3 Velocity => velocity;
    public bool Grounded => body.isGrounded;
    public bool Sliding => sliding;
    public float HurtAt = -10; // para a moldura vermelha da interface
    public bool Cannon;
    public float Heat;
    public bool Overheated;
    public string Target = "";
    float coyote, shake, pitch, roll, dashTime, dashCooldown, invulnerable, fireTimer;
    int jumps;
    bool slamming;
    int dashes = 1;
    // Habilidades ganhas dos guardiões.
    public bool CanSlam => Game.I.Save.bossTier >= 2;
    public bool CanGlide => Game.I.Save.bossTier >= 3;
    // Mochila a jato: vem com a primeira grande meta e ganha fôlego a cada nova.
    public float MaxFuel => Game.I.TargetsReached > 0 ? 0.8f + 0.6f * Game.I.TargetsReached + SkillTree.Fuel : 0;
    public float Fuel { get; private set; }
    int MaxDashes => Game.I.Save.bossTier >= 4 ? 2 : 1;
    int AirJumps => Modules.Has(Modules.Jump) ? 2 : 1;
    bool hooked, sliding, wallRunning;
    float groundedFor, dashEntry;
    Vector3 carry; // empurrão da esteira, levado junto no pulo

    void Awake()
    {
        body = GetComponent<CharacterController>();
        body.height = 1.8f;
        body.radius = 0.35f;
        cam = new GameObject("Camera").AddComponent<Camera>();
        cam.tag = "MainCamera";
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.allowMSAA = true;
        cam.backgroundColor = new Color(0.03f, 0.05f, 0.08f);
        cam.nearClipPlane = 0.05f;
        cam.allowHDR = true;
        cam.gameObject.AddComponent<Post>();
        // Lanterna do capacete.
        var lamp = cam.gameObject.AddComponent<Light>();
        lamp.type = LightType.Spot;
        lamp.spotAngle = 85;
        lamp.range = 22;
        lamp.color = new Color(1f, 0.85f, 0.65f);
        lamp.shadows = LightShadows.Soft;
        headlamp = lamp;
        view = ViewModel.Create(cam.transform);
        toolRoot = cam.transform;
        tool = view.transform;
        cam.gameObject.AddComponent<AudioListener>();
        cam.gameObject.AddComponent<AudioOutput>();
        cam.transform.SetParent(transform, false);
        cam.transform.localPosition = Vector3.up * 0.6f;
        beam = Line("Laser", new Color(1f, 0.2f, 0.4f), 0.04f);
        rope = Line("Gancho", new Color(0.2f, 0.9f, 1f), 0.025f);
    }

    void Start() => Respawn();

    LineRenderer Line(string label, Color color, float width)
    {
        var line = new GameObject(label).AddComponent<LineRenderer>();
        line.sharedMaterial = Game.Beam(color, 1.5f);
        line.widthMultiplier = width;
        line.enabled = false;
        return line;
    }

    public void Return()
    {
        float health = Health;
        Respawn();
        Health = health;
    }

    public void Respawn()
    {
        body.enabled = false;
        transform.position = new Vector3(0, 2, -World.Size / 2f - 2);
        body.enabled = true;
        velocity = pull = carry = Vector3.zero;
        hooked = false;
        slamming = false;
        sliding = false;
        dashTime = 0;
        Heat = 0;
        Overheated = false;
        Health = MaxHealth;
    }

    Transform toolRoot;

    // Save apagado: a ferramenta volta ao modelo inicial, sem peças de evolução nem protótipos.
    public void NewTool()
    {
        Destroy(view.gameObject);
        view = ViewModel.Create(toolRoot);
    }

    public void Shake(float amount)
    {
        shake = Mathf.Max(shake, amount);
        Pad.Rumble(amount);
    }

    // Puxão do guardião: move sem mexer na velocidade, então dá para lutar contra.
    // Entra no mesmo Move do resto: um Move só na horizontal faria o jogo achar que o jogador está no ar.
    Vector3 pull;
    public void Drag(Vector3 motion) => pull += motion;

    public void Hurt(float damage)
    {
        if (Modules.Has(Modules.Armor)) damage *= 0.75f;
        if (invulnerable > 0) return;
        damage *= SkillTree.Armor;
        Health -= damage;
        invulnerable = 0.4f;
        Shake(0.25f);
        HurtAt = Time.time;
        Game.I.Sound.Hurt();
        if (Health > 0) return;
        Game.I.Save.deaths++;
        Game.I.Announce("VOCÊ CAIU: nada foi perdido");
        if (Game.I.Boss) { Destroy(Game.I.Boss.gameObject); Game.I.Boss = null; Game.I.Charge = 1; }
        foreach (var e in Enemy.All.ToArray()) Destroy(e.gameObject);
        Shot.Clear();
        Respawn(); // minério e upgrades permanecem
    }

    void Update()
    {
        beam.enabled = false;
        rope.enabled = false;
        tool.gameObject.SetActive(!Game.I.Title);
        if (Game.I.Title)
        {
            // Câmera do título: gira devagar ao redor da mina.
            float angle = Time.unscaledTime * 0.09f;
            cam.transform.position = new Vector3(Mathf.Sin(angle) * 22, 12, Mathf.Cos(angle) * 22);
            cam.transform.LookAt(Vector3.down * 2);
            return;
        }
        if (Game.I.MenuOpen) return;
        float dt = Time.deltaTime;
        cam.farClipPlane = Settings.S.distance == 0 ? 70 : Settings.S.distance == 1 ? 120 : 170;
        dashCooldown -= dt;
        invulnerable -= dt;
        Look();
        Move(dt);
        // Quanto mais fundo, mais escuro, com mais poeira e mais lanterna.
        float deep = Mathf.Clamp01(-transform.position.y / 12);
        headlamp.intensity = Mathf.Lerp(0.3f, 2.2f, deep);
        RenderSettings.ambientLight = Color.Lerp(new Color(0.42f, 0.48f, 0.66f), new Color(0.16f, 0.16f, 0.23f), deep);
        RenderSettings.fogDensity = Mathf.Lerp(0.012f, 0.045f, deep);
        if (Controls.Swap && Game.I.Save.bossTier >= 1) { Cannon = !Cannon; Game.I.Sound.Click(); }
        if (Game.I.Save.bossTier == 0) Cannon = false;
        if (Cannon) Blast(dt);
        else Shoot(dt);
        if (Controls.Surface && !Game.I.Boss) Return();
        Health = Mathf.Min(MaxHealth, Health + dt * (2 + SkillTree.Regen));
        if (transform.position.y < -World.Depth - 10) Respawn();
    }

    void Look()
    {
        var s = Settings.S;
        Vector2 look = Controls.Look * s.sensitivity;
        // Suavização opcional: em zero, o movimento passa direto.
        smoothed = s.smoothing > 0 ? smoothed * s.smoothing + look * (1 - s.smoothing) : look;
        transform.Rotate(0, s.invertX ? -smoothed.x : smoothed.x, 0);
        pitch = Mathf.Clamp(pitch - (s.invertY ? -smoothed.y : smoothed.y), -89, 89);
        // No controle o analógico dá velocidade de giro, não deslocamento.
        var turn = Pad.Look * (170 * s.padSensitivity * Time.deltaTime);
        transform.Rotate(0, turn.x, 0);
        pitch = Mathf.Clamp(pitch - (s.padInvertY ? -turn.y : turn.y), -89, 89);
        cam.transform.localRotation = Quaternion.Euler(pitch, 0, roll);
        shake = Mathf.Max(0, shake - Time.deltaTime);
        cam.transform.localPosition = Vector3.up * 0.6f + Random.insideUnitSphere * shake * 0.3f * s.shake;
    }

    void Move(float dt)
    {
        Vector2 input = Vector2.ClampMagnitude(Controls.Move, 1);
        Vector3 wish = transform.right * input.x + transform.forward * input.y;
        bool grounded = body.isGrounded;
        coyote = grounded ? 0.12f : coyote - dt;
        if (grounded) { jumps = AirJumps; if (velocity.y < 0 && !hooked) velocity.y = -2; }

        Vector3 flat = new Vector3(velocity.x, 0, velocity.z);

        // Deslize: ganha impulso ao começar e perde aos poucos.
        // Começa só ao apertar; segurando, continua enquanto houver embalo.
        bool wantSlide = Controls.Slide && grounded && (sliding ? flat.magnitude > 4 : Controls.SlidePressed && flat.magnitude > 5);
        if (wantSlide && !sliding) flat = flat.normalized * (flat.magnitude + 5);
        sliding = wantSlide;

        float speed = (Controls.Sprint ? 11 : 7) * SkillTree.Speed;
        // Ao pousar há um instante sem atrito: dá para emendar deslize ou pulo sem perder o embalo.
        groundedFor = grounded ? groundedFor + dt : 0;
        float control = sliding ? 0.7f : grounded && (groundedFor > 0.15f || flat.magnitude <= speed) ? 12 : 2.5f;
        Vector3 target = sliding ? Vector3.zero : wish * speed;
        // No ar, sem comando, o embalo é mantido.
        float pace = flat.magnitude;
        if (dashTime <= 0 && !grounded && pace > speed && Vector3.Dot(wish, flat) > 0)
            // Mais rápido que a corrida e indo junto: o comando só faz curva, sem frear para a corrida.
            flat = (flat + wish * (control * speed * dt)).normalized * Mathf.Max(speed, pace - 3 * dt);
        else if (dashTime <= 0 && (grounded || wish.sqrMagnitude > 0)) flat = Vector3.Lerp(flat, target, control * dt);
        velocity.x = flat.x;
        velocity.z = flat.z;

        // Wall run: no ar, correndo para a frente, encostado numa parede.
        wallRunning = false;
        float side = 0;
        if (!grounded && input.y > 0)
            foreach (int s in new[] { -1, 1 })
                if (Physics.Raycast(transform.position, transform.right * s, out var hit, 0.9f) && Mathf.Abs(hit.normal.y) < 0.1f && !hit.collider.GetComponent<Block>())
                {
                    wallRunning = true;
                    wallNormal = hit.normal;
                    side = s;
                    jumps = AirJumps;
                }
        roll = Mathf.Lerp(roll, Settings.S.tilt ? side * 12 : 0, 8 * dt);

        if (Controls.Jump)
        {
            if (wallRunning) velocity = wallNormal * 8 + transform.forward * 9 + Vector3.up * 8;
            else if (coyote > 0) { velocity.y = 8; coyote = 0; }
            else if (jumps > 0) { velocity.y = 8; jumps--; }
        }

        velocity.y -= (wallRunning && velocity.y < 0 ? 4 : 22) * dt;
        if (wallRunning) velocity.y = Mathf.Max(velocity.y, -1.5f);

        float mobility = 1 + Game.I.Save.mobility * 0.15f;
        if (dashCooldown <= 0 && dashes < MaxDashes)
        {
            dashes++;
            if (dashes < MaxDashes) dashCooldown = 1.2f * SkillTree.Dash / mobility;
        }
        if (Controls.Dash && dashes > 0 && dashTime <= 0)
        {
            Vector3 dir = wish.sqrMagnitude > 0 ? wish.normalized : transform.forward;
            dashEntry = new Vector3(velocity.x, 0, velocity.z).magnitude;
            velocity = dir * 24 * mobility;
            dashTime = 0.18f;
            invulnerable = 0.35f;
            if (dashes == MaxDashes) dashCooldown = 1.2f * SkillTree.Dash / mobility;
            dashes--;
        }
        if (dashTime > 0)
        {
            dashTime -= dt;
            velocity.y = 0;
            if (dashTime <= 0) velocity = Vector3.ClampMagnitude(velocity, Mathf.Max(12, dashEntry));
        }

        Hook(dt, mobility);
        if (grounded) Fuel = Mathf.Min(MaxFuel, Fuel + MaxFuel * dt);
        // Só depois do pico do pulo, para o pulo normal continuar igual.
        else if (Fuel > 0 && !hooked && !slamming && Controls.JumpHeld && velocity.y < 2)
        {
            velocity.y = Mathf.Min(6, velocity.y + 60 * dt);
            Fuel -= dt;
        }
        // Planar: segure o pulo durante a queda.
        if (CanGlide && !grounded && !hooked && Controls.JumpHeld && velocity.y < -3) velocity.y = -3;
        // Impacto: agache no ar para descer como um martelo e abrir o chão.
        if (CanSlam && !grounded && Controls.SlidePressed && !slamming)
        {
            slamming = true;
            hooked = false;
        }
        if (slamming) velocity = new Vector3(0, -34, 0);
        var carrier = grounded ? Belts.At(transform.position + Vector3.down * 0.7f) : null;
        if (carrier)
        {
            carry = Belts.Directions[carrier.Data.direction] * (carrier.Powered ? 6 : 3);
            body.Move(carry * dt);
        }
        else
        {
            if (!grounded) velocity += carry; // saiu da esteira no ar
            carry = Vector3.zero;
        }
        var flags = body.Move(velocity * dt + pull);
        pull = Vector3.zero;
        if (slamming && (flags & CollisionFlags.Below) != 0) Slam();
        if ((flags & CollisionFlags.Above) != 0 && velocity.y > 0) velocity.y = 0;
        if ((flags & CollisionFlags.Sides) != 0) { velocity.x = body.velocity.x; velocity.z = body.velocity.z; }
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Settings.S.fov + (Settings.S.speedFov ? Mathf.Min(velocity.magnitude, 30) * 0.6f : 0), 6 * dt);
    }

    void Slam()
    {
        slamming = false;
        velocity = Vector3.zero;
        invulnerable = 0.3f;
        Shake(0.45f);
        Game.I.Sound.Boom();
        float damage = (80 + Game.I.Save.laser * 20) * Relics.Damage;
        Effects.Burst(transform.position + Vector3.down * 0.8f, new Color(1f, 0.7f, 0.3f), 25, 7);
        if (Physics.Raycast(transform.position, Vector3.down, out var hit, 2))
        {
            var block = hit.collider.GetComponent<Block>();
            if (block) Game.I.World.Damage(block, damage, 1.6f);
        }
        foreach (var enemy in Enemy.All.ToArray())
            if (Vector3.Distance(enemy.transform.position, transform.position) < 3.5f) enemy.Hurt(damage);
    }

    void Hook(float dt, float mobility)
    {
        if (Controls.Hook && Physics.Raycast(cam.transform.position, cam.transform.forward, out var hit, 30 * mobility))
        {
            hooked = true;
            hookPoint = hit.point;
            if (body.isGrounded) velocity.y = 6;
        }
        if (!Controls.HookHeld) hooked = false;
        if (!hooked) return;
        Vector3 to = hookPoint - transform.position;
        if (to.magnitude < 1.5f) { hooked = false; return; }
        velocity += to.normalized * 55 * mobility * dt;
        velocity = Vector3.ClampMagnitude(velocity, 28 * mobility);
        Draw(rope, hookPoint, -0.25f);
    }

    public Block Aimed { get; private set; } // o que o laser está minerando (os drones seguem)
    int shots;
    WeakSpot weak;
    public WeakSpot Weak => weak;

    // Nova de Calor: o superaquecimento explode a rocha e os inimigos em volta.
    void Overload()
    {
        float damage = (10 + Game.I.Save.laser * 6) * Relics.Damage * 10;
        Game.I.World.Nova(World.CellAt(transform.position), damage);
        Spectacle.Ring(transform.position, new Color(1f, 0.45f, 0.1f), 5);
        Spectacle.Ring(transform.position + Vector3.up * 0.6f, new Color(1f, 0.75f, 0.2f), 3.5f);
        foreach (var enemy in Enemy.All.ToArray())
            if (Vector3.Distance(enemy.transform.position, transform.position) < 4) enemy.Hurt(damage);
        Effects.Flash(transform.position, new Color(1f, 0.45f, 0.1f), 8);
        Effects.Burst(transform.position, new Color(1f, 0.45f, 0.1f), 60, 9);
        Game.I.Sound.Boom();
        Shake(0.3f);
    }

    // Só o bloco mirado racha: um valor global no shader, sem material por bloco.
    static void Cracks(Block block)
    {
        var at = block ? block.transform.position : Vector3.zero;
        Shader.SetGlobalVector("_Crack", new Vector4(at.x, at.y, at.z, block ? Game.I.World.DamageOf(block.Cell) : 0));
    }

    void Shoot(float dt)
    {
        fireTimer -= dt;
        bool firing = Controls.Fire && !Overheated;
        Heat = Mathf.Clamp01(Heat + (firing ? (Modules.Has(Modules.Cooling) ? 0.132f : 0.22f) * Relics.Heat * Works.Heat * SkillTree.Heat * (Anomaly.Furious ? 0 : 1) : -0.6f * SkillTree.Cooling) * dt);
        if (Heat >= 1 && !Overheated && Prototypes.Has(Prototypes.Nova)) Overload();
        if (Heat >= 1) Overheated = true;
        if (Heat < SkillTree.Recover) Overheated = false;

        var ray = new Ray(cam.transform.position, cam.transform.forward);
        bool found = Physics.Raycast(ray, out var hit, 40);
        var block = found ? hit.collider.GetComponent<Block>() : null;
        Target = block ? Game.I.World.Describe(block) : "";
        Cracks(block);
        Aimed = firing ? block : null;
        if (!firing) return;
        Draw(beam, found ? hit.point : ray.GetPoint(40), 0.25f);
        if (!found || fireTimer > 0) return;
        fireTimer = 0.12f * SkillTree.FireRate;
        Effects.Burst(hit.point + hit.normal * 0.1f, new Color(1f, 0.6f, 0.3f), 2, 2.5f, 0.05f);
        view.Fire(0.3f);
        float damage = (10 + Game.I.Save.laser * 6) * Relics.Damage;
        if (block)
        {
            var cell = block.Cell;
            // Na grade, o eixo y cresce para baixo.
            var behind = cell + new Vector3Int(-Mathf.RoundToInt(hit.normal.x), Mathf.RoundToInt(hit.normal.y), -Mathf.RoundToInt(hit.normal.z));
            float mined = damage * Prototypes.HeatBonus(Heat) * SkillTree.Temper(Heat);
            if (SkillTree.Roll(SkillTree.Crit)) mined *= 3;
            if (!weak) weak = WeakSpot.Create();
            float strike = weak.Strike(block, hit.point, hit.normal, mined);
            mined *= strike > 1 ? strike + SkillTree.WeakBonus : strike;
            Game.I.World.Damage(block, mined, BlastRadius[Mathf.Min(Game.I.Save.radius, BlastRadius.Length - 1)] + SkillTree.Splash, true, Splash);
            if (Prototypes.Has(Prototypes.Echo) && ++shots % Prototypes.EchoEvery == 0)
            {
                Game.I.World.DamageAt(cell, mined * 3, 2.5f, true);
                Effects.Flash(hit.point, new Color(0.4f, 0.9f, 1f), 6);
                Spectacle.Ring(hit.point, new Color(0.4f, 0.9f, 1f), 2.5f);
                Shake(0.15f);
            }
            if (Modules.Has(Modules.Pierce) || SkillTree.Roll(SkillTree.Drill)) Game.I.World.DamageAt(behind, damage, 0, true);
        }
        var boss = hit.collider.GetComponentInParent<Boss>();
        if (boss) boss.Hurt(damage);
        var enemy = hit.collider.GetComponent<Enemy>();
        if (enemy) enemy.Hurt(damage);
        var target = hit.collider.GetComponent<Switch>();
        if (target) target.Activate();
        var other = hit.collider.GetComponent<Breakable>();
        if (other) other.Hurt(damage);
    }

    // Canhão de pulso: rajada curta e forte para combate; não minera.
    void Blast(float dt)
    {
        Aimed = null;
        fireTimer -= dt;
        Heat = Mathf.Clamp01(Heat - 0.6f * dt);
        if (Heat < 0.3f) Overheated = false;
        Target = "";
        Cracks(null);
        if (!Controls.Fire || fireTimer > 0) return;
        fireTimer = 0.7f;
        Shake(0.15f);
        view.Fire(1);
        Game.I.Sound.Boom();
        Effects.Flash(cam.transform.position + cam.transform.forward, new Color(0.5f, 0.8f, 1f), 4);
        float damage = (14 + Game.I.Save.laser * 5) * Relics.Damage * SkillTree.Cannon;
        for (int i = 0; i < 7; i++)
        {
            var direction = (cam.transform.forward + Random.insideUnitSphere * 0.07f).normalized;
            if (!Physics.Raycast(cam.transform.position, direction, out var hit, 25)) continue;
            World.Burst(hit.point, new Color(0.4f, 0.8f, 1f), 1);
            var boss = hit.collider.GetComponentInParent<Boss>();
            if (boss) boss.Hurt(damage);
            var enemy = hit.collider.GetComponent<Enemy>();
            if (enemy) enemy.Hurt(damage);
            var target = hit.collider.GetComponent<Switch>();
            if (target) target.Activate();
            var other = hit.collider.GetComponent<Breakable>();
            if (other) other.Hurt(damage);
        }
    }

    void Draw(LineRenderer line, Vector3 end, float side)
    {
        line.enabled = true;
        line.SetPosition(0, side > 0 ? tool.TransformPoint(0, 0, 0.3f) : cam.transform.TransformPoint(side, -0.2f, 0.4f));
        line.SetPosition(1, end);
    }
}
