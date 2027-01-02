using UnityEngine;

// Todo o áudio é sintetizado aqui, sem arquivos externos.
public class Sound : MonoBehaviour
{
    const int Rate = 22050;
    AudioSource effects, ambient;
    AudioClip crumble, ore, hurt, sting, click, boom;
    float lastCrumble;

    void Awake()
    {
        effects = gameObject.AddComponent<AudioSource>();
        ambient = gameObject.AddComponent<AudioSource>();
        float brown = 0;
        ambient.clip = Make("ambiente", 6f, 0.5f, t => brown = Mathf.Clamp(brown * 0.995f + Random.Range(-0.04f, 0.04f), -1, 1));
        ambient.loop = true;
        ambient.volume = 0.25f * Settings.S.ambient;
        ambient.Play();

        crumble = Make("quebra", 0.09f, 0.005f, t => Random.Range(-1f, 1f) * (1 - t / 0.09f));
        ore = Make("minerio", 0.09f, 0.005f, t => Mathf.Sin(2 * Mathf.PI * (880 * t + 2450 * t * t)) * (1 - t / 0.09f));
        hurt = Make("dano", 0.2f, 0.005f, t => Mathf.Sin(2 * Mathf.PI * 70 * t) * (1 - t / 0.2f));
        sting = Make("conquista", 0.36f, 0.005f, t => Mathf.Sin(2 * Mathf.PI * (t < 0.12f ? 523 : t < 0.24f ? 659 : 784) * t) * 0.7f);
        click = Make("clique", 0.02f, 0.005f, t => Random.Range(-1f, 1f));
        boom = Make("explosao", 0.5f, 0.005f, t => (Random.Range(-0.6f, 0.6f) + Mathf.Sin(2 * Mathf.PI * 50 * t)) * 0.6f * (1 - t / 0.5f));
    }

    // Gera o clipe com entrada e saída suaves, para não estalar.
    static AudioClip Make(string name, float seconds, float fade, System.Func<float, float> wave)
    {
        var data = new float[(int)(Rate * seconds)];
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate;
            data[i] = wave(t) * Mathf.Clamp01(Mathf.Min(t, seconds - t) / fade);
        }
        var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // Legenda do último som importante, para quem joga sem ouvir.
    public string Caption { get; private set; } = "";
    public float CaptionUntil { get; private set; }

    void Describe(string text)
    {
        Caption = text;
        CaptionUntil = Time.unscaledTime + 2;
    }

    void Update() => ambient.volume = 0.25f * Settings.S.ambient * Settings.Quiet;

    void Play(AudioClip clip, float volume)
    {
        effects.pitch = Random.Range(0.92f, 1.08f);
        effects.PlayOneShot(clip, volume);
    }

    // Som com lugar no mundo: dá para saber de que lado veio.
    readonly AudioSource[] placed = new AudioSource[6];
    int nextPlaced;

    void At(AudioClip clip, Vector3 position, float volume, float pitch = 1)
    {
        var source = placed[nextPlaced];
        if (!source)
        {
            source = placed[nextPlaced] = new GameObject("Som no lugar").AddComponent<AudioSource>();
            source.spatialBlend = 1;
            source.dopplerLevel = 0;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 4;
            source.maxDistance = 45;
        }
        nextPlaced = (nextPlaced + 1) % placed.Length;
        source.transform.position = position;
        source.pitch = pitch * Random.Range(0.95f, 1.05f);
        source.PlayOneShot(clip, volume);
    }

    public void BoomAt(Vector3 position)
    {
        Describe("[explosão]");
        At(boom, position, Settings.S.effects * Settings.Loud);
    }

    // Chamado do cristalino: dá para procurá-lo de ouvido.
    public void Chirp(Vector3 position) => At(ore, position, 0.7f * Settings.S.effects * Settings.Quiet, 1.7f);

    public void Break(bool isOre)
    {
        // Uma cratera quebra muitos blocos de uma vez: limita a repetição.
        if (Time.unscaledTime - lastCrumble < 0.04f) return;
        lastCrumble = Time.unscaledTime;
        Play(isOre ? ore : crumble, (isOre ? 0.45f : 0.25f) * Settings.S.effects * Settings.Quiet);
    }

    public void Hurt()
    {
        Describe("[você levou dano]");
        Play(hurt, 0.7f * Settings.S.effects * Settings.Loud);
    }

    public void Sting()
    {
        Describe("[alerta]");
        Play(sting, 0.6f * Settings.S.interfaceSound);
    }

    public void Click() => Play(click, 0.3f * Settings.S.interfaceSound);

    public void Boom()
    {
        Describe("[explosão]");
        Play(boom, 0.8f * Settings.S.effects * Settings.Loud);
    }
}
