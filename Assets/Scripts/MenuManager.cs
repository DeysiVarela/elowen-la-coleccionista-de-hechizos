using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Rendering;

public class MenuManager : MonoBehaviour
{
    [Header("Audio del menu")]
    public AudioClip menuAmbient;
    [SerializeField, Range(0f, 1f)] private float ambientVolume = 0.18f;

    [Header("Assets del diorama")]
    public Material materialSueloDiorama;
    public Texture2D texturaSueloDiorama;
    public GameObject arbolAntiguoPrefab;
    public GameObject hongosAzulesPrefab;
    public GameObject pedestalRunicoPrefab;
    public GameObject rocaMusgoPrefab;
    public GameObject torreAntiguaPrefab;

    private const string EscenaNivel = "SampleScene";

    private static readonly string[] TitulosHistoria =
    {
        "El llamado del Grimorio",
        "Tres cristales antiguos",
        "El camino hacia la torre"
    };

    private static readonly string[] TextosHistoria =
    {
        "En lo profundo del bosque, una antigua torre guarda un Grimorio capaz de proteger la magia de Elowen. La joven maga emprende el viaje para encontrarlo.",
        "Tres cristales custodian el camino: Hielo, Plantas y Luz. Cada uno despierta una magia distinta y ayuda a superar los desafíos de la torre.",
        "Reúne los tres cristales, cruza el río helado y llega al Grimorio. Elowen está lista para convertirse en la Coleccionista de Hechizos."
    };

    private Canvas menuCanvas;
    private TMP_Text titleText;
    private TMP_Text subtitleText;
    private Button playButton;
    private Button quitButton;
    private GameObject storyPanel;
    private CanvasGroup storyCanvasGroup;
    private TMP_Text storyHeading;
    private TMP_Text storyBody;
    private TMP_Text nextButtonText;
    private Coroutine storyCoroutine;
    private int storyIndex;
    private bool isTyping;
    private Camera camaraMenu;
    private Vector3 posicionCamaraInicial;
    private Vector3 puntoMirada;
    private Material materialSueloInstancia;
    private bool movimientoCamaraActivo = true;

    private void Awake()
    {
        // En el menu el cursor debe estar visible y poder moverse libremente.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        menuCanvas = GetComponent<Canvas>();
        if (menuCanvas == null)
        {
            Debug.LogError("MenuManager debe estar en el mismo objeto que el Canvas.");
            enabled = false;
            return;
        }

        // La interfaz se prepara primero para que un problema con un prefab
        // no impida mostrar el menú ni crear la introducción.
        PrepararMenuPrincipal();
        IniciarAudioAmbiental();
        CrearPanelHistoria();
    }

    private void Start()
    {
        PrepararDiorama();
    }

    private void OnDestroy()
    {
        if (materialSueloInstancia != null)
            Destroy(materialSueloInstancia);
    }

    public void Jugar()
    {
        movimientoCamaraActivo = false;

        if (storyPanel == null)
        {
            Debug.LogError("No se pudo iniciar la introducción: falta PanelIntroHistoria.");
            return;
        }

        if (storyPanel.activeSelf)
            return;

        if (titleText != null)
            titleText.gameObject.SetActive(false);
        if (subtitleText != null)
            subtitleText.gameObject.SetActive(false);
        if (playButton != null)
            playButton.gameObject.SetActive(false);
        if (quitButton != null)
            quitButton.gameObject.SetActive(false);

        storyPanel.SetActive(true);
        storyIndex = 0;
        storyCoroutine = StartCoroutine(MostrarHistoria(storyIndex));
    }

    public void Salir()
    {
        // Cierra el juego compilado. En el editor no cierra Unity.
        Application.Quit();
    }

    private void LateUpdate()
    {
        if (!movimientoCamaraActivo || camaraMenu == null)
            return;

        float tiempo = Time.unscaledTime * 0.22f;
        Vector3 oscilacion = new Vector3(
            Mathf.Sin(tiempo) * 0.22f,
            Mathf.Sin(tiempo * 0.7f) * 0.08f,
            0f);

        camaraMenu.transform.position = posicionCamaraInicial + oscilacion;
        camaraMenu.transform.LookAt(puntoMirada);
    }

