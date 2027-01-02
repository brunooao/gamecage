using System.Threading.Tasks;
using UnityEngine;

// Trilha sintetizada: um acorde de fundo com arpejo por setor, e percussão na luta.
public class Music : MonoBehaviour
{
    const int Rate = 22050;
    const float Beat = 0.5f;
    const int Beats = 32;

    // Nota grave de cada setor (Hz) e os intervalos do acorde, em semitons.
    static readonly float[] Roots = { 110f, 98f, 130.81f, 87.31f, 77.78f };
    static readonly int[][] Chords =
    {
        new[] { 0, 7, 12, 15, 19 }, new[] { 0, 5, 10, 15, 17 }, new[] { 0, 7, 11, 16, 19 },
        new[] { 0, 6, 12, 15, 18 }, new[] { 0, 1, 7, 13, 19 },
    };

    readonly AudioClip[] calm = new AudioClip[5];
    readonly AudioClip[] battle = new AudioClip[5];
    AudioSource source;
    Task<float[]> composing;
    (int sector, bool fighting) composingKey;

    void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.loop = true;
        source.volume = 0;
    }

    void Update()
    {
        int sector = Mathf.Min(Sector.Index, Roots.Length - 1);
        bool fighting = Game.I.Boss;
        var cache = fighting ? battle : calm;
        if (!cache[sector])
        {
            // Compor leva tempo: roda em segundo plano para não travar a tela.
            if (composing == null)
            {
                int s = sector;
                bool f = fighting;
                composingKey = (s, f);
                composing = Task.Run(() => Samples(s, f));
            }
            if (composing.IsCompleted)
            {
                var samples = composing.Result;
                var clip = AudioClip.Create("musica" + composingKey.sector, samples.Length, 1, Rate, false);
                clip.SetData(samples, 0);
                (composingKey.fighting ? battle : calm)[composingKey.sector] = clip;
                composing = null;
            }
            if (!cache[sector]) return;
        }
        // Troca com um fade rápido, sem corte seco.
        bool change = source.clip != cache[sector];
        source.volume = Mathf.MoveTowards(source.volume, change ? 0 : (fighting ? 0.3f : 0.18f) * Settings.S.music * (Settings.S.dynamics == 3 ? 0.7f : 1), Time.unscaledDeltaTime * 0.4f);
        if (!change || source.volume > 0.001f) return;
        source.clip = cache[sector];
        source.Play();
    }

    static float[] Samples(int sector, bool fighting)
    {
        var noise = new System.Random(sector); // o Random do Unity só funciona na thread principal
        int perBeat = (int)(Rate * Beat);
        var data = new float[perBeat * Beats];
        float root = Roots[sector];
        var chord = Chords[sector];
        float length = Beats * Beat;
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / Rate;
            float inBeat = t % Beat;
            int beat = i / perBeat;

            float pad = Mathf.Sin(2 * Mathf.PI * root * t) * 0.35f + Mathf.Sin(2 * Mathf.PI * root * 1.5f * t) * 0.15f;
            pad *= 0.7f + 0.3f * Mathf.Sin(2 * Mathf.PI * t / 8);

            int step = chord[(beat * 3 + beat / 8) % chord.Length];
            float note = root * 2 * Mathf.Pow(2, step / 12f);
            float pluck = Mathf.Sin(2 * Mathf.PI * note * inBeat) * Mathf.Max(0, 1 - inBeat / 0.45f) * 0.25f;

            float drum = 0;
            if (fighting)
            {
                float half = t % (Beat / 2);
                drum = Mathf.Sin(2 * Mathf.PI * (90 - 200 * inBeat) * inBeat) * Mathf.Max(0, 1 - inBeat / 0.18f) * 0.7f
                     + (float)(noise.NextDouble() * 2 - 1) * Mathf.Max(0, 1 - half / 0.04f) * 0.15f;
            }

            // Bordas suaves para o laço não estalar.
            float edge = Mathf.Clamp01(Mathf.Min(t, length - t) / 0.05f);
            data[i] = (pad + pluck + drum) * edge * 0.8f;
        }
        return data;
    }
}
