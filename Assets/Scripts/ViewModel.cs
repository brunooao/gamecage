using System.Collections.Generic;
using UnityEngine;

// Animação da ferramenta na mão: balanço, atraso ao olhar, recuo, corrida, pouso, troca de arma.
public class ViewModel : MonoBehaviour
{
    Transform laser, cannon;
    readonly List<Transform> coils = new List<Transform>();
    Transform pump;
    Light muzzle;
    Arms arms;
    float squeeze;
    Vector3 sway;
    float stride, kick, dip, fall, swap = 1, spin;
    bool wasCannon, wasGrounded = true;
    int installed; // protótipos já montados na ferramenta
    // A ferramenta cresce com o laser: como a escova que vira máquina nos jogos de limpeza.
    public static readonly int[] TierLevels = { 10, 25, 45 };
    static readonly string[] TierNames = { "FERRAMENTA REFORÇADA", "FERRAMENTA DE CRISTAL", "FERRAMENTA ESTELAR" };
    public int Tier { get; private set; }
    bool fitted; // já conferiu o save: evoluções antigas não são anunciadas de novo
    Transform halo;

    // A ferramenta é encolhida em direção à câmera: na tela fica igual, mas não atravessa paredes.
    const float Shrink = 0.5f;
    static readonly Vector3 Rest = new Vector3(0.23f, -0.19f, 0.5f);

    public static ViewModel Create(Transform camera)
    {
        var root = new GameObject("Ferramenta").transform;
        root.SetParent(camera, false);
        root.localPosition = Rest * Shrink;
        root.localScale = Vector3.one * Shrink;
        var view = root.gameObject.AddComponent<ViewModel>();
        view.laser = Models.Tool(root);
        view.cannon = Models.Cannon(root);
        foreach (var child in view.laser.GetComponentsInChildren<Transform>())
            if (child.name == "Bobina") view.coils.Add(child);
        foreach (var child in view.cannon.GetComponentsInChildren<Transform>())
            if (child.name == "Embolo") view.pump = child;
        view.arms = new Arms(root);
        // Colados na câmera, fariam sombras enormes na caverna.
        foreach (var part in root.GetComponentsInChildren<Renderer>())
        {
            part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
#if !GAMECAGE_SIM
            part.rayTracingMode = UnityEngine.Experimental.Rendering.RayTracingMode.Off;
#endif
        }
        view.cannon.gameObject.SetActive(false);
        view.muzzle = new GameObject("Boca").AddComponent<Light>();
        view.muzzle.type = LightType.Point;
        view.muzzle.range = 4;
        view.muzzle.intensity = 0;
        view.muzzle.transform.SetParent(root, false);
        view.muzzle.transform.localPosition = new Vector3(0, 0, 0.34f);
        return view;
    }

    static readonly Color[] Colors =
    {
        new Color(1f, 0.45f, 0.15f), new Color(0.9f, 0.9f, 0.3f), new Color(0.3f, 0.9f, 1f), new Color(0.3f, 1f, 0.5f),
        new Color(0.45f, 0.6f, 1f), new Color(0.8f, 0.4f, 1f), new Color(1f, 0.2f, 0.25f),
    };

