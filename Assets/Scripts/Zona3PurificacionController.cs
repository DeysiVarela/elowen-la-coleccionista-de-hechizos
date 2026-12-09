using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class Zona3PurificacionController : MonoBehaviour
{
    [Header("Fase 2 (Biblioteca)")]
    public GameObject zona3Biblioteca;

    [Header("Núcleos de Corrupción (3 Cristales)")]
    public CristalCorrupcionObjetivo[] cristalesCorrupcion;
    public float rangoPurificacionCristal = 5.5f;
    public float distanciaRaycastCristal = 14f;

    [Header("Barrera en Llamas 3D y Desbloqueo")]
    public GameObject barreraSombras;
    public Transform contenedorVisualBarrera;
    public GameObject[] objetosActivarAlPurificar;

    [Header("Suelo y Efectos de Transición")]
    public Renderer[] renderersSueloZona3;
    public Material materialSueloOscuro;
    public Material materialSueloLimpio;
    public ParticleSystem efectoPurificacion;
    public AudioClip sonidoPurificacion;

    private bool purificada;
    private int totalCristales;
    private int cristalesRestantes;
    private Transform jugador;
    private PlayerSpells hechizosJugador;
    private Vector3 posicionInicialEfecto;
    private Vector3 escalaOriginalVisualBarrera = Vector3.one;

    private LlamasOscilantes[] animadoresBarrera;
    private ParticleSystem[] particulasBarrera;
    private float[] ratesOriginalesBarrera;
    private float[] sizesOriginalesBarrera;
    private Light[] lucesBarrera;
    private float[] intensidadesOriginalesLuces;

    public int CristalesRestantes => cristalesRestantes;

    private void Start()
    {
        if (efectoPurificacion != null)
        {
            posicionInicialEfecto = efectoPurificacion.transform.position;
        }

        if (zona3Biblioteca != null && !zona3Biblioteca.activeSelf)
        {
            zona3Biblioteca.SetActive(true);
        }

        if (barreraSombras != null)
        {
            barreraSombras.SetActive(true);
            InicializarVisualBarrera();
        }

        if (objetosActivarAlPurificar != null)
        {
            foreach (GameObject obj in objetosActivarAlPurificar)
            {
                if (obj != null)
                {
                    obj.SetActive(false);
                }
            }
        }

        AplicarMaterialSuelo(materialSueloOscuro);
        totalCristales = ContarCristalesValidos();
        ActualizarConteoCristales();
        ActualizarIntensidadBarrera();
        BuscarJugador();
    }

    private void Update()
    {
        if (purificada)
        {
            return;
        }

        IntentarImpactarCristalConLuz();

        int previos = cristalesRestantes;
        ActualizarConteoCristales();
        if (cristalesRestantes != previos)
        {
            ActualizarIntensidadBarrera();
        }

        if (totalCristales > 0 && cristalesRestantes == 0)
        {
            PurificarZona3();
        }
    }

    public void NotificarCristalPurificado(CristalCorrupcionObjetivo cristal)
    {
        if (purificada)
        {
            return;
        }

        if (cristal != null)
        {
            ReproducirEfectoEn(cristal.transform.position + Vector3.up * 1.2f);
        }

        ActualizarConteoCristales();
        ActualizarIntensidadBarrera();
        Debug.Log("Cristal de Corrupción purificado. Cristales restantes: " + cristalesRestantes);

        VerificarCondicionPurificacion();
    }

    public void NotificarParcaDerrotada()
    {
        if (purificada) return;
        ActualizarConteoCristales();
        Debug.Log("La Parca Sombría ha sido derrotada. Cristales restantes: " + cristalesRestantes);
        VerificarCondicionPurificacion();
    }

    private void VerificarCondicionPurificacion()
    {
        if (purificada || cristalesRestantes > 0) return;

        EnemigoParcaIA parca = FindFirstObjectByType<EnemigoParcaIA>();
        if (parca != null && !parca.EstaMuerto)
        {
            Debug.Log("Todos los cristales cayeron, pero la barrera de llamas no se abrirá hasta derrotar a La Parca Sombría.");
            return;
        }

        PurificarZona3();
    }

    public void PurificarZona3()
    {
        if (purificada)
        {
            return;
        }

        purificada = true;
        cristalesRestantes = 0;

        ReproducirEfectoEn(
            barreraSombras != null ? barreraSombras.transform.position : posicionInicialEfecto);

        if (sonidoPurificacion != null)
        {
            AudioSource.PlayClipAtPoint(sonidoPurificacion, transform.position);
        }

        // 1. Detiene la emisión de fuego, libera el paso y apaga BarreraSombras tras disiparse las partículas.
        // Toda la ambientación del bosque/ruinas de la Zona 3 permanece visible e intacta.
        ExtinguirYDesactivarBarrera();

        // 2. Cambia el material del suelo solo si hay un material limpio asignado.
        if (materialSueloLimpio != null)
        {
            AplicarMaterialSuelo(materialSueloLimpio);
        }

        // 3. Activa Zona3_Biblioteca y el camino iluminado hacia el atril del fondo.
        if (zona3Biblioteca != null)
        {
            zona3Biblioteca.SetActive(true);
        }

        if (objetosActivarAlPurificar != null)
        {
            foreach (GameObject obj in objetosActivarAlPurificar)
            {
                if (obj != null)
                {
                    obj.SetActive(true);
                }
            }
        }

        Debug.Log("Zona 3 purificada: Barrera_Llamas_Moradas extinguida, entorno preservado y paso abierto.");
    }

    private void InicializarVisualBarrera()
    {
        if (barreraSombras == null)
        {
            return;
        }

        if (contenedorVisualBarrera != null)
        {
            escalaOriginalVisualBarrera = contenedorVisualBarrera.localScale;
        }

        animadoresBarrera = barreraSombras.GetComponentsInChildren<LlamasOscilantes>(true);

        particulasBarrera = barreraSombras.GetComponentsInChildren<ParticleSystem>(true);
        ratesOriginalesBarrera = new float[particulasBarrera.Length];
        sizesOriginalesBarrera = new float[particulasBarrera.Length];
        for (int i = 0; i < particulasBarrera.Length; i++)
        {
            if (particulasBarrera[i] == null) continue;
            ratesOriginalesBarrera[i] = particulasBarrera[i].emission.rateOverTimeMultiplier;
            sizesOriginalesBarrera[i] = particulasBarrera[i].main.startSizeMultiplier;
        }

        lucesBarrera = barreraSombras.GetComponentsInChildren<Light>(true);
        intensidadesOriginalesLuces = new float[lucesBarrera.Length];
        for (int i = 0; i < lucesBarrera.Length; i++)
        {
            if (lucesBarrera[i] == null) continue;
            intensidadesOriginalesLuces[i] = lucesBarrera[i].intensity;
        }
    }

    private float CalcularFactorIntensidad()
    {
        if (totalCristales <= 0 || cristalesRestantes <= 0)
        {
            return 0f;
        }

        // Progresión para 3 cristales: 100 % -> 65 % -> 30 % -> 0 %.
        if (totalCristales == 3)
        {
            if (cristalesRestantes >= 3) return 1.0f;
            if (cristalesRestantes == 2) return 0.65f;
            return 0.30f;
        }

        return Mathf.Clamp01((float)cristalesRestantes / totalCristales);
    }

    private void ActualizarIntensidadBarrera()
    {
        if (barreraSombras == null || totalCristales <= 0)
        {
            return;
        }

        float factor = CalcularFactorIntensidad();

        if (animadoresBarrera != null && animadoresBarrera.Length > 0)
        {
            foreach (LlamasOscilantes anim in animadoresBarrera)
            {
                if (anim != null)
                {
                    anim.EstablecerIntensidad(factor);
                }
            }
        }
        else if (contenedorVisualBarrera != null)
        {
            Vector3 escala = escalaOriginalVisualBarrera;
            escala.y = escalaOriginalVisualBarrera.y * Mathf.Max(0.05f, factor);
            contenedorVisualBarrera.localScale = escala;
        }

        if (particulasBarrera != null)
        {
            for (int i = 0; i < particulasBarrera.Length; i++)
            {
                ParticleSystem ps = particulasBarrera[i];
                if (ps == null) continue;

                ParticleSystem.EmissionModule emission = ps.emission;
                emission.rateOverTimeMultiplier = ratesOriginalesBarrera[i] * factor;

                ParticleSystem.MainModule main = ps.main;
                main.startSizeMultiplier = sizesOriginalesBarrera[i] * Mathf.Lerp(0.55f, 1f, factor);
            }
        }

        if (lucesBarrera != null)
        {
            for (int i = 0; i < lucesBarrera.Length; i++)
            {
                if (lucesBarrera[i] == null) continue;
                lucesBarrera[i].intensity = intensidadesOriginalesLuces[i] * factor;
            }
        }
    }

    private void ExtinguirYDesactivarBarrera()
    {
        if (barreraSombras == null)
        {
            return;
        }

        // Libera el paso físico de inmediato mientras se disipan las partículas.
        Collider[] collidersBarrera = barreraSombras.GetComponentsInChildren<Collider>(true);
        foreach (Collider col in collidersBarrera)
        {
            if (col != null)
            {
                col.enabled = false;
            }
        }

        MeshRenderer[] mallasBarrera = barreraSombras.GetComponentsInChildren<MeshRenderer>(true);
        foreach (MeshRenderer malla in mallasBarrera)
        {
            if (malla != null)
            {
                malla.enabled = false;
            }
        }

        if (lucesBarrera != null)
        {
            foreach (Light luz in lucesBarrera)
            {
                if (luz != null)
                {
                    luz.intensity = 0f;
                    luz.enabled = false;
                }
            }
        }

        float tiempoDisipacion = 0f;
        if (particulasBarrera != null)
        {
            foreach (ParticleSystem ps in particulasBarrera)
            {
                if (ps == null) continue;

                ParticleSystem.EmissionModule emission = ps.emission;
                emission.rateOverTimeMultiplier = 0f;
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                tiempoDisipacion = Mathf.Max(tiempoDisipacion, ps.main.duration);
            }
        }

        if (tiempoDisipacion > 0.05f && gameObject.activeInHierarchy)
        {
            StartCoroutine(DesactivarBarreraTrasDisipacion(tiempoDisipacion));
        }
        else
        {
            barreraSombras.SetActive(false);
        }
    }

    private IEnumerator DesactivarBarreraTrasDisipacion(float segundos)
    {
        yield return new WaitForSeconds(segundos);
        if (barreraSombras != null)
        {
            barreraSombras.SetActive(false);
        }
    }

    private void IntentarImpactarCristalConLuz()
    {
        if (cristalesCorrupcion == null || cristalesCorrupcion.Length == 0)
        {
            return;
        }

        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame)
        {
            return;
        }

        if (jugador == null)
        {
            BuscarJugador();
        }

        if (jugador == null || hechizosJugador == null || !hechizosJugador.Has(SpellType.Light))
        {
            return;
        }

        // Solo el Hechizo de Luz activo en el báculo (tecla 5) puede derrumbar los Cristales/Torres.
        if (hechizosJugador.activeSpell != SpellType.Light)
        {
            return;
        }

        CristalCorrupcionObjetivo objetivo = BuscarCristalPorRaycast();
        if (objetivo == null)
        {
            objetivo = BuscarCristalMasCercanoEnRango();
        }

        if (objetivo != null)
        {
            SpellAudioController.ReproducirHechizo(SpellType.Light);
            objetivo.RecibirHechizoLuz();
        }
    }

    private CristalCorrupcionObjetivo BuscarCristalPorRaycast()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            return null;
        }

        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        RaycastHit[] impactos = Physics.RaycastAll(ray, distanciaRaycastCristal);
        System.Array.Sort(impactos, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in impactos)
        {
            CristalCorrupcionObjetivo cristal = hit.collider.GetComponentInParent<CristalCorrupcionObjetivo>();
            if (cristal != null && !cristal.EstaPurificado)
            {
                return cristal;
            }
        }

        return null;
    }

    private CristalCorrupcionObjetivo BuscarCristalMasCercanoEnRango()
    {
        CristalCorrupcionObjetivo masCercano = null;
        float mejorDistancia = rangoPurificacionCristal;

        foreach (CristalCorrupcionObjetivo cristal in cristalesCorrupcion)
        {
            if (cristal == null || cristal.EstaPurificado)
            {
                continue;
            }

            float distancia = Vector3.Distance(jugador.position, cristal.transform.position);
            if (distancia <= mejorDistancia)
            {
                mejorDistancia = distancia;
                masCercano = cristal;
            }
        }

        return masCercano;
    }

    private int ContarCristalesValidos()
    {
        int total = 0;
        if (cristalesCorrupcion != null)
        {
            foreach (CristalCorrupcionObjetivo cristal in cristalesCorrupcion)
            {
                if (cristal != null)
                {
                    total++;
                }
            }
        }

        return total;
    }

    private void ActualizarConteoCristales()
    {
        int activos = 0;
        if (cristalesCorrupcion != null)
        {
            foreach (CristalCorrupcionObjetivo cristal in cristalesCorrupcion)
            {
                if (cristal != null && !cristal.EstaPurificado)
                {
                    activos++;
                }
            }
        }

        cristalesRestantes = activos;
    }

    private void ReproducirEfectoEn(Vector3 posicion)
    {
        if (efectoPurificacion == null)
        {
            return;
        }

        efectoPurificacion.transform.position = posicion;
        efectoPurificacion.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        efectoPurificacion.Play();
    }

    private void AplicarMaterialSuelo(Material material)
    {
        if (material == null || renderersSueloZona3 == null)
        {
            return;
        }

        foreach (Renderer rend in renderersSueloZona3)
        {
            if (rend == null)
            {
                continue;
            }

            rend.sharedMaterial = material;
        }
    }

    private void BuscarJugador()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj == null)
        {
            return;
        }

        jugador = playerObj.transform;
        hechizosJugador = playerObj.GetComponent<PlayerSpells>();
        if (hechizosJugador == null)
        {
            hechizosJugador = playerObj.GetComponentInParent<PlayerSpells>();
        }
    }
}