    private void PrepararDiorama()
    {
        // El plano existente se reutiliza como suelo y conserva su collider.
        GameObject suelo = GameObject.Find("Suelo_Bosque_Menu");
        if (suelo == null)
            suelo = GameObject.Find("Plane");

        if (suelo != null)
        {
            suelo.transform.position = new Vector3(0f, 0f, 6f);
            suelo.transform.localScale = new Vector3(2.1f, 1f, 1.6f);

            MeshRenderer rendererSuelo = suelo.GetComponent<MeshRenderer>();
            if (rendererSuelo != null && materialSueloDiorama != null)
            {
                materialSueloInstancia = new Material(materialSueloDiorama);
                materialSueloInstancia.SetColor("_BaseColor", new Color(0.68f, 0.72f, 0.56f, 1f));
                materialSueloInstancia.SetFloat("_Smoothness", 0.12f);
                if (texturaSueloDiorama != null)
                {
                    materialSueloInstancia.SetTexture("_BaseMap", texturaSueloDiorama);
                    materialSueloInstancia.SetTextureScale("_BaseMap", new Vector2(4f, 4f));
                }

                rendererSuelo.sharedMaterial = materialSueloInstancia;
            }
            else
            {
                Debug.LogError("No se pudo aplicar el material de bosque al suelo del menu.");
            }
        }
        else
            Debug.LogError("No se encontro el suelo Suelo_Bosque_Menu en MenuPrincipal.");

        // Estos objetos eran primitivas de prueba y no forman parte del decorado.
        DesactivarObjetoDePrueba("Cylinder");
        DesactivarObjetoDePrueba("Cube");

        GameObject raizDiorama = new GameObject("DioramaMenu_Runtime");
        InstanciarPrefab(
            arbolAntiguoPrefab,
            "Arbol_Antiguo_Izquierdo",
            new Vector3(-5f, 0f, 6f),
            new Vector3(3.6f, 3.6f, 3.6f),
            18f,
            raizDiorama.transform);
        InstanciarPrefab(
            arbolAntiguoPrefab,
            "Arbol_Antiguo_Derecho",
            new Vector3(5f, 0f, 7f),
            new Vector3(3.6f, 3.6f, 3.6f),
            -18f,
            raizDiorama.transform);

        Transform torre = InstanciarPrefab(
            torreAntiguaPrefab,
            "Torre_Antigua_Fondo",
            new Vector3(0f, 0f, 13f),
            new Vector3(10f, 10f, 10f),
            0f,
            raizDiorama.transform);
        if (torre != null)
            torre.rotation = Quaternion.Euler(-90f, 0f, -140f);

        Transform pedestal = InstanciarPrefab(
            pedestalRunicoPrefab,
            "Pedestal_Runico_Menu",
            new Vector3(0f, 0f, 4f),
            new Vector3(1.5f, 1.5f, 1.5f),
            0f,
            raizDiorama.transform);

        InstanciarPrefab(
            rocaMusgoPrefab,
            "Roca_Musgo_Izquierda",
            new Vector3(-2.6f, 0f, 2.8f),
            new Vector3(2f, 2f, 2f),
            25f,
            raizDiorama.transform);
        InstanciarPrefab(
            rocaMusgoPrefab,
            "Roca_Musgo_Derecha",
            new Vector3(2.6f, 0f, 3.4f),
            new Vector3(2f, 2f, 2f),
            -20f,
            raizDiorama.transform);

        InstanciarPrefab(
            hongosAzulesPrefab,
            "Hongos_Azules_Izquierda",
            new Vector3(-1.9f, 0f, 4.9f),
            new Vector3(1.6f, 1.6f, 1.6f),
            15f,
            raizDiorama.transform);
        InstanciarPrefab(
            hongosAzulesPrefab,
            "Hongos_Azules_Derecha",
            new Vector3(1.9f, 0f, 4.7f),
            new Vector3(1.6f, 1.6f, 1.6f),
            -15f,
            raizDiorama.transform);

        if (pedestal != null)
            puntoMirada = pedestal.position + Vector3.up * 1.2f;
        else
            puntoMirada = new Vector3(0f, 1.2f, 4f);

        camaraMenu = Camera.main;
        if (camaraMenu != null)
        {
            posicionCamaraInicial = camaraMenu.transform.position;
            camaraMenu.transform.LookAt(puntoMirada);
        }

        ConfigurarIluminacionDiorama();
        CrearLuzDelPedestal();
        CrearLuciérnagas(raizDiorama.transform);
    }

