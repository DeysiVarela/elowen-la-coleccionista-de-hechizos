using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TorrePortal : MonoBehaviour
{
    private static float tiempoProximoTeletransporte;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ReiniciarEstadoEstatico()
    {
        tiempoProximoTeletransporte = 0f;
    }

    [Header("Portal Bidireccional (Interior de la Torre)")]
    public bool bidireccionalPorLado = true;
    public Vector3 direccionHaciaZona1 = Vector3.back;
    public Vector3 destinoZona2 = new Vector3(0f, 0.2f, 40.0f);
    public Vector3 miradaZona2 = Vector3.forward;
    public Vector3 destinoZona1 = new Vector3(0f, 0.2f, 30.0f);
    public Vector3 miradaZona1 = Vector3.back;

    [Header("Opcional (Escena Siguiente)")]
    public Transform puntoDestino;
    public string escenaSiguienteOpcional = "";

    [Header("Cooldown y Efectos")]
    public float cooldownSegundos = 2.0f;
    public float duracionFundido = 0.40f;
    public Color colorFundido = new Color(0.06f, 0.12f, 0.22f, 1f);
    public ParticleSystem efectoPortal;
    public AudioClip sonidoPortal;

    private bool teletransportando;
    private float alphaFundido;
    private Texture2D texturaFundido;
    private Collider colliderPortal;
    private CharacterController jugadorCacheado;

    private void Awake()
    {
        // Si Domain Reload está desactivado en el Editor, evita que un cooldown viejo bloquee el portal.
        if (tiempoProximoTeletransporte > Time.time + 10f)
        {
            tiempoProximoTeletransporte = 0f;
        }

        colliderPortal = GetComponent<Collider>();
        texturaFundido = new Texture2D(1, 1);
        texturaFundido.SetPixel(0, 0, Color.white);
        texturaFundido.Apply();
    }

    private void Update()
    {
        if (teletransportando || Time.time < tiempoProximoTeletransporte)
        {
            return;
        }

        if (colliderPortal == null)
        {
            colliderPortal = GetComponent<Collider>();
            if (colliderPortal == null) return;
        }

        if (jugadorCacheado == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                jugadorCacheado = playerObj.GetComponentInChildren<CharacterController>();
            }
            if (jugadorCacheado == null)
            {
                jugadorCacheado = FindFirstObjectByType<CharacterController>();
            }
            if (jugadorCacheado == null) return;
        }

        if (!jugadorCacheado.enabled) return;

        // Respaldo directo en espacio mundo: garantiza teletransporte inmediato al llegar al umbral.
        Bounds bPortal = colliderPortal.bounds;
        bPortal.Expand(0.35f);
        Vector3 centroJugador = jugadorCacheado.bounds.center;
        Vector3 piesJugador = jugadorCacheado.transform.position;
        if (bPortal.Contains(centroJugador) || bPortal.Contains(piesJugador))
        {
            Debug.Log("TorrePortal (" + gameObject.name + ") activado por proximidad -> teletransportando a " + destinoZona2);
            IniciarTeletransporteParaJugador(jugadorCacheado.transform);
        }
    }

    private void OnDestroy()
    {
        if (texturaFundido != null)
        {
            Destroy(texturaFundido);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        IntentarTeletransportar(other);
    }

    private void OnTriggerStay(Collider other)
    {
        IntentarTeletransportar(other);
    }

    private void IntentarTeletransportar(Collider other)
    {
        if (other == null || teletransportando || Time.time < tiempoProximoTeletransporte)
        {
            return;
        }

        CharacterController ccJugador = other.GetComponentInParent<CharacterController>();
        bool esJugador = other.CompareTag("Player") || ccJugador != null;
        if (!esJugador)
        {
            return;
        }

        Transform transformJugador = ccJugador != null ? ccJugador.transform : other.transform;
        IniciarTeletransporteParaJugador(transformJugador);
    }

    private void IniciarTeletransporteParaJugador(Transform transformJugador)
    {
        if (transformJugador == null || teletransportando || Time.time < tiempoProximoTeletransporte)
        {
            return;
        }

        // Detecta desde qué lado entró Elowen antes del fundido para elegir el destino opuesto.
        bool entroDesdeZona1 = true;
        if (bidireccionalPorLado)
        {
            Vector3 ejeZ1 = direccionHaciaZona1.sqrMagnitude > 0.001f
                ? direccionHaciaZona1.normalized
                : Vector3.back;
            float dot = Vector3.Dot(transformJugador.position - transform.position, ejeZ1);
            entroDesdeZona1 = dot >= 0f;
        }

        tiempoProximoTeletransporte = Time.time + Mathf.Max(2.0f, cooldownSegundos) + duracionFundido * 2f;
        StartCoroutine(EjecutarTeletransporte(transformJugador, entroDesdeZona1));
    }

    private IEnumerator EjecutarTeletransporte(Transform jugador, bool entroDesdeZona1)
    {
        teletransportando = true;

        if (efectoPortal != null)
        {
            efectoPortal.Play();
        }

        if (sonidoPortal != null)
        {
            AudioSource.PlayClipAtPoint(sonidoPortal, transform.position);
        }

        float mitad = Mathf.Max(0.15f, duracionFundido);
        float t = 0f;
        while (t < mitad)
        {
            t += Time.deltaTime;
            alphaFundido = Mathf.Clamp01(t / mitad);
            yield return null;
        }
        alphaFundido = 1f;

        if (!bidireccionalPorLado
            && puntoDestino == null
            && !string.IsNullOrEmpty(escenaSiguienteOpcional)
            && ExisteEnBuildSettings(escenaSiguienteOpcional))
        {
            SceneManager.LoadScene(escenaSiguienteOpcional);
            yield break;
        }

        Vector3 destino;
        Vector3 mirada;
        if (bidireccionalPorLado)
        {
            destino = entroDesdeZona1 ? destinoZona2 : destinoZona1;
            mirada = entroDesdeZona1 ? miradaZona2 : miradaZona1;
        }
        else
        {
            destino = puntoDestino != null ? puntoDestino.position : destinoZona2;
            mirada = miradaZona2;
        }

        yield return StartCoroutine(MoverJugadorSeguro(jugador, destino, mirada));

        yield return new WaitForSeconds(0.05f);

        t = 0f;
        while (t < mitad)
        {
            t += Time.deltaTime;
            alphaFundido = 1f - Mathf.Clamp01(t / mitad);
            yield return null;
        }
        alphaFundido = 0f;

        tiempoProximoTeletransporte = Time.time + Mathf.Max(2.0f, cooldownSegundos);
        teletransportando = false;
    }

    private static IEnumerator MoverJugadorSeguro(Transform jugador, Vector3 destino, Vector3 direccionMirada)
    {
        CharacterController cc = jugador.GetComponentInParent<CharacterController>();
        Transform raizJugador = cc != null ? cc.transform : (jugador.root != null ? jugador.root : jugador);
        bool ccEstabaActivo = cc != null && cc.enabled;

        // Desactiva el CharacterController durante 0.05s al cambiar transform.position para garantizar el cruce.
        if (cc != null) cc.enabled = false;

        Rigidbody rb = raizJugador.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        raizJugador.position = destino;
        Vector3 dirPlana = new Vector3(direccionMirada.x, 0f, direccionMirada.z);
        if (dirPlana.sqrMagnitude > 0.01f)
        {
            raizJugador.rotation = Quaternion.LookRotation(dirPlana.normalized, Vector3.up);
        }

        yield return new WaitForSeconds(0.05f);

        if (cc != null) cc.enabled = ccEstabaActivo;
    }

    private static bool ExisteEnBuildSettings(string nombreEscena)
    {
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string ruta = SceneUtility.GetScenePathByBuildIndex(i);
            if (System.IO.Path.GetFileNameWithoutExtension(ruta) == nombreEscena)
            {
                return true;
            }
        }
        return false;
    }

    private void OnGUI()
    {
        if (alphaFundido <= 0.001f || texturaFundido == null)
        {
            return;
        }

        Color prev = GUI.color;
        Color c = colorFundido;
        c.a = alphaFundido;
        GUI.color = c;
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), texturaFundido);
        GUI.color = prev;
    }
}
