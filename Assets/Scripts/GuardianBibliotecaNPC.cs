using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GuardianBibliotecaNPC : MonoBehaviour
{
    private const string MenuSceneName = "MenuPrincipal";

    [Header("Identidad y Diálogo")]
    public string nombreNPC = "Archivista Valerius";
    [TextArea(3, 5)]
    public string textoDialogo = "¡Has purificado el Bosque de Cenizas y disipado las llamas oscuras! Como recompensa por restaurar la luz en este santuario, te otorgo el Tomo del Alba Élfica.";
    public string nombreRecompensa = "Tomo del Alba Élfica";

    [Header("Referencias Visuales y Efectos")]
    public Transform raizVisual;
    public Transform indicadorInteractuar;
    public ParticleSystem efectoRecompensaDorada;
    public AudioClip sonidoRecompensa;

    [Header("Postura Natural (Quitar T-Pose)")]
    public float anguloBajarBrazos = 70f;
    public float anguloInclinacionAdelante = 10f;
    public float anguloCodos = 18f;
    public float velocidadRespiracion = 1.6f;

    private bool jugadorCerca;
    private bool dialogoAbierto;
    private bool recompensaReclamada;
    private bool mostrarNivelCompletado;

    private PlayerController playerController;
    private ThirdPersonCamera cameraController;

    private Vector3 escalaInicialVisual = Vector3.one;
    private Vector3 posicionInicialIndicador;

    private Transform huesoBrazoIzq;
    private Transform huesoBrazoDer;
    private Transform huesoAntebrazoIzq;
    private Transform huesoAntebrazoDer;
    private Transform huesoManoIzq;
    private Transform huesoManoDer;
    private Transform huesoTorso;

    private Quaternion rotInicialBrazoIzq;
    private Quaternion rotInicialBrazoDer;
    private Quaternion rotInicialAntebrazoIzq;
    private Quaternion rotInicialAntebrazoDer;
    private Quaternion rotInicialTorso;

    private void Start()
    {
        if (raizVisual != null)
        {
            escalaInicialVisual = raizVisual.localScale;
            BuscarHuesosEsqueleto(raizVisual);
        }

        if (indicadorInteractuar != null)
        {
            posicionInicialIndicador = indicadorInteractuar.localPosition;
        }
    }

    private void Update()
    {
        AnimarIndicador();

        if (!jugadorCerca || dialogoAbierto || recompensaReclamada)
        {
            return;
        }

        bool presionoE = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
        bool presionoClic = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

        if (presionoE || presionoClic)
        {
            AbrirDialogo();
        }
    }

    private void LateUpdate()
    {
        float respiracion = Mathf.Sin(Time.time * velocidadRespiracion);

        // 1. Restaura rotaciones base antes de aplicar la postura natural (quita T-pose).
        if (huesoTorso != null)
        {
            huesoTorso.localRotation = rotInicialTorso * Quaternion.Euler(respiracion * 1.2f, 0f, 0f);
        }

        AplicarPosturaBrazo(
            huesoBrazoIzq,
            rotInicialBrazoIzq,
            huesoAntebrazoIzq,
            rotInicialAntebrazoIzq,
            huesoManoIzq,
            anguloBajarBrazos - respiracion * 1.6f);

        AplicarPosturaBrazo(
            huesoBrazoDer,
            rotInicialBrazoDer,
            huesoAntebrazoDer,
            rotInicialAntebrazoDer,
            huesoManoDer,
            anguloBajarBrazos - respiracion * 1.6f);

        // Respiración sutil en la raíz visual.
        if (raizVisual != null)
        {
            Vector3 escala = escalaInicialVisual;
            escala.y = escalaInicialVisual.y * (1f + respiracion * 0.008f);
            raizVisual.localScale = escala;
        }
    }

    private void AplicarPosturaBrazo(
        Transform brazo,
        Quaternion rotInicialBrazo,
        Transform antebrazo,
        Quaternion rotInicialAntebrazo,
        Transform mano,
        float gradosHaciaAbajo)
    {
        if (brazo == null)
        {
            return;
        }

        brazo.localRotation = rotInicialBrazo;
        if (antebrazo != null)
        {
            antebrazo.localRotation = rotInicialAntebrazo;
        }

        Vector3 dirBrazo = antebrazo != null
            ? (antebrazo.position - brazo.position).normalized
            : (brazo.position - transform.position).normalized;

        Vector3 ejeBajar = Vector3.Cross(dirBrazo, -transform.up);
        if (ejeBajar.sqrMagnitude > 0.0001f)
        {
            brazo.rotation = Quaternion.AngleAxis(gradosHaciaAbajo, ejeBajar.normalized) * brazo.rotation;
        }

        // Ligera inclinación hacia adelante para postura relajada de archivista.
        Vector3 dirActual = antebrazo != null
            ? (antebrazo.position - brazo.position).normalized
            : -transform.up;
        Vector3 ejeAdelante = Vector3.Cross(dirActual, transform.forward);
        if (ejeAdelante.sqrMagnitude > 0.0001f)
        {
            brazo.rotation = Quaternion.AngleAxis(anguloInclinacionAdelante, ejeAdelante.normalized) * brazo.rotation;
        }

        // Flexión suave del antebrazo hacia adelante.
        if (antebrazo != null && mano != null)
        {
            Vector3 dirAntebrazo = (mano.position - antebrazo.position).normalized;
            Vector3 ejeCodo = Vector3.Cross(dirAntebrazo, transform.forward);
            if (ejeCodo.sqrMagnitude > 0.0001f)
            {
                antebrazo.rotation = Quaternion.AngleAxis(anguloCodos, ejeCodo.normalized) * antebrazo.rotation;
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
        {
            return;
        }

        jugadorCerca = true;
        playerController = other.GetComponent<PlayerController>() ?? other.GetComponentInParent<PlayerController>();
        Camera cam = Camera.main;
        if (cam != null)
        {
            cameraController = cam.GetComponent<ThirdPersonCamera>();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player"))
        {
            return;
        }

        jugadorCerca = false;
    }

    private void AbrirDialogo()
    {
        dialogoAbierto = true;
        BloquearControlJugador(true);
    }

    private void CerrarPaneles()
    {
        dialogoAbierto = false;
        mostrarNivelCompletado = false;
        BloquearControlJugador(false);
    }

    public void ReclamarRecompensa()
    {
        if (recompensaReclamada)
        {
            return;
        }

        recompensaReclamada = true;
        dialogoAbierto = false;
        mostrarNivelCompletado = true;

        if (indicadorInteractuar != null)
        {
            indicadorInteractuar.gameObject.SetActive(false);
        }

        if (efectoRecompensaDorada != null)
        {
            efectoRecompensaDorada.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            efectoRecompensaDorada.Play();
        }

        if (sonidoRecompensa != null)
        {
            AudioSource.PlayClipAtPoint(sonidoRecompensa, transform.position);
        }

        Debug.Log("Recompensa reclamada con " + nombreNPC + ": " + nombreRecompensa + ". ¡Nivel completado!");
    }

    private void BloquearControlJugador(bool bloquear)
    {
        Cursor.lockState = bloquear ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = bloquear;

        if (playerController != null)
        {
            playerController.enabled = !bloquear;
        }

        if (cameraController != null)
        {
            cameraController.enabled = !bloquear;
        }
    }

    private void AnimarIndicador()
    {
        if (indicadorInteractuar == null || !indicadorInteractuar.gameObject.activeSelf)
        {
            return;
        }

        Vector3 pos = posicionInicialIndicador;
        pos.y += Mathf.Sin(Time.time * 2.6f) * 0.12f;
        indicadorInteractuar.localPosition = pos;
        indicadorInteractuar.Rotate(0f, 90f * Time.deltaTime, 0f, Space.Self);
    }

    private void BuscarHuesosEsqueleto(Transform raiz)
    {
        Transform[] todos = raiz.GetComponentsInChildren<Transform>(true);
        foreach (Transform t in todos)
        {
            string n = t.name.ToLowerInvariant();
            if (n.Contains("twist") || n.Contains("sharebone"))
            {
                continue;
            }

            bool esIzq = n.StartsWith("l_") || n.Contains("_l") || n.Contains("left");
            bool esDer = n.StartsWith("r_") || n.Contains("_r") || n.Contains("right");

            if (huesoBrazoIzq == null && esIzq && (n.Contains("upperarm") || n.Contains("arm")) && !n.Contains("forearm") && !n.Contains("lowerarm"))
            {
                huesoBrazoIzq = t;
                rotInicialBrazoIzq = t.localRotation;
            }
            else if (huesoBrazoDer == null && esDer && (n.Contains("upperarm") || n.Contains("arm")) && !n.Contains("forearm") && !n.Contains("lowerarm"))
            {
                huesoBrazoDer = t;
                rotInicialBrazoDer = t.localRotation;
            }
            else if (huesoAntebrazoIzq == null && esIzq && (n.Contains("forearm") || n.Contains("lowerarm") || n.Contains("elbow")))
            {
                huesoAntebrazoIzq = t;
                rotInicialAntebrazoIzq = t.localRotation;
            }
            else if (huesoAntebrazoDer == null && esDer && (n.Contains("forearm") || n.Contains("lowerarm") || n.Contains("elbow")))
            {
                huesoAntebrazoDer = t;
                rotInicialAntebrazoDer = t.localRotation;
            }
            else if (huesoManoIzq == null && esIzq && n.Contains("hand"))
            {
                huesoManoIzq = t;
            }
            else if (huesoManoDer == null && esDer && n.Contains("hand"))
            {
                huesoManoDer = t;
            }
            else if (huesoTorso == null && (n.Contains("spine02") || n.Contains("chest") || n.Contains("spine1") || n.Contains("spine")))
            {
                huesoTorso = t;
                rotInicialTorso = t.localRotation;
            }
        }
    }

    private void OnGUI()
    {
        if (jugadorCerca && !dialogoAbierto && !recompensaReclamada)
        {
            float anchoAviso = 460f;
            Rect rectAviso = new Rect(
                (Screen.width - anchoAviso) * 0.5f,
                Screen.height - 92f,
                anchoAviso,
                46f);

            Color prev = GUI.color;
            GUI.color = new Color(0.08f, 0.09f, 0.14f, 0.88f);
            GUI.Box(rectAviso, GUIContent.none);
            GUI.color = prev;

            GUIStyle estiloAviso = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            estiloAviso.normal.textColor = new Color(1f, 0.90f, 0.55f, 1f);
            GUI.Label(rectAviso, "Presiona [E] o clic para hablar con " + nombreNPC, estiloAviso);
            return;
        }

        if (dialogoAbierto)
        {
            DibujarVentanaDialogo();
            return;
        }

        if (mostrarNivelCompletado)
        {
            DibujarVentanaNivelCompletado();
        }
    }

    private void DibujarVentanaDialogo()
    {
        float ancho = Mathf.Min(640f, Mathf.Max(320f, Screen.width - 48f));
        float alto = 270f;
        Rect panel = new Rect(
            (Screen.width - ancho) * 0.5f,
            Screen.height - alto - 44f,
            ancho,
            alto);

        Color prev = GUI.color;
        GUI.color = new Color(0.07f, 0.08f, 0.13f, 0.95f);
        GUI.Box(panel, GUIContent.none);
        GUI.color = prev;

        GUIStyle estiloNombre = new GUIStyle(GUI.skin.label)
        {
            fontSize = 24,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft
        };
        estiloNombre.normal.textColor = new Color(1f, 0.86f, 0.42f, 1f);

        GUIStyle estiloTexto = new GUIStyle(GUI.skin.label)
        {
            fontSize = 18,
            wordWrap = true,
            alignment = TextAnchor.UpperLeft
        };
        estiloTexto.normal.textColor = new Color(0.95f, 0.95f, 0.97f, 1f);

        GUI.Label(new Rect(panel.x + 26f, panel.y + 18f, panel.width - 52f, 36f), nombreNPC, estiloNombre);
        GUI.Label(new Rect(panel.x + 26f, panel.y + 62f, panel.width - 52f, 118f), textoDialogo, estiloTexto);

        float anchoBoton = 240f;
        float xBoton = panel.x + (panel.width - anchoBoton) * 0.5f;
        if (GUI.Button(new Rect(xBoton, panel.y + alto - 66f, anchoBoton, 44f), "Reclamar Recompensa"))
        {
            ReclamarRecompensa();
        }
    }

    private void DibujarVentanaNivelCompletado()
    {
        float ancho = Mathf.Min(580f, Mathf.Max(300f, Screen.width - 32f));
        float alto = 320f;
        Rect panel = new Rect(
            (Screen.width - ancho) * 0.5f,
            (Screen.height - alto) * 0.5f,
            ancho,
            alto);

        Color prev = GUI.color;
        GUI.color = new Color(0.08f, 0.12f, 0.10f, 0.96f);
        GUI.Box(panel, GUIContent.none);
        GUI.color = prev;

        GUIStyle estiloTitulo = new GUIStyle(GUI.skin.label)
        {
            fontSize = 30,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        estiloTitulo.normal.textColor = new Color(1f, 0.88f, 0.45f, 1f);

        GUIStyle estiloMensaje = new GUIStyle(GUI.skin.label)
        {
            fontSize = 18,
            wordWrap = true,
            alignment = TextAnchor.MiddleCenter
        };
        estiloMensaje.normal.textColor = Color.white;

        GUI.Label(new Rect(panel.x + 20f, panel.y + 22f, panel.width - 40f, 48f), "¡Nivel Completado!", estiloTitulo);
        GUI.Label(
            new Rect(panel.x + 24f, panel.y + 78f, panel.width - 48f, 88f),
            "Has recibido el " + nombreRecompensa + " de manos del " + nombreNPC + ".",
            estiloMensaje);

        float anchoBtn = panel.width - 80f;
        float xBtn = panel.x + 40f;
        if (GUI.Button(new Rect(xBtn, panel.y + 180f, anchoBtn, 40f), "Continuar explorando"))
        {
            CerrarPaneles();
        }
        if (GUI.Button(new Rect(xBtn, panel.y + 228f, anchoBtn, 40f), "Reiniciar nivel"))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
        if (GUI.Button(new Rect(xBtn, panel.y + 274f, anchoBtn, 36f), "Menú principal"))
        {
            IrAlMenu();
        }
    }

    private void IrAlMenu()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string rutaEscena = SceneUtility.GetScenePathByBuildIndex(i);
            string nombreEscena = System.IO.Path.GetFileNameWithoutExtension(rutaEscena);
            if (nombreEscena == MenuSceneName)
            {
                SceneManager.LoadScene(MenuSceneName);
                return;
            }
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
