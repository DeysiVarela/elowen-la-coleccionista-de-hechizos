using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class Zona3AmbienteAudio : MonoBehaviour
{
    [Header("Audio ambiente oscuro (opcional: se genera proceduralmente si está vacío)")]
    [SerializeField] private AudioClip clipAmbienteOpcional;
    [SerializeField] [Range(0f, 1f)] private float volumenMaximo = 0.22f;
    [SerializeField] private float duracionFade = 1.5f;

    private AudioSource fuenteAudio;
    private AudioClip clipProcedural;
    private float volumenObjetivo;
    private bool jugadorDentro;

    // Atenúa suavemente cualquier otra música en bucle mientras Elowen está en la Zona 3 oscura.
    private AudioSource[] otrasMusicas;
    private float[] volumenesOriginales;

    private const int SampleRate = 44100;

    private void Awake()
    {
        BoxCollider col = GetComponent<BoxCollider>();
        if (col != null)
        {
            col.isTrigger = true;
        }

        fuenteAudio = GetComponent<AudioSource>();
        if (fuenteAudio == null)
        {
            fuenteAudio = gameObject.AddComponent<AudioSource>();
        }

        fuenteAudio.loop = true;
        fuenteAudio.playOnAwake = false;
        fuenteAudio.spatialBlend = 0f;
        fuenteAudio.volume = 0f;

        if (clipAmbienteOpcional != null)
        {
            fuenteAudio.clip = clipAmbienteOpcional;
        }
        else
        {
            clipProcedural = GenerarAmbienteOscuroProcedural();
            fuenteAudio.clip = clipProcedural;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!EsJugador(other)) return;

        jugadorDentro = true;
        volumenObjetivo = volumenMaximo;

        if (fuenteAudio != null && fuenteAudio.clip != null && !fuenteAudio.isPlaying)
        {
            fuenteAudio.Play();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!EsJugador(other)) return;

        jugadorDentro = false;
        volumenObjetivo = 0f;
    }

    private void Start()
    {
        AudioSource[] todas = FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
        System.Collections.Generic.List<AudioSource> lista = new System.Collections.Generic.List<AudioSource>();
        foreach (AudioSource a in todas)
        {
            if (a == null || a == fuenteAudio || !a.loop) continue;
            lista.Add(a);
        }
        otrasMusicas = lista.ToArray();
        volumenesOriginales = new float[otrasMusicas.Length];
        for (int i = 0; i < otrasMusicas.Length; i++)
        {
            volumenesOriginales[i] = otrasMusicas[i].volume;
        }
    }

    private void Update()
    {
        if (fuenteAudio == null) return;

        float velocidadFade = volumenMaximo / Mathf.Max(0.05f, duracionFade);
        fuenteAudio.volume = Mathf.MoveTowards(fuenteAudio.volume, volumenObjetivo, velocidadFade * Time.deltaTime);

        // Atenúa otras pistas en bucle al entrar en la Zona 3 oscura para que nunca suenen dos músicas chocando.
        if (otrasMusicas != null)
        {
            float factorAtenuacion = jugadorDentro ? 0.15f : 1f;
            for (int i = 0; i < otrasMusicas.Length; i++)
            {
                if (otrasMusicas[i] == null) continue;
                float objetivoOtro = volumenesOriginales[i] * factorAtenuacion;
                otrasMusicas[i].volume = Mathf.MoveTowards(
                    otrasMusicas[i].volume,
                    objetivoOtro,
                    (volumenesOriginales[i] / Mathf.Max(0.05f, duracionFade)) * Time.deltaTime);
            }
        }

        if (!jugadorDentro && fuenteAudio.volume <= 0.001f && fuenteAudio.isPlaying)
        {
            fuenteAudio.volume = 0f;
            fuenteAudio.Stop();
        }
    }

    private static bool EsJugador(Collider other)
    {
        if (other == null) return false;
        if (other.CompareTag("Player")) return true;
        return other.GetComponentInParent<PlayerController>() != null;
    }

    // Genera un bucle continuo de 8 s: dron grave (55Hz - 82Hz), viento hueco y ecos distantes.
    private static AudioClip GenerarAmbienteOscuroProcedural()
    {
        float duracion = 8.0f;
        int totalMuestras = Mathf.RoundToInt(SampleRate * duracion);
        float[] datos = new float[totalMuestras];
        System.Random rng = new System.Random(303);

        // Frecuencias cuantizadas a múltiplos de 1/duracion (0.125 Hz) para bucle 100% sin cortes.
        float fDrone1 = 55.0f;    // A1
        float fDrone2 = 55.25f;   // Batido lento inquietante
        float fDrone3 = 82.0f;    // ~E2
        float fTension = 77.75f;  // Tritono sutil oscuro
        float fEco1 = 220.0f;     // Eco distante
        float fEco2 = 311.0f;     // Eco menor distante

        float lpViento = 0f;
        float lpViento2 = 0f;

        for (int i = 0; i < totalMuestras; i++)
        {
            float t = (float)i / SampleRate;
            float faseLoop = 2f * Mathf.PI * (t / duracion);

            // 1. Dron profundo (55Hz - 82Hz) con respiración lenta
            float lfoDrone = 0.72f + 0.28f * Mathf.Sin(faseLoop);
            float lfoTension = 0.5f + 0.5f * Mathf.Sin(faseLoop * 2f + 1.1f);
            float drone =
                (Mathf.Sin(2f * Mathf.PI * fDrone1 * t) * 0.36f +
                 Mathf.Sin(2f * Mathf.PI * fDrone2 * t) * 0.24f +
                 Mathf.Sin(2f * Mathf.PI * fDrone3 * t) * 0.18f +
                 Mathf.Sin(2f * Mathf.PI * fTension * t) * 0.08f * lfoTension) * lfoDrone;

            // 2. Viento hueco filtrado en graves/medios con ráfagas lentas
            float ruido = (float)(rng.NextDouble() * 2.0 - 1.0);
            lpViento += 0.035f * (ruido - lpViento);
            lpViento2 += 0.012f * (lpViento - lpViento2);
            float rafaga = 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(faseLoop * 1f - 0.7f));
            float vientoHueco = (lpViento - lpViento2 * 0.55f) * 1.4f * rafaga;

            // 3. Ecos fantasmales distantes que aparecen y se desvanecen suavemente
            float envEco1 = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(faseLoop * 1f + 0.4f)), 6f);
            float envEco2 = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(faseLoop * 2f + 2.3f)), 8f);
            float ecos =
                Mathf.Sin(2f * Mathf.PI * fEco1 * t) * envEco1 * 0.055f +
                Mathf.Sin(2f * Mathf.PI * fEco2 * t) * envEco2 * 0.04f;

            datos[i] = Mathf.Clamp((drone + vientoHueco * 0.45f + ecos) * 0.72f, -1f, 1f);
        }

        // Crossfade muy suave en los extremos para garantizar continuidad absoluta del bucle.
        int fadeMuestras = SampleRate / 10;
        for (int i = 0; i < fadeMuestras; i++)
        {
            float factor = (float)i / fadeMuestras;
            int fin = totalMuestras - fadeMuestras + i;
            float mezcla = Mathf.Lerp(datos[fin], datos[i], factor);
            datos[i] = mezcla;
        }

        AudioClip clip = AudioClip.Create("AMB_Zona3_Oscuridad_Proc", totalMuestras, 1, SampleRate, false);
        clip.SetData(datos, 0);
        return clip;
    }
}