    private void DesactivarObjetoDePrueba(string nombre)
    {
        GameObject objeto = GameObject.Find(nombre);
        if (objeto != null)
            objeto.SetActive(false);
    }

    private Transform InstanciarPrefab(
        GameObject prefab,
        string nombre,
        Vector3 posicion,
        Vector3 escala,
        float giroY,
        Transform padre)
    {
        if (prefab == null)
        {
            Debug.LogError("Falta asignar el prefab " + nombre + " en MenuManager.");
            return null;
        }

        Vector3 rotacionPrefab = prefab.transform.eulerAngles;
        Quaternion rotacion = Quaternion.Euler(rotacionPrefab.x, giroY, rotacionPrefab.z);
        GameObject instancia = Instantiate(prefab, posicion, rotacion, padre);
        instancia.name = nombre;
        instancia.transform.localScale = escala;

        foreach (Collider colisionador in instancia.GetComponentsInChildren<Collider>(true))
            colisionador.enabled = false;

        return instancia.transform;
    }

    private void ConfigurarIluminacionDiorama()
    {
        // La niebla y la luz ambiental dan profundidad sin oscurecer demasiado el menú.
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.025f, 0.055f, 0.04f, 1f);
        RenderSettings.fogDensity = 0.018f;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.11f, 0.16f, 0.12f, 1f);

        GameObject luzDireccional = GameObject.Find("Directional Light");
        if (luzDireccional != null)
        {
            Light luz = luzDireccional.GetComponent<Light>();
            if (luz != null)
            {
                luz.color = new Color(0.66f, 0.75f, 0.63f, 1f);
                luz.intensity = 0.4f;
            }
        }
    }

    private void CrearLuzDelPedestal()
    {
        GameObject luzObject = new GameObject("Luz_Esmeralda_Pedestal");
        luzObject.transform.position = new Vector3(0f, 2.3f, 4f);

        Light luz = luzObject.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = new Color(0.58f, 1f, 0.66f, 1f);
        luz.intensity = 3f;
        luz.range = 8f;
        luz.shadows = LightShadows.Soft;
    }

    private void CrearLuciérnagas(Transform padre)
    {
        GameObject luciernagasObject = new GameObject("Luciérnagas");
        luciernagasObject.transform.SetParent(padre, false);
        luciernagasObject.transform.position = new Vector3(0f, 2f, 6f);

        ParticleSystem particulas = luciernagasObject.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = particulas.main;
        main.loop = true;
        main.maxParticles = 36;
        main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.04f, 0.14f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.09f);
        main.startColor = new Color(1f, 0.86f, 0.45f, 0.8f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.EmissionModule emision = particulas.emission;
        emision.rateOverTime = 5f;

        ParticleSystem.ShapeModule forma = particulas.shape;
        forma.shapeType = ParticleSystemShapeType.Sphere;
        forma.radius = 4.5f;

        ParticleSystemRenderer rendererParticulas = particulas.GetComponent<ParticleSystemRenderer>();
        rendererParticulas.renderMode = ParticleSystemRenderMode.Billboard;
        rendererParticulas.shadowCastingMode = ShadowCastingMode.Off;
        rendererParticulas.receiveShadows = false;

        Shader shaderParticulas = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shaderParticulas == null)
            shaderParticulas = Shader.Find("Particles/Standard Unlit");

        if (shaderParticulas != null)
        {
            Material materialParticulas = new Material(shaderParticulas);
            rendererParticulas.material = materialParticulas;
        }

        particulas.Play();
    }

    private void PrepararMenuPrincipal()
    {
        CrearPanelDecorativoUI();

        GameObject titleObject = GameObject.Find("Elowen, la Coleccionista de Hechizos");
        if (titleObject != null)
        {
            titleText = titleObject.GetComponent<TMP_Text>();
            if (titleText != null)
            {
                titleText.fontSize = 50f;
                titleText.fontSizeMin = 30f;
                titleText.fontSizeMax = 54f;
                titleText.enableAutoSizing = true;
                titleText.textWrappingMode = TextWrappingModes.Normal;
                titleText.alignment = TextAlignmentOptions.Center;
                titleText.fontStyle = FontStyles.Bold;
                titleText.color = new Color(0.95f, 0.88f, 0.66f, 1f);
                titleText.raycastTarget = false;
                AgregarSombra(titleText, new Color(0.01f, 0.03f, 0.02f, 0.9f));
            }
        }
        else
        {
            Debug.LogWarning("No se encontro el titulo del menu principal.");
        }

        subtitleText = CrearTexto(
            "SubtituloMenu",
            menuCanvas.transform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, 110f),
            new Vector2(1500f, 70f),
            25f,
            false);
        subtitleText.text = "Una travesía entre magia, bosque y antiguos secretos";
        subtitleText.color = new Color(0.82f, 0.88f, 0.78f, 1f);

        GameObject playObject = GameObject.Find("BotonJugar");
        if (playObject != null)
        {
            playButton = playObject.GetComponent<Button>();
            if (playButton != null)
            {
                EstilizarBoton(playButton);

                TMP_Text playLabel = playButton.GetComponentInChildren<TMP_Text>(true);
                if (playLabel != null)
                {
                    playLabel.text = "Jugar";
                    playLabel.fontSize = 28f;
                    playLabel.fontStyle = FontStyles.Bold;
                    playLabel.color = new Color(0.96f, 0.9f, 0.72f, 1f);
                    playLabel.raycastTarget = false;
                }

                bool tieneEventoJugar = false;
                for (int i = 0; i < playButton.onClick.GetPersistentEventCount(); i++)
                {
                    if (playButton.onClick.GetPersistentTarget(i) == this &&
                        playButton.onClick.GetPersistentMethodName(i) == nameof(Jugar))
                    {
                        tieneEventoJugar = true;
                        break;
                    }
                }

                if (!tieneEventoJugar && playButton.onClick.GetPersistentEventCount() == 0)
                    playButton.onClick.AddListener(Jugar);
                else if (!tieneEventoJugar)
                    Debug.LogError("El OnClick de BotonJugar no apunta a MenuManager.Jugar().");
            }
            else
                Debug.LogError("BotonJugar no tiene un componente Button.");
        }
        else
        {
            Debug.LogWarning("No se encontro el boton BotonJugar.");
        }

        quitButton = CrearBoton(
            menuCanvas.transform,
            "BotonSalirMenu",
            "Salir",
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, -235f),
            new Vector2(320f, 72f),
            Salir);
    }

    private void CrearPanelDecorativoUI()
    {
        GameObject panelObject = new GameObject(
            "PanelSombraMenu",
            typeof(RectTransform),
            typeof(Image));
        panelObject.transform.SetParent(menuCanvas.transform, false);

        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = new Vector2(0f, -35f);
        panelRect.sizeDelta = new Vector2(1120f, 520f);

        Image panelImage = panelObject.GetComponent<Image>();
        panelImage.color = new Color(0.015f, 0.035f, 0.025f, 0.5f);
        panelImage.raycastTarget = false;
        panelObject.transform.SetAsFirstSibling();
    }

    private void IniciarAudioAmbiental()
    {
        if (menuAmbient == null)
            return;

        AudioSource audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.clip = menuAmbient;
        audioSource.loop = true;
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        audioSource.volume = ambientVolume;
        audioSource.Play();
    }

    private void CrearPanelHistoria()
    {
        if (menuCanvas == null)
        {
            Debug.LogError("MenuManager debe estar en el mismo objeto que el Canvas.");
            return;
        }

        storyPanel = new GameObject(
            "PanelIntroHistoria",
            typeof(RectTransform),
            typeof(Image),
            typeof(CanvasGroup));
        storyPanel.transform.SetParent(menuCanvas.transform, false);

        RectTransform panelRect = storyPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        Image panelImage = storyPanel.GetComponent<Image>();
        panelImage.color = new Color(0.035f, 0.065f, 0.045f, 0.97f);
        panelImage.raycastTarget = true;

        storyCanvasGroup = storyPanel.GetComponent<CanvasGroup>();
        storyCanvasGroup.alpha = 0f;
        storyCanvasGroup.interactable = false;
        storyCanvasGroup.blocksRaycasts = true;

        storyHeading = CrearTexto(
            "TituloHistoria",
            storyPanel.transform,
            new Vector2(0.5f, 0.78f),
            Vector2.zero,
            new Vector2(1400f, 120f),
            42f,
            true);

        storyBody = CrearTexto(
            "TextoHistoria",
            storyPanel.transform,
            new Vector2(0.5f, 0.52f),
            new Vector2(0f, -20f),
            new Vector2(1320f, 420f),
            30f,
            false);
        storyBody.color = new Color(0.91f, 0.91f, 0.84f, 1f);

        Button nextButton = CrearBoton(
            storyPanel.transform,
            "BotonSiguiente",
            "Siguiente",
            new Vector2(0.5f, 0.18f),
            new Vector2(-230f, 0f),
            new Vector2(400f, 82f),
            SiguienteHistoria);
        nextButtonText = nextButton.GetComponentInChildren<TMP_Text>(true);

        CrearBoton(
            storyPanel.transform,
            "BotonSaltarIntro",
            "Saltar intro",
            new Vector2(0.5f, 0.18f),
            new Vector2(230f, 0f),
            new Vector2(400f, 82f),
            CargarNivel);

        storyPanel.SetActive(false);
    }

    private TMP_Text CrearTexto(
        string nombre,
        Transform padre,
        Vector2 ancla,
        Vector2 posicion,
        Vector2 tamano,
        float tamanoFuente,
        bool negrita)
    {
        GameObject textoObject = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI));
        textoObject.transform.SetParent(padre, false);

        RectTransform textoRect = textoObject.GetComponent<RectTransform>();
        textoRect.anchorMin = ancla;
        textoRect.anchorMax = ancla;
        textoRect.anchoredPosition = posicion;
        textoRect.sizeDelta = tamano;

        TMP_Text texto = textoObject.GetComponent<TMP_Text>();
        if (titleText != null && titleText.font != null)
            texto.font = titleText.font;

        texto.fontSize = tamanoFuente;
        texto.alignment = TextAlignmentOptions.Center;
        texto.textWrappingMode = TextWrappingModes.Normal;
        texto.raycastTarget = false;
        texto.color = new Color(0.95f, 0.88f, 0.66f, 1f);
        if (negrita)
            texto.fontStyle = FontStyles.Bold;

        AgregarSombra(texto, new Color(0.01f, 0.03f, 0.02f, 0.9f));
        return texto;
    }

    private Button CrearBoton(
        Transform padre,
        string nombre,
        string etiqueta,
        Vector2 ancla,
        Vector2 posicion,
        Vector2 tamano,
        UnityAction accion)
    {
        GameObject botonObject = new GameObject(
            nombre,
            typeof(RectTransform),
            typeof(Image),
            typeof(Button));
        botonObject.transform.SetParent(padre, false);

        RectTransform botonRect = botonObject.GetComponent<RectTransform>();
        botonRect.anchorMin = ancla;
        botonRect.anchorMax = ancla;
        botonRect.anchoredPosition = posicion;
        botonRect.sizeDelta = tamano;

        Image imagen = botonObject.GetComponent<Image>();
        Button boton = botonObject.GetComponent<Button>();
        boton.targetGraphic = imagen;
        EstilizarBoton(boton);
        boton.onClick.AddListener(accion);

        GameObject etiquetaObject = new GameObject(
            "Texto",
            typeof(RectTransform),
            typeof(TextMeshProUGUI));
        etiquetaObject.transform.SetParent(botonObject.transform, false);

        RectTransform etiquetaRect = etiquetaObject.GetComponent<RectTransform>();
        etiquetaRect.anchorMin = Vector2.zero;
        etiquetaRect.anchorMax = Vector2.one;
        etiquetaRect.offsetMin = Vector2.zero;
        etiquetaRect.offsetMax = Vector2.zero;

        TMP_Text texto = etiquetaObject.GetComponent<TMP_Text>();
        if (titleText != null && titleText.font != null)
            texto.font = titleText.font;
        texto.text = etiqueta;
        texto.fontSize = 26f;
        texto.fontStyle = FontStyles.Bold;
        texto.color = new Color(0.96f, 0.9f, 0.72f, 1f);
        texto.alignment = TextAlignmentOptions.Center;
        texto.raycastTarget = false;

        return boton;
    }

    private void EstilizarBoton(Button boton)
    {
        ColorBlock colores = boton.colors;
        colores.normalColor = new Color(0.13f, 0.27f, 0.18f, 1f);
        colores.highlightedColor = new Color(0.24f, 0.4f, 0.28f, 1f);
        colores.pressedColor = new Color(0.07f, 0.16f, 0.1f, 1f);
        colores.selectedColor = colores.highlightedColor;
        colores.fadeDuration = 0.16f;
        boton.colors = colores;

        // Establece el color base además de los colores de transición del botón.
        if (boton.targetGraphic != null)
            boton.targetGraphic.color = colores.normalColor;
    }

    private void AgregarSombra(TMP_Text texto, Color color)
    {
        Shadow sombra = texto.GetComponent<Shadow>();
        if (sombra == null)
            sombra = texto.gameObject.AddComponent<Shadow>();

        sombra.effectColor = color;
        sombra.effectDistance = new Vector2(2f, -2f);
    }

    private IEnumerator MostrarHistoria(int indice)
    {
        storyCanvasGroup.interactable = false;
        yield return Desvanecer(0f, indice == 0 ? 0f : 0.25f);

        storyHeading.text = TitulosHistoria[indice];
        storyBody.text = TextosHistoria[indice];
        storyBody.maxVisibleCharacters = 0;
        storyBody.ForceMeshUpdate();

        if (nextButtonText != null)
            nextButtonText.text = indice == TitulosHistoria.Length - 1 ? "Comenzar" : "Siguiente";

        yield return Desvanecer(1f, 0.65f);
        storyCanvasGroup.interactable = true;
        yield return EscribirTexto();
        storyCoroutine = null;
    }

    private IEnumerator Desvanecer(float alphaFinal, float duracion)
    {
        float alphaInicial = storyCanvasGroup.alpha;
        if (duracion <= 0f)
        {
            storyCanvasGroup.alpha = alphaFinal;
            yield break;
        }

        float tiempo = 0f;
        while (tiempo < duracion)
        {
            tiempo += Time.unscaledDeltaTime;
            storyCanvasGroup.alpha = Mathf.Lerp(alphaInicial, alphaFinal, tiempo / duracion);
            yield return null;
        }

        storyCanvasGroup.alpha = alphaFinal;
    }

    private IEnumerator EscribirTexto()
    {
        isTyping = true;
        storyBody.ForceMeshUpdate();
        int cantidadCaracteres = storyBody.textInfo.characterCount;

        for (int visibles = 1; visibles <= cantidadCaracteres; visibles++)
        {
            storyBody.maxVisibleCharacters = visibles;
            yield return new WaitForSecondsRealtime(0.025f);
        }

        storyBody.maxVisibleCharacters = cantidadCaracteres;
        isTyping = false;
    }

    private void SiguienteHistoria()
    {
        if (isTyping)
        {
            if (storyCoroutine != null)
                StopCoroutine(storyCoroutine);

            storyBody.maxVisibleCharacters = storyBody.textInfo.characterCount;
            storyCanvasGroup.alpha = 1f;
            storyCanvasGroup.interactable = true;
            isTyping = false;
            storyCoroutine = null;
            return;
        }

        if (storyIndex < TitulosHistoria.Length - 1)
        {
            storyIndex++;
            storyCoroutine = StartCoroutine(MostrarHistoria(storyIndex));
        }
        else
        {
            CargarNivel();
        }
    }

    private void CargarNivel()
    {
        SceneManager.LoadScene(EscenaNivel);
    }
}
