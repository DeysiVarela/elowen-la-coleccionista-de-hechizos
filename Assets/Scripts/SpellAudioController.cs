using UnityEngine;

public class SpellAudioController : MonoBehaviour
{
    public static SpellAudioController Instance { get; private set; }

    [Header("Clips opcionales (si se dejan vacíos se generan proceduralmente)")]
    [SerializeField] private AudioClip clipHieloOpcional;
    [SerializeField] private AudioClip clipPlantasOpcional;
    [SerializeField] private AudioClip clipLuzOpcional;

    [Header("Configuración de reproducción")]
    [SerializeField] [Range(0f, 1f)] private float volumen = 0.85f;
    [SerializeField] [Range(0f, 0.2f)] private float variacionPitch = 0.06f;

    private AudioSource fuenteAudio;
    private AudioClip clipHieloProcedural;
    private AudioClip clipPlantasProcedural;
    private AudioClip clipLuzProcedural;

    private const int SampleRate = 44100;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        AsegurarAudioSource();
        InicializarClipsProcedurales();
    }

    public static void ReproducirHechizo(SpellType tipo, AudioClip clipOverride = null)
    {
        if (Instance == null)
        {
            GameObject obj = new GameObject("AudioHechizos_Elowen");
            Instance = obj.AddComponent<SpellAudioController>();
        }

        Instance.ReproducirInterno(tipo, clipOverride);
    }

    public void ReproducirInterno(SpellType tipo, AudioClip clipOverride = null)
    {
        AsegurarAudioSource();
        InicializarClipsProcedurales();

        AudioClip clip = clipOverride;
        if (clip == null)
        {
            switch (tipo)
            {
                case SpellType.Ice:
                    clip = clipHieloOpcional != null ? clipHieloOpcional : clipHieloProcedural;
                    break;
                case SpellType.Plants:
                    clip = clipPlantasOpcional != null ? clipPlantasOpcional : clipPlantasProcedural;
                    break;
                case SpellType.Light:
                    clip = clipLuzOpcional != null ? clipLuzOpcional : clipLuzProcedural;
                    break;
                default:
                    clip = clipLuzOpcional != null ? clipLuzOpcional : clipLuzProcedural;
                    break;
            }
        }

        if (clip == null || fuenteAudio == null)
        {
            return;
        }

        fuenteAudio.pitch = 1f + Random.Range(-variacionPitch, variacionPitch);
        fuenteAudio.PlayOneShot(clip, volumen);
    }

    private void AsegurarAudioSource()
    {
        if (fuenteAudio != null) return;

        fuenteAudio = GetComponent<AudioSource>();
        if (fuenteAudio == null)
        {
            fuenteAudio = gameObject.AddComponent<AudioSource>();
        }

        fuenteAudio.playOnAwake = false;
        fuenteAudio.loop = false;
        fuenteAudio.spatialBlend = 0f;
    }

    private void InicializarClipsProcedurales()
    {
        if (clipHieloProcedural == null)
        {
            clipHieloProcedural = GenerarClipHielo();
        }

        if (clipPlantasProcedural == null)
        {
            clipPlantasProcedural = GenerarClipPlantas();
        }

        if (clipLuzProcedural == null)
        {
            clipLuzProcedural = GenerarClipLuz();
        }
    }

    // Destello cristalino agudo para el Hechizo de Hielo.
    private static AudioClip GenerarClipHielo()
    {
        float duracion = 0.68f;
        int totalMuestras = Mathf.RoundToInt(SampleRate * duracion);
        float[] datos = new float[totalMuestras];
        System.Random rng = new System.Random(101);

        float prevNoise = 0f;
        for (int i = 0; i < totalMuestras; i++)
        {
            float t = (float)i / SampleRate;
            float env = Mathf.Min(1f, t / 0.012f) * Mathf.Exp(-t * 5.8f);
            float shimmer = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 26f * t);

            // Armónicos cristalinos agudos (E6, C7, E7, A7)
            float campana =
                Mathf.Sin(2f * Mathf.PI * 1318.5f * t) * 0.36f +
                Mathf.Sin(2f * Mathf.PI * 2093.0f * t) * 0.28f +
                Mathf.Sin(2f * Mathf.PI * 2637.0f * t) * 0.22f +
                Mathf.Sin(2f * Mathf.PI * 3520.0f * t) * 0.14f;

            // Ruido agudo breve (efecto escarcha/cristal rompiéndose)
            float rawNoise = (float)(rng.NextDouble() * 2.0 - 1.0);
            float highPass = rawNoise - prevNoise * 0.85f;
            prevNoise = rawNoise;
            float envEscarcha = Mathf.Exp(-t * 14f);

            datos[i] = Mathf.Clamp((campana * shimmer * env + highPass * envEscarcha * 0.22f) * 0.75f, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("SFX_Hechizo_Hielo_Proc", totalMuestras, 1, SampleRate, false);
        clip.SetData(datos, 0);
        return clip;
    }

    // Crujido orgánico de hojas y ráfaga de viento para el Hechizo de Plantas.
    private static AudioClip GenerarClipPlantas()
    {
        float duracion = 0.78f;
        int totalMuestras = Mathf.RoundToInt(SampleRate * duracion);
        float[] datos = new float[totalMuestras];
        System.Random rng = new System.Random(202);

        float lp1 = 0f;
        float lp2 = 0f;
        float faseViento = 0f;

        for (int i = 0; i < totalMuestras; i++)
        {
            float t = (float)i / SampleRate;
            float envGeneral = Mathf.Min(1f, t / 0.06f) * Mathf.Exp(-t * 3.6f);

            // Ruido filtrado pasa-banda para crujido orgánico de hojas y ramas
            float rawNoise = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp1 += 0.22f * (rawNoise - lp1);
            lp2 += 0.04f * (lp1 - lp2);
            float hojas = (lp1 - lp2) * 2.4f;

            // Pulsos orgánicos de brote vegetal
            float pulsosHojas = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 14f * t + Mathf.Sin(2f * Mathf.PI * 3.5f * t));

            // Barrido suave de viento/madera (170 Hz -> 340 Hz)
            float freqViento = Mathf.Lerp(170f, 340f, Mathf.Clamp01(t / 0.45f));
            faseViento += 2f * Mathf.PI * freqViento / SampleRate;
            float viento = (Mathf.Sin(faseViento) * 0.28f + Mathf.Sin(faseViento * 1.5f) * 0.14f) * Mathf.Exp(-t * 4.5f);

            datos[i] = Mathf.Clamp((hojas * pulsosHojas * 0.55f + viento) * envGeneral * 0.9f, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("SFX_Hechizo_Plantas_Proc", totalMuestras, 1, SampleRate, false);
        clip.SetData(datos, 0);
        return clip;
    }

    // Acorde armónico resonante brillante para el Hechizo de Luz.
    private static AudioClip GenerarClipLuz()
    {
        float duracion = 0.95f;
        int totalMuestras = Mathf.RoundToInt(SampleRate * duracion);
        float[] datos = new float[totalMuestras];

        // Acorde luminoso Cmaj7 extendido: C5, E5, G5, B5, C6
        float[] frecuencias = { 523.25f, 659.25f, 783.99f, 987.77f, 1046.50f };
        float[] amplitudes = { 0.30f, 0.24f, 0.22f, 0.16f, 0.14f };

        for (int i = 0; i < totalMuestras; i++)
        {
            float t = (float)i / SampleRate;
            float ataque = Mathf.Min(1f, t / 0.025f);
            float decaimiento = Mathf.Exp(-t * 3.1f);
            float vibrato = 1f + 0.003f * Mathf.Sin(2f * Mathf.PI * 6.5f * t);

            float suma = 0f;
            for (int n = 0; n < frecuencias.Length; n++)
            {
                float f = frecuencias[n] * vibrato;
                // Entrada ligeramente arpegiada para sensación mágica radiante
                float retardo = n * 0.018f;
                if (t < retardo) continue;
                float tn = t - retardo;
                float envNota = Mathf.Min(1f, tn / 0.02f) * Mathf.Exp(-tn * (2.8f + n * 0.25f));
                suma += (Mathf.Sin(2f * Mathf.PI * f * tn) + 0.22f * Mathf.Sin(2f * Mathf.PI * f * 2f * tn)) * amplitudes[n] * envNota;
            }

            datos[i] = Mathf.Clamp(suma * ataque * decaimiento * 0.95f, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("SFX_Hechizo_Luz_Proc", totalMuestras, 1, SampleRate, false);
        clip.SetData(datos, 0);
        return clip;
    }
}