    // Cada protótipo instalado vira uma célula acesa na lateral da ferramenta.
    void Mount()
    {
        for (int i = 0; i < Prototypes.Count; i++)
        {
            if (!Prototypes.Has(i) || (installed & (1 << i)) != 0) continue;
            installed |= 1 << i;
            var color = Colors[i];
            var at = new Vector3(-0.062f, 0.035f, -0.07f + i * 0.04f);
            foreach (var part in new[]
            {
                Game.Shape(PrimitiveType.Cube, at, new Vector3(0.018f, 0.04f, 0.028f), new Color(0.15f, 0.16f, 0.2f), 0, laser),
                Game.Shape(PrimitiveType.Sphere, at + new Vector3(-0.012f, 0, 0), Vector3.one * 0.022f, color, 1.2f, laser),
            })
            {
                Destroy(part.GetComponent<Collider>());
                part.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }

    void Evolve()
    {
        int wanted = 0;
        while (wanted < TierLevels.Length && Game.I.Save.laser >= TierLevels[wanted]) wanted++;
        bool announce = fitted;
        fitted = true;
        while (Tier < wanted)
        {
            if (Tier == 0)
                foreach (int s in new[] { -1, 1 })
                {
                    Part(laser, PrimitiveType.Cube, new Vector3(s * 0.052f, -0.01f, 0.07f), new Vector3(0.014f, 0.02f, 0.26f), new Color(0.75f, 0.78f, 0.85f), 0);
                    Part(laser, PrimitiveType.Cube, new Vector3(s * 0.061f, -0.01f, 0.07f), new Vector3(0.004f, 0.006f, 0.22f), new Color(1f, 0.6f, 0.15f), 1.4f);
                }
            else if (Tier == 1)
            {
                var gem = Part(laser, PrimitiveType.Cube, new Vector3(0, 0.082f, 0.03f), Vector3.one * 0.032f, new Color(0.35f, 0.95f, 1f), 1.5f);
                gem.localRotation = Quaternion.Euler(45, 0, 45);
                for (int i = 0; i < 3; i++)
                    Part(laser, PrimitiveType.Cube, new Vector3(0, 0.052f, -0.03f + i * 0.06f), new Vector3(0.05f, 0.008f, 0.012f), new Color(0.35f, 0.95f, 1f), 1.2f);
            }
            else
            {
                halo = new GameObject("Halo").transform;
                halo.SetParent(laser, false);
                halo.localPosition = new Vector3(0, 0, 0.2f);
                for (int i = 0; i < 5; i++)
                {
                    var at = Quaternion.Euler(0, 0, i * 72) * new Vector3(0, 0.085f, 0);
                    Part(halo, PrimitiveType.Cube, at, new Vector3(0.012f, 0.028f, 0.012f), new Color(1f, 0.85f, 0.35f), 1.6f).localRotation = Quaternion.Euler(0, 0, i * 72);
                }
            }
            if (announce) Game.I.Announce(TierNames[Tier]);
            Tier++;
        }
    }

    static Transform Part(Transform parent, PrimitiveType type, Vector3 at, Vector3 scale, Color color, float glow)
    {
        var part = Game.Shape(type, at, scale, color, glow, parent);
        Destroy(part.GetComponent<Collider>());
        part.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return part.transform;
    }

    // Coice de um disparo.
    public void Fire(float strength)
    {
        kick = Mathf.Max(kick, strength);
        muzzle.intensity = strength > 0.5f ? 3 : 0.9f;
        muzzle.color = strength > 0.5f ? new Color(0.5f, 0.8f, 1f) : new Color(1f, 0.35f, 0.4f);
    }

    void Update()
    {
        var player = Game.I.Player;
        float dt = Time.deltaTime;
        if (dt <= 0) return;
        if ((Game.I.Save.prototypes & ~installed) != 0) Mount();
        if (Tier < TierLevels.Length) Evolve();
        if (halo) halo.localRotation = Quaternion.Euler(0, 0, Time.time * (60 + player.Heat * 500));

        if (player.Cannon != wasCannon)
        {
            wasCannon = player.Cannon;
            swap = 0;
        }
        swap = Mathf.Min(1, swap + dt * 3.5f);
        // Na primeira metade a arma antiga desce; depois a nova sobe.
        bool showCannon = swap < 0.5f ? !player.Cannon : player.Cannon;
        laser.gameObject.SetActive(!showCannon);
        cannon.gameObject.SetActive(showCannon);

        var velocity = player.Velocity;
        float speed = player.Grounded && !player.Sliding ? Mathf.Min(new Vector2(velocity.x, velocity.z).magnitude, 11) : 0;
        stride += dt * (4 + speed * 1.1f) * (speed > 0.5f ? 1 : 0);
        var bob = new Vector3(Mathf.Sin(stride) * 0.0016f, -Mathf.Abs(Mathf.Cos(stride)) * 0.0018f, 0) * speed;

        // Atraso ao girar a câmera.
        var look = Controls.Look;
        var target = new Vector3(Mathf.Clamp(-look.x * 0.004f, -0.035f, 0.035f), Mathf.Clamp(-look.y * 0.004f, -0.03f, 0.03f), 0);
        sway = Vector3.Lerp(sway, target, 9 * dt);

        if (player.Grounded && !wasGrounded) dip = Mathf.Clamp(-fall * 0.004f, 0, 0.07f);
        wasGrounded = player.Grounded;
        fall = velocity.y;
        dip = Mathf.Lerp(dip, 0, 7 * dt);
        kick = Mathf.MoveTowards(kick, 0, dt * (player.Cannon ? 2.2f : 5));
        muzzle.intensity = Mathf.MoveTowards(muzzle.intensity, 0, dt * 12);

        bool running = speed > 8.5f && !Controls.Fire;
        float lower = (1 - Mathf.Abs(swap - 0.5f) * 2) * 0.22f;
        var offset = bob + sway + new Vector3(0, -dip - lower + (player.Grounded ? 0 : Mathf.Clamp(-velocity.y * 0.002f, -0.03f, 0.03f)), 0);
        offset.z -= kick * (player.Cannon ? 0.14f : 0.05f);
        if (running) offset += new Vector3(-0.04f, -0.05f, -0.03f);
        if (player.Sliding) offset += new Vector3(-0.03f, -0.02f, 0);
        if (player.Overheated) offset += Random.insideUnitSphere * 0.004f;
        offset.y += Mathf.Sin(Time.time * 1.7f) * 0.0025f; // respiração
        squeeze = Mathf.MoveTowards(squeeze, Controls.Fire ? 1 : 0, dt * 12);
        arms.Animate(squeeze, player.Cannon ? kick : 0);
        transform.localPosition = Vector3.Lerp(transform.localPosition, (Rest + offset) * Shrink, 22 * dt);

        var tilt = Quaternion.Euler(
            -kick * (player.Cannon ? 22 : 4) + sway.y * 160 + (running ? 14 : 0) + lower * 120,
            -sway.x * 180 + (running ? -26 : 0),
            sway.x * 220 + (player.Sliding ? 22 : 0));
        transform.localRotation = tilt;

        // Bobinas giram e pulsam com o calor.
        spin += dt * (80 + player.Heat * 900);
        for (int i = 0; i < coils.Count; i++)
        {
            coils[i].localRotation = Quaternion.Euler(90, 0, 0) * Quaternion.Euler(0, spin * (i % 2 == 0 ? 1 : -1), 0);
            float grow = 1 + player.Heat * 0.25f * Mathf.Sin(Time.time * 24 + i * 2);
            coils[i].localScale = new Vector3(0.076f * grow, 0.007f, 0.076f * grow);
            coils[i].GetComponent<Renderer>().sharedMaterial = player.Overheated
                ? Game.Paint(new Color(1f, 0.1f, 0.05f), 1.4f) : Game.Paint(new Color(1f, 0.5f, 0.15f), 0.45f + Mathf.RoundToInt(player.Heat * 4) * 0.25f);
        }
        if (pump) pump.localPosition = new Vector3(0, 0.075f, 0.02f - kick * 0.09f);
    }
}
