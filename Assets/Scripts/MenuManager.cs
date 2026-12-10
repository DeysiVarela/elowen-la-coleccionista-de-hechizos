using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

public class MenuManager : MonoBehaviour
{
    [Header("Video de intro inicial (antes del menu)")]
    [Tooltip("Video que se reproduce a pantalla completa antes de mostrar el Menú Principal.")]
    public VideoClip videoIntroInicial;
    [SerializeField] private bool permitirSaltarIntro = true;
    [SerializeField] private float duracionFadeSalidaIntro = 0.75f;

    [Header("Fondo visual del menu")]
    [Tooltip("Ilustración principal del menú (pantalla completa con animación suave).")]
    public Texture2D imagenFondoMenu;
    [Tooltip("Opcional: si asignas un VideoClip (.mp4), se reproducirá en bucle como fondo en lugar de la imagen.")]
    public VideoClip videoFondoOpcional;
    [SerializeField] private bool animarZoomFondo = true;
    [SerializeField] private bool mostrarParticulasUI = true;

    [Header("Audio del menu")]
    [Tooltip("Si está activo y no hay Menu Ambient asignado, reproduce un tema procedural.")]
    public bool usarTemaMusicalProcedural = false;
    [Tooltip("Música exclusiva del Menú Principal (se detiene al entrar al nivel).")]
    public AudioClip menuAmbient;
    [SerializeField, Range(0f, 1f)] private float ambientVolume = 0.55f;
    [SerializeField, Range(0f, 1f)] private float volumenSfxUI = 0.50f;

    [Header("Assets del diorama (respaldo si no hay imagen ni video)")]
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

    private struct ParticulaUI
    {
        public RectTransform rect;
        public Image imagen;
        public Vector2 posBase;
        public float velocidadY;
        public float amplitudX;
        public float frecuencia;
        public float fase;
        public float alphaMax;
    }

    private static MenuManager instanciaActiva;

    private Canvas menuCanvas;
    private GameObject contenedorMenuPrincipal;
    private RectTransform fondoAnimadoRect;
    private RawImage fondoRawImage;
    private VideoPlayer videoPlayer;
    private RenderTexture videoRenderTexture;
    private Texture2D texturaVignette;
    private Texture2D texturaParticulaSuave;
    private readonly List<ParticulaUI> particulasUI = new List<ParticulaUI>();

    private AudioSource fuenteMusicaMenu;
    private AudioSource fuenteSfxMenu;
    private AudioClip temaMenuProcedural;
    private AudioClip sfxHoverProcedural;
    private AudioClip sfxClickProcedural;

    // Estado del video de intro inicial antes del menú
    private GameObject overlayIntroVideo;
    private CanvasGroup canvasGroupIntroVideo;
    private VideoPlayer videoIntroPlayer;
    private AudioSource fuenteAudioIntroVideo;
    private RenderTexture introRenderTexture;
    private bool reproduciendoIntroVideo;
    private bool cerrandoIntroVideo;
    private float tiempoInicioIntroVideo;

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
    private bool usaFondoVisual2D;

    private void Awake()
    {
        instanciaActiva = this;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        menuCanvas = GetComponent<Canvas>();
        if (menuCanvas == null)
        {
            Debug.LogError("MenuManager debe estar en el mismo objeto que el Canvas.");
            enabled = false;
            return;
        }

        usaFondoVisual2D = imagenFondoMenu != null || videoFondoOpcional != null;

        ConfigurarCanvasScaler();
        CrearFondoVisual();
        PrepararMenuPrincipal();
        CrearPanelHistoria();

        if (videoIntroInicial != null)
        {
            IniciarVideoIntroAntesDelMenu();
        }
        else
        {
            IniciarAudioAmbiental();
        }
    }

    private void Start()
    {
        if (usaFondoVisual2D)
        {
            OcultarDioramaProvisional();
            movimientoCamaraActivo = false;
        }
        else
        {
            PrepararDiorama();
        }
    }

    private void Update()
    {
        if (reproduciendoIntroVideo)
        {
            VerificarSaltarIntroVideo();
            return;
        }

        AnimarFondoKenBurns();
        AnimarParticulasUI();
    }

    private void OnDestroy()
    {
        if (instanciaActiva == this) instanciaActiva = null;
        if (materialSueloInstancia != null) Destroy(materialSueloInstancia);
        if (texturaVignette != null) Destroy(texturaVignette);
        if (texturaParticulaSuave != null) Destroy(texturaParticulaSuave);
        if (temaMenuProcedural != null) Destroy(temaMenuProcedural);
        if (sfxHoverProcedural != null) Destroy(sfxHoverProcedural);
        if (sfxClickProcedural != null) Destroy(sfxClickProcedural);
        if (videoRenderTexture != null)
        {
            videoRenderTexture.Release();
            Destroy(videoRenderTexture);
        }
        if (introRenderTexture != null)
        {
            introRenderTexture.Release();
            Destroy(introRenderTexture);
        }
    }

    private void IniciarVideoIntroAntesDelMenu()
    {
        reproduciendoIntroVideo = true;
        cerrandoIntroVideo = false;
        tiempoInicioIntroVideo = Time.unscaledTime;

        if (contenedorMenuPrincipal != null)
            contenedorMenuPrincipal.SetActive(false);

        overlayIntroVideo = new GameObject("Overlay_VideoIntro", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        overlayIntroVideo.transform.SetParent(menuCanvas.transform, false);
        overlayIntroVideo.transform.SetAsLastSibling();

        RectTransform ovRect = overlayIntroVideo.GetComponent<RectTransform>();
        ovRect.anchorMin = Vector2.zero;
        ovRect.anchorMax = Vector2.one;
        ovRect.offsetMin = Vector2.zero;
        ovRect.offsetMax = Vector2.zero;

        Image fondoNegro = overlayIntroVideo.GetComponent<Image>();
        fondoNegro.color = Color.black;
        fondoNegro.raycastTarget = true;

        canvasGroupIntroVideo = overlayIntroVideo.GetComponent<CanvasGroup>();
        canvasGroupIntroVideo.alpha = 1f;
        canvasGroupIntroVideo.blocksRaycasts = true;

        // RawImage a pantalla completa conservando proporción del video
        GameObject vidObj = new GameObject("VideoIntro_RawImage", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
        vidObj.transform.SetParent(overlayIntroVideo.transform, false);
        RectTransform vidRect = vidObj.GetComponent<RectTransform>();
        vidRect.anchorMin = Vector2.zero;
        vidRect.anchorMax = Vector2.one;
        vidRect.offsetMin = Vector2.zero;
        vidRect.offsetMax = Vector2.zero;

        int anchoVid = videoIntroInicial.width > 0 ? (int)videoIntroInicial.width : 1920;
        int altoVid = videoIntroInicial.height > 0 ? (int)videoIntroInicial.height : 1080;
        introRenderTexture = new RenderTexture(anchoVid, altoVid, 0);

        RawImage rawVid = vidObj.GetComponent<RawImage>();
        rawVid.texture = introRenderTexture;
        rawVid.color = Color.white;
        rawVid.raycastTarget = false;

        AspectRatioFitter fitter = vidObj.GetComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = altoVid > 0 ? (float)anchoVid / altoVid : (16f / 9f);

        fuenteAudioIntroVideo = overlayIntroVideo.AddComponent<AudioSource>();
        fuenteAudioIntroVideo.playOnAwake = false;
        fuenteAudioIntroVideo.loop = false;
        fuenteAudioIntroVideo.spatialBlend = 0f;
        fuenteAudioIntroVideo.volume = 0.85f;

        videoIntroPlayer = overlayIntroVideo.AddComponent<VideoPlayer>();
        videoIntroPlayer.playOnAwake = false;
        videoIntroPlayer.isLooping = false;
        videoIntroPlayer.clip = videoIntroInicial;
        videoIntroPlayer.renderMode = VideoRenderMode.RenderTexture;
        videoIntroPlayer.targetTexture = introRenderTexture;
        videoIntroPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
        videoIntroPlayer.EnableAudioTrack(0, true);
        videoIntroPlayer.SetTargetAudioSource(0, fuenteAudioIntroVideo);
        videoIntroPlayer.loopPointReached += AlTerminarVideoIntro;
        videoIntroPlayer.Play();

        if (permitirSaltarIntro)
        {
            TMP_Text avisoSaltar = CrearTexto(
                "AvisoSaltarIntroVideo",
                overlayIntroVideo.transform,
                new Vector2(1f, 0f),
                new Vector2(-240f, 44f),
                new Vector2(440f, 46f),
                20f,
                false);
            avisoSaltar.text = "Presiona Espacio o Clic para saltar";
            avisoSaltar.alignment = TextAlignmentOptions.Right;
            avisoSaltar.color = new Color(0.95f, 0.90f, 0.72f, 0.78f);
        }
    }

    private void VerificarSaltarIntroVideo()
    {
        if (!permitirSaltarIntro || cerrandoIntroVideo) return;
        if (Time.unscaledTime - tiempoInicioIntroVideo < 0.35f) return;

        bool saltar = false;
        Keyboard kb = Keyboard.current;
        if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
        {
            saltar = true;
        }

        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
        {
            saltar = true;
        }

        if (saltar)
        {
            StartCoroutine(FinalizarVideoIntroSuave());
        }
    }

    private void AlTerminarVideoIntro(VideoPlayer source)
    {
        if (!cerrandoIntroVideo)
        {
            StartCoroutine(FinalizarVideoIntroSuave());
        }
    }

    private IEnumerator FinalizarVideoIntroSuave()
    {
        cerrandoIntroVideo = true;

        // Revela el menú principal detrás del fade y arranca la música del menú suavemente.
        if (contenedorMenuPrincipal != null)
            contenedorMenuPrincipal.SetActive(true);

        IniciarAudioAmbiental();

        float dur = Mathf.Max(0.15f, duracionFadeSalidaIntro);
        float volInicialVideo = fuenteAudioIntroVideo != null ? fuenteAudioIntroVideo.volume : 0f;
        float t = 0f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float pct = Mathf.Clamp01(t / dur);
            if (canvasGroupIntroVideo != null) canvasGroupIntroVideo.alpha = 1f - pct;
            if (fuenteAudioIntroVideo != null) fuenteAudioIntroVideo.volume = Mathf.Lerp(volInicialVideo, 0f, pct);
            yield return null;
        }

        if (videoIntroPlayer != null)
        {
            videoIntroPlayer.loopPointReached -= AlTerminarVideoIntro;
            videoIntroPlayer.Stop();
        }

        if (overlayIntroVideo != null)
        {
            Destroy(overlayIntroVideo);
            overlayIntroVideo = null;
        }

        reproduciendoIntroVideo = false;
        cerrandoIntroVideo = false;
    }

    public static void ReproducirSonidoHover()
    {
        if (instanciaActiva == null || instanciaActiva.fuenteSfxMenu == null || instanciaActiva.sfxHoverProcedural == null)
            return;
        instanciaActiva.fuenteSfxMenu.pitch = Random.Range(0.97f, 1.04f);
        instanciaActiva.fuenteSfxMenu.PlayOneShot(instanciaActiva.sfxHoverProcedural, instanciaActiva.volumenSfxUI * 0.55f);
    }

    public static void ReproducirSonidoClick()
    {
        if (instanciaActiva == null || instanciaActiva.fuenteSfxMenu == null || instanciaActiva.sfxClickProcedural == null)
            return;
        instanciaActiva.fuenteSfxMenu.pitch = 1f;
        instanciaActiva.fuenteSfxMenu.PlayOneShot(instanciaActiva.sfxClickProcedural, instanciaActiva.volumenSfxUI);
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

        if (contenedorMenuPrincipal != null)
            contenedorMenuPrincipal.SetActive(false);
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

    private void ConfigurarCanvasScaler()
    {
        CanvasScaler scaler = GetComponent<CanvasScaler>();
        if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
    }

    private void CrearFondoVisual()
    {
        if (!usaFondoVisual2D)
            return;

        // Contenedor de fondo que recorta limpiamente el zoom Ken Burns.
        GameObject fondoContenedor = new GameObject("FondoMenu_Contenedor", typeof(RectTransform), typeof(RectMask2D));
        fondoContenedor.transform.SetParent(menuCanvas.transform, false);
        fondoContenedor.transform.SetAsFirstSibling();

        RectTransform contRect = fondoContenedor.GetComponent<RectTransform>();
        contRect.anchorMin = Vector2.zero;
        contRect.anchorMax = Vector2.one;
        contRect.offsetMin = Vector2.zero;
        contRect.offsetMax = Vector2.zero;

        // Imagen o Video a pantalla completa conservando proporción 16:9.
        GameObject fondoObj = new GameObject("FondoMenu_Visual", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
        fondoObj.transform.SetParent(fondoContenedor.transform, false);

        fondoAnimadoRect = fondoObj.GetComponent<RectTransform>();
        fondoAnimadoRect.anchorMin = Vector2.zero;
        fondoAnimadoRect.anchorMax = Vector2.one;
        fondoAnimadoRect.offsetMin = Vector2.zero;
        fondoAnimadoRect.offsetMax = Vector2.zero;

        fondoRawImage = fondoObj.GetComponent<RawImage>();
        fondoRawImage.raycastTarget = false;
        fondoRawImage.color = Color.white;

        AspectRatioFitter fitter = fondoObj.GetComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = 16f / 9f;

        if (videoFondoOpcional != null)
        {
            videoRenderTexture = new RenderTexture(1920, 1080, 0);
            videoPlayer = fondoObj.AddComponent<VideoPlayer>();
            videoPlayer.playOnAwake = true;
            videoPlayer.isLooping = true;
            videoPlayer.clip = videoFondoOpcional;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            videoPlayer.targetTexture = videoRenderTexture;
            videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
            fondoRawImage.texture = videoRenderTexture;
            videoPlayer.Play();
        }
        else if (imagenFondoMenu != null)
        {
            fondoRawImage.texture = imagenFondoMenu;
            if (imagenFondoMenu.height > 0)
            {
                fitter.aspectRatio = (float)imagenFondoMenu.width / imagenFondoMenu.height;
            }
        }

        // Degradado atmosférico: oscurece suavemente el lado izquierdo/centro para lectura nítida
        // y deja brillar a Elowen y la torre a la derecha.
        texturaVignette = CrearTexturaVignette();
        GameObject vignetteObj = new GameObject("FondoMenu_Vignette", typeof(RectTransform), typeof(RawImage));
        vignetteObj.transform.SetParent(fondoContenedor.transform, false);
        RectTransform vigRect = vignetteObj.GetComponent<RectTransform>();
        vigRect.anchorMin = Vector2.zero;
        vigRect.anchorMax = Vector2.one;
        vigRect.offsetMin = Vector2.zero;
        vigRect.offsetMax = Vector2.zero;

        RawImage vigImg = vignetteObj.GetComponent<RawImage>();
        vigImg.texture = texturaVignette;
        vigImg.color = Color.white;
        vigImg.raycastTarget = false;

        if (mostrarParticulasUI)
        {
            CrearParticulasMagicasUI(fondoContenedor.transform);
        }
    }

    private void AnimarFondoKenBurns()
    {
        if (!animarZoomFondo || fondoAnimadoRect == null)
            return;

        float t = Time.unscaledTime;
        float escala = 1.055f + Mathf.Sin(t * 0.28f) * 0.032f;
        fondoAnimadoRect.localScale = new Vector3(escala, escala, 1f);
        fondoAnimadoRect.anchoredPosition = new Vector2(
            Mathf.Sin(t * 0.19f) * 14f,
            Mathf.Cos(t * 0.15f) * 8f);
    }

    private void CrearParticulasMagicasUI(Transform padre)
    {
        texturaParticulaSuave = CrearTexturaCirculoSuave();
        Sprite spriteParticula = Sprite.Create(
            texturaParticulaSuave,
            new Rect(0, 0, texturaParticulaSuave.width, texturaParticulaSuave.height),
            new Vector2(0.5f, 0.5f));

        GameObject capa = new GameObject("ParticulasMagicasUI", typeof(RectTransform));
        capa.transform.SetParent(padre, false);
        RectTransform capaRect = capa.GetComponent<RectTransform>();
        capaRect.anchorMin = Vector2.zero;
        capaRect.anchorMax = Vector2.one;
        capaRect.offsetMin = Vector2.zero;
        capaRect.offsetMax = Vector2.zero;

        particulasUI.Clear();
        for (int i = 0; i < 28; i++)
        {
            GameObject mota = new GameObject("Mota_" + i, typeof(RectTransform), typeof(Image));
            mota.transform.SetParent(capa.transform, false);

            RectTransform r = mota.GetComponent<RectTransform>();
            r.anchorMin = new Vector2(0.5f, 0.5f);
            r.anchorMax = new Vector2(0.5f, 0.5f);
            float tam = Random.Range(7f, 18f);
            r.sizeDelta = new Vector2(tam, tam);

            Vector2 pos = new Vector2(Random.Range(-920f, 920f), Random.Range(-520f, 520f));
            r.anchoredPosition = pos;

            Image img = mota.GetComponent<Image>();
            img.sprite = spriteParticula;
            img.raycastTarget = false;
            bool esDorada = i % 2 == 0;
            Color col = esDorada
                ? new Color(1f, 0.90f, 0.52f, 0.7f)
                : new Color(0.45f, 0.92f, 1f, 0.65f);
            img.color = col;

            particulasUI.Add(new ParticulaUI
            {
                rect = r,
                imagen = img,
                posBase = pos,
                velocidadY = Random.Range(14f, 34f),
                amplitudX = Random.Range(12f, 32f),
                frecuencia = Random.Range(0.45f, 1.15f),
                fase = Random.Range(0f, Mathf.PI * 2f),
                alphaMax = Random.Range(0.35f, 0.85f)
            });
        }
    }

    private void AnimarParticulasUI()
    {
        if (particulasUI.Count == 0)
            return;

        float dt = Time.unscaledDeltaTime;
        float t = Time.unscaledTime;

        for (int i = 0; i < particulasUI.Count; i++)
        {
            ParticulaUI p = particulasUI[i];
            if (p.rect == null || p.imagen == null) continue;

            p.posBase.y += p.velocidadY * dt;
            if (p.posBase.y > 560f)
            {
                p.posBase.y = -560f;
                p.posBase.x = Random.Range(-920f, 920f);
            }

            float x = p.posBase.x + Mathf.Sin(t * p.frecuencia + p.fase) * p.amplitudX;
            p.rect.anchoredPosition = new Vector2(x, p.posBase.y);

            float parpadeo = 0.45f + 0.55f * Mathf.Sin(t * (p.frecuencia * 1.7f) + p.fase);
            Color c = p.imagen.color;
            c.a = p.alphaMax * parpadeo;
            p.imagen.color = c;

            particulasUI[i] = p;
        }
    }

    private static Texture2D CrearTexturaVignette()
    {
        const int w = 256;
        const int h = 144;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] pix = new Color[w * h];

        Color tonoOscuro = new Color(0.02f, 0.06f, 0.08f, 1f);
        for (int y = 0; y < h; y++)
        {
            float v = (float)y / (h - 1);
            float bordeVertical = Mathf.Pow(Mathf.Abs(v - 0.5f) * 2f, 2.2f) * 0.35f;
            for (int x = 0; x < w; x++)
            {
                float u = (float)x / (w - 1);
                // Sombra suave en el lado izquierdo/centro donde van título y botones; transparente hacia Elowen.
                float sombraIzq = Mathf.Clamp01(1f - Mathf.SmoothStep(0.28f, 0.78f, u)) * 0.62f;
                float alpha = Mathf.Clamp01(sombraIzq + bordeVertical);
                pix[y * w + x] = new Color(tonoOscuro.r, tonoOscuro.g, tonoOscuro.b, alpha);
            }
        }

        tex.SetPixels(pix);
        tex.Apply();
        return tex;
    }

    private static Texture2D CrearTexturaCirculoSuave()
    {
        const int tam = 64;
        Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] pix = new Color[tam * tam];
        float mitad = (tam - 1) * 0.5f;

        for (int y = 0; y < tam; y++)
        {
            for (int x = 0; x < tam; x++)
            {
                float dx = (x - mitad) / mitad;
                float dy = (y - mitad) / mitad;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Pow(Mathf.Clamp01(1f - dist), 2.2f);
                pix[y * tam + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pix);
        tex.Apply();
        return tex;
    }

    private void OcultarDioramaProvisional()
    {
        string[] objetosOcultar = { "Suelo_Bosque_Menu", "Plane", "Cylinder", "Cube" };
        foreach (string nombre in objetosOcultar)
        {
            DesactivarObjetoDePrueba(nombre);
        }

        camaraMenu = Camera.main;
        if (camaraMenu != null)
        {
            camaraMenu.clearFlags = CameraClearFlags.SolidColor;
            camaraMenu.backgroundColor = new Color(0.02f, 0.05f, 0.07f, 1f);
        }
    }

    private void PrepararDiorama()
    {
        GameObject suelo = GameObject.Find("Suelo_Bosque_Menu");
        if (suelo == null) suelo = GameObject.Find("Plane");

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
        }

        DesactivarObjetoDePrueba("Cylinder");
        DesactivarObjetoDePrueba("Cube");

        GameObject raizDiorama = new GameObject("DioramaMenu_Runtime");
        InstanciarPrefab(arbolAntiguoPrefab, "Arbol_Antiguo_Izquierdo", new Vector3(-5f, 0f, 6f), new Vector3(3.6f, 3.6f, 3.6f), 18f, raizDiorama.transform);
        InstanciarPrefab(arbolAntiguoPrefab, "Arbol_Antiguo_Derecho", new Vector3(5f, 0f, 7f), new Vector3(3.6f, 3.6f, 3.6f), -18f, raizDiorama.transform);

        Transform torre = InstanciarPrefab(torreAntiguaPrefab, "Torre_Antigua_Fondo", new Vector3(0f, 0f, 13f), new Vector3(10f, 10f, 10f), 0f, raizDiorama.transform);
        if (torre != null) torre.rotation = Quaternion.Euler(-90f, 0f, -140f);

        Transform pedestal = InstanciarPrefab(pedestalRunicoPrefab, "Pedestal_Runico_Menu", new Vector3(0f, 0f, 4f), new Vector3(1.5f, 1.5f, 1.5f), 0f, raizDiorama.transform);
        InstanciarPrefab(rocaMusgoPrefab, "Roca_Musgo_Izquierda", new Vector3(-2.6f, 0f, 2.8f), new Vector3(2f, 2f, 2f), 25f, raizDiorama.transform);
        InstanciarPrefab(rocaMusgoPrefab, "Roca_Musgo_Derecha", new Vector3(2.6f, 0f, 3.4f), new Vector3(2f, 2f, 2f), -20f, raizDiorama.transform);
        InstanciarPrefab(hongosAzulesPrefab, "Hongos_Azules_Izquierda", new Vector3(-1.9f, 0f, 4.9f), new Vector3(1.6f, 1.6f, 1.6f), 15f, raizDiorama.transform);
        InstanciarPrefab(hongosAzulesPrefab, "Hongos_Azules_Derecha", new Vector3(1.9f, 0f, 4.7f), new Vector3(1.6f, 1.6f, 1.6f), -15f, raizDiorama.transform);

        puntoMirada = pedestal != null ? pedestal.position + Vector3.up * 1.2f : new Vector3(0f, 1.2f, 4f);
        camaraMenu = Camera.main;
        if (camaraMenu != null)
        {
            posicionCamaraInicial = camaraMenu.transform.position;
            camaraMenu.transform.LookAt(puntoMirada);
        }

        ConfigurarIluminacionDiorama();
        CrearLuzDelPedestal();
    }

    private void DesactivarObjetoDePrueba(string nombre)
    {
        GameObject objeto = GameObject.Find(nombre);
        if (objeto != null) objeto.SetActive(false);
    }

    private Transform InstanciarPrefab(GameObject prefab, string nombre, Vector3 posicion, Vector3 escala, float giroY, Transform padre)
    {
        if (prefab == null) return null;
        Vector3 rotacionPrefab = prefab.transform.eulerAngles;
        Quaternion rotacion = Quaternion.Euler(rotacionPrefab.x, giroY, rotacionPrefab.z);
        GameObject instancia = Instantiate(prefab, posicion, rotacion, padre);
        instancia.name = nombre;
        instancia.transform.localScale = escala;
        foreach (Collider col in instancia.GetComponentsInChildren<Collider>(true)) col.enabled = false;
        return instancia.transform;
    }

    private void ConfigurarIluminacionDiorama()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.025f, 0.055f, 0.04f, 1f);
        RenderSettings.fogDensity = 0.018f;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.11f, 0.16f, 0.12f, 1f);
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

    private void PrepararMenuPrincipal()
    {
        // Si hay ilustración 2D, alineamos la UI elegantemente hacia la izquierda-centro para lucir a Elowen a la derecha.
        float offsetX = usaFondoVisual2D ? -330f : 0f;

        contenedorMenuPrincipal = new GameObject("UI_MenuPrincipal_Grupo", typeof(RectTransform));
        contenedorMenuPrincipal.transform.SetParent(menuCanvas.transform, false);
        RectTransform grupoRect = contenedorMenuPrincipal.GetComponent<RectTransform>();
        grupoRect.anchorMin = Vector2.zero;
        grupoRect.anchorMax = Vector2.one;
        grupoRect.offsetMin = Vector2.zero;
        grupoRect.offsetMax = Vector2.zero;

        // 1. Título principal elegante en dorado cálido
        GameObject titleObject = GameObject.Find("Elowen, la Coleccionista de Hechizos");
        if (titleObject != null)
        {
            titleObject.transform.SetParent(contenedorMenuPrincipal.transform, false);
            RectTransform tRect = titleObject.GetComponent<RectTransform>();
            if (tRect != null)
            {
                tRect.anchorMin = new Vector2(0.5f, 0.5f);
                tRect.anchorMax = new Vector2(0.5f, 0.5f);
                tRect.anchoredPosition = new Vector2(offsetX, 200f);
                tRect.sizeDelta = new Vector2(880f, 150f);
            }

            titleText = titleObject.GetComponent<TMP_Text>();
            if (titleText != null)
            {
                titleText.text = "Elowen\n<size=56%>la Coleccionista de Hechizos</size>";
                titleText.fontSize = 72f;
                titleText.fontSizeMin = 36f;
                titleText.fontSizeMax = 78f;
                titleText.enableAutoSizing = true;
                titleText.textWrappingMode = TextWrappingModes.Normal;
                titleText.alignment = TextAlignmentOptions.Center;
                titleText.fontStyle = FontStyles.Bold;
                titleText.color = new Color(0.98f, 0.90f, 0.64f, 1f);
                titleText.raycastTarget = false;
                AgregarSombra(titleText, new Color(0.01f, 0.03f, 0.04f, 0.95f), new Vector2(3f, -3f));
            }
        }

        // 2. Línea ornamental dorada con gema central debajo del título
        CrearSeparadorDorado(contenedorMenuPrincipal.transform, new Vector2(offsetX, 108f), 460f);

        // 3. Subtítulo atmosférico
        subtitleText = CrearTexto(
            "SubtituloMenu",
            contenedorMenuPrincipal.transform,
            new Vector2(0.5f, 0.5f),
            new Vector2(offsetX, 62f),
            new Vector2(780f, 64f),
            24f,
            false);
        subtitleText.text = "Una travesía entre magia, bosque y antiguos secretos";
        subtitleText.fontStyle = FontStyles.Italic;
        subtitleText.color = new Color(0.84f, 0.93f, 0.90f, 0.95f);

        // 4. Botón Jugar (reutilizando BotonJugar si existe en la escena)
        GameObject playObject = GameObject.Find("BotonJugar");
        if (playObject != null)
        {
            playObject.transform.SetParent(contenedorMenuPrincipal.transform, false);
            RectTransform pRect = playObject.GetComponent<RectTransform>();
            if (pRect != null)
            {
                pRect.anchorMin = new Vector2(0.5f, 0.5f);
                pRect.anchorMax = new Vector2(0.5f, 0.5f);
                pRect.anchoredPosition = new Vector2(offsetX, -68f);
                pRect.sizeDelta = new Vector2(360f, 76f);
            }

            playButton = playObject.GetComponent<Button>();
            if (playButton != null)
            {
                EstilizarBoton(playButton, true);

                TMP_Text playLabel = playButton.GetComponentInChildren<TMP_Text>(true);
                if (playLabel != null)
                {
                    playLabel.text = "JUGAR";
                    playLabel.fontSize = 28f;
                    playLabel.characterSpacing = 5f;
                    playLabel.fontStyle = FontStyles.Bold;
                    playLabel.color = new Color(0.98f, 0.93f, 0.74f, 1f);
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
            }
        }
        else
        {
            playButton = CrearBoton(
                contenedorMenuPrincipal.transform,
                "BotonJugar",
                "JUGAR",
                new Vector2(0.5f, 0.5f),
                new Vector2(offsetX, -68f),
                new Vector2(360f, 76f),
                Jugar,
                true);
        }

        // 5. Botón Salir
        quitButton = CrearBoton(
            contenedorMenuPrincipal.transform,
            "BotonSalirMenu",
            "SALIR",
            new Vector2(0.5f, 0.5f),
            new Vector2(offsetX, -166f),
            new Vector2(360f, 70f),
            Salir,
            false);
    }

    private void CrearSeparadorDorado(Transform padre, Vector2 posicion, float ancho)
    {
        GameObject lineaObj = new GameObject("SeparadorDorado", typeof(RectTransform), typeof(Image));
        lineaObj.transform.SetParent(padre, false);
        RectTransform lRect = lineaObj.GetComponent<RectTransform>();
        lRect.anchorMin = new Vector2(0.5f, 0.5f);
        lRect.anchorMax = new Vector2(0.5f, 0.5f);
        lRect.anchoredPosition = posicion;
        lRect.sizeDelta = new Vector2(ancho, 2.5f);

        Image lImg = lineaObj.GetComponent<Image>();
        lImg.color = new Color(0.92f, 0.78f, 0.42f, 0.75f);
        lImg.raycastTarget = false;

        GameObject romboObj = new GameObject("GemaSeparador", typeof(RectTransform), typeof(Image));
        romboObj.transform.SetParent(lineaObj.transform, false);
        RectTransform rRect = romboObj.GetComponent<RectTransform>();
        rRect.anchorMin = new Vector2(0.5f, 0.5f);
        rRect.anchorMax = new Vector2(0.5f, 0.5f);
        rRect.anchoredPosition = Vector2.zero;
        rRect.sizeDelta = new Vector2(12f, 12f);
        rRect.localRotation = Quaternion.Euler(0f, 0f, 45f);

        Image rImg = romboObj.GetComponent<Image>();
        rImg.color = new Color(0.55f, 0.94f, 1f, 0.95f);
        rImg.raycastTarget = false;
    }

    private void IniciarAudioAmbiental()
    {
        fuenteMusicaMenu = GetComponent<AudioSource>();
        if (fuenteMusicaMenu == null) fuenteMusicaMenu = gameObject.AddComponent<AudioSource>();

        fuenteMusicaMenu.loop = true;
        fuenteMusicaMenu.playOnAwake = false;
        fuenteMusicaMenu.spatialBlend = 0f;
        fuenteMusicaMenu.volume = 0f;

        fuenteSfxMenu = gameObject.AddComponent<AudioSource>();
        fuenteSfxMenu.loop = false;
        fuenteSfxMenu.playOnAwake = false;
        fuenteSfxMenu.spatialBlend = 0f;

        sfxHoverProcedural = GenerarSfxHover();
        sfxClickProcedural = GenerarSfxClick();

        AudioClip clipMusica = null;
        if (menuAmbient != null && !usarTemaMusicalProcedural)
        {
            clipMusica = menuAmbient;
        }
        else if (usarTemaMusicalProcedural || menuAmbient == null)
        {
            temaMenuProcedural = GenerarTemaElficoMenu();
            clipMusica = temaMenuProcedural;
        }
        else
        {
            clipMusica = menuAmbient;
        }

        if (clipMusica != null)
        {
            fuenteMusicaMenu.clip = clipMusica;
            fuenteMusicaMenu.Play();
            StartCoroutine(FadeInMusicaMenu(1.8f));
        }
    }

    private IEnumerator FadeInMusicaMenu(float duracion)
    {
        float t = 0f;
        while (t < duracion && fuenteMusicaMenu != null)
        {
            t += Time.unscaledDeltaTime;
            fuenteMusicaMenu.volume = Mathf.Lerp(0f, ambientVolume, Mathf.Clamp01(t / duracion));
            yield return null;
        }
        if (fuenteMusicaMenu != null) fuenteMusicaMenu.volume = ambientVolume;
    }

    // Genera un tema de aventura fantástica celta de 16s en bucle (flauta de madera/ocarina + laúd punteado + percusión suave en Re menor).
    private static AudioClip GenerarTemaElficoMenu()
    {
        const int sr = 44100;
        const float duracion = 16.0f;
        int totalMuestras = Mathf.RoundToInt(sr * duracion);
        float[] datos = new float[totalMuestras];

        // Progresión aventurera en Re menor / dórico (4 compases de 4s = 16s, pulso 120 BPM = 0.5s por negra)
        // Bajo de laúd punteado (8 corcheas de 0.5s por compás)
        float[][] bajoLaud =
        {
            new[] { 146.83f, 220.00f, 293.66f, 220.00f, 146.83f, 220.00f, 261.63f, 220.00f }, // Dm
            new[] { 130.81f, 196.00f, 261.63f, 196.00f, 130.81f, 196.00f, 246.94f, 196.00f }, // C
            new[] { 116.54f, 174.61f, 233.08f, 174.61f, 116.54f, 174.61f, 220.00f, 174.61f }, // Bb
            new[] { 110.00f, 164.81f, 220.00f, 277.18f, 220.00f, 164.81f, 138.59f, 110.00f }  // A7
        };

        // Melodía lírica de flauta de madera / ocarina (16 pasos de 1.0s; 0 = silencio/respiro)
        float[] melodiaFlauta =
        {
            587.33f, 659.25f, 698.46f, 587.33f, // D5, E5, F5, D5
            523.25f, 587.33f, 659.25f, 523.25f, // C5, D5, E5, C5
            466.16f, 523.25f, 587.33f, 698.46f, // Bb4, C5, D5, F5
            659.25f, 554.37f, 440.00f, 554.37f  // E5, C#5, A4, C#5
        };

        System.Random rng = new System.Random(909);
        float lpAire = 0f;
        float hpShakerPrev = 0f;

        for (int i = 0; i < totalMuestras; i++)
        {
            float t = (float)i / sr;
            int compas = Mathf.Clamp((int)(t / 4.0f), 0, 3);
            float tCompas = t - compas * 4.0f;

            // 1. Laúd / cuerdas punteadas con ritmo aventurero (cada 0.5s)
            float laud = 0f;
            int pasoLaud = Mathf.Clamp((int)(tCompas / 0.5f), 0, 7);
            for (int k = Mathf.Max(0, pasoLaud - 1); k <= pasoLaud; k++)
            {
                float tl = tCompas - k * 0.5f;
                if (tl < 0f) continue;
                float fl = bajoLaud[compas][k];
                float envL = Mathf.Min(1f, tl / 0.006f) * Mathf.Exp(-tl * 5.2f);
                // Timbre de cuerda pulsada (armónicos impares + ataque brillante)
                float cuerda = Mathf.Sin(2f * Mathf.PI * fl * tl) * 0.65f
                             + Mathf.Sin(2f * Mathf.PI * fl * 2f * tl) * 0.30f * Mathf.Exp(-tl * 8f)
                             + Mathf.Sin(2f * Mathf.PI * fl * 3f * tl) * 0.14f * Mathf.Exp(-tl * 12f);
                laud += cuerda * envL * (k % 2 == 0 ? 0.24f : 0.16f);
            }

            // 2. Melodía expresiva de flauta celta / ocarina con vibrato y aire suave (pasos de 1.0s)
            int pasoMel = Mathf.Clamp((int)t, 0, 15);
            float tm = t - pasoMel;
            float fMel = melodiaFlauta[pasoMel];
            float vibrato = 1f + 0.0065f * Mathf.Sin(2f * Mathf.PI * 5.4f * tm) * Mathf.Clamp01(tm / 0.25f);
            float envFlauta = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tm / 0.10f))
                            * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((0.96f - tm) / 0.18f));

            float ruido = (float)(rng.NextDouble() * 2.0 - 1.0);
            lpAire += 0.14f * (ruido - lpAire);

            float flauta = (Mathf.Sin(2f * Mathf.PI * fMel * vibrato * tm) * 0.72f
                          + Mathf.Sin(2f * Mathf.PI * fMel * 2f * vibrato * tm) * 0.12f
                          + lpAire * 0.09f) * envFlauta * 0.22f;

            // 3. Percusión folclórica suave: tambor bodhrán en tiempos 1 y 3 + shaker ligero en contratiempos
            float tPulso = t % 1.0f;
            float envTambor = Mathf.Exp(-tPulso * 16f);
            float freqTambor = Mathf.Lerp(92f, 52f, Mathf.Clamp01(tPulso / 0.12f));
            float tambor = Mathf.Sin(2f * Mathf.PI * freqTambor * tPulso) * envTambor * 0.24f;

            float tContra = (t + 0.5f) % 1.0f;
            float hpNoise = ruido - hpShakerPrev * 0.88f;
            hpShakerPrev = ruido;
            float shaker = hpNoise * Mathf.Exp(-tContra * 38f) * 0.055f;

            datos[i] = Mathf.Clamp((laud + flauta + tambor + shaker) * 0.85f, -1f, 1f);
        }

        // Crossfade suave en los extremos para bucle continuo sin cortes
        int fade = sr / 10;
        for (int i = 0; i < fade; i++)
        {
            float factor = (float)i / fade;
            int fin = totalMuestras - fade + i;
            datos[i] = Mathf.Lerp(datos[fin], datos[i], factor);
        }

        AudioClip clip = AudioClip.Create("BGM_Menu_AventuraCelta_Proc", totalMuestras, 1, sr, false);
        clip.SetData(datos, 0);
        return clip;
    }

    private static AudioClip GenerarSfxHover()
    {
        const int sr = 44100;
        int n = Mathf.RoundToInt(sr * 0.14f);
        float[] d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / sr;
            float env = Mathf.Min(1f, t / 0.008f) * Mathf.Exp(-t * 26f);
            d[i] = (Mathf.Sin(2f * Mathf.PI * 1174.66f * t) * 0.55f + Mathf.Sin(2f * Mathf.PI * 1760f * t) * 0.25f) * env * 0.55f;
        }
        AudioClip clip = AudioClip.Create("SFX_Menu_Hover", n, 1, sr, false);
        clip.SetData(d, 0);
        return clip;
    }

    private static AudioClip GenerarSfxClick()
    {
        const int sr = 44100;
        int n = Mathf.RoundToInt(sr * 0.38f);
        float[] d = new float[n];
        float[] freqs = { 523.25f, 659.25f, 783.99f, 1046.50f };
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / sr;
            float suma = 0f;
            for (int k = 0; k < freqs.Length; k++)
            {
                float tk = t - k * 0.022f;
                if (tk < 0f) continue;
                float env = Mathf.Min(1f, tk / 0.01f) * Mathf.Exp(-tk * 9.5f);
                suma += Mathf.Sin(2f * Mathf.PI * freqs[k] * tk) * env * 0.26f;
            }
            d[i] = Mathf.Clamp(suma, -1f, 1f);
        }
        AudioClip clip = AudioClip.Create("SFX_Menu_Click", n, 1, sr, false);
        clip.SetData(d, 0);
        return clip;
    }

    private void CrearPanelHistoria()
    {
        if (menuCanvas == null) return;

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

        // Fondo oscuro translúcido que deja entrever la ilustración detrás.
        Image panelImage = storyPanel.GetComponent<Image>();
        panelImage.color = new Color(0.015f, 0.04f, 0.055f, 0.80f);
        panelImage.raycastTarget = true;

        storyCanvasGroup = storyPanel.GetComponent<CanvasGroup>();
        storyCanvasGroup.alpha = 0f;
        storyCanvasGroup.interactable = false;
        storyCanvasGroup.blocksRaycasts = true;

        // Tarjeta central estilizada con borde dorado.
        GameObject tarjeta = new GameObject("TarjetaHistoria", typeof(RectTransform), typeof(Image), typeof(Outline));
        tarjeta.transform.SetParent(storyPanel.transform, false);
        RectTransform tarjRect = tarjeta.GetComponent<RectTransform>();
        tarjRect.anchorMin = new Vector2(0.5f, 0.5f);
        tarjRect.anchorMax = new Vector2(0.5f, 0.5f);
        tarjRect.anchoredPosition = new Vector2(0f, 20f);
        tarjRect.sizeDelta = new Vector2(1260f, 540f);

        Image tarjImg = tarjeta.GetComponent<Image>();
        tarjImg.color = new Color(0.03f, 0.08f, 0.10f, 0.88f);
        tarjImg.raycastTarget = false;

        Outline tarjBorde = tarjeta.GetComponent<Outline>();
        tarjBorde.effectColor = new Color(0.88f, 0.74f, 0.40f, 0.85f);
        tarjBorde.effectDistance = new Vector2(2f, -2f);

        storyHeading = CrearTexto(
            "TituloHistoria",
            tarjeta.transform,
            new Vector2(0.5f, 0.80f),
            Vector2.zero,
            new Vector2(1100f, 90f),
            44f,
            true);

        CrearSeparadorDorado(tarjeta.transform, new Vector2(0f, 95f), 380f);

        storyBody = CrearTexto(
            "TextoHistoria",
            tarjeta.transform,
            new Vector2(0.5f, 0.46f),
            new Vector2(0f, -15f),
            new Vector2(1080f, 280f),
            29f,
            false);
        storyBody.color = new Color(0.92f, 0.94f, 0.90f, 1f);

        Button nextButton = CrearBoton(
            storyPanel.transform,
            "BotonSiguiente",
            "SIGUIENTE",
            new Vector2(0.5f, 0.16f),
            new Vector2(-210f, 0f),
            new Vector2(360f, 74f),
            SiguienteHistoria,
            true);
        nextButtonText = nextButton.GetComponentInChildren<TMP_Text>(true);

        CrearBoton(
            storyPanel.transform,
            "BotonSaltarIntro",
            "SALTAR INTRO",
            new Vector2(0.5f, 0.16f),
            new Vector2(210f, 0f),
            new Vector2(360f, 74f),
            CargarNivel,
            false);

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
        texto.color = new Color(0.96f, 0.89f, 0.65f, 1f);
        if (negrita) texto.fontStyle = FontStyles.Bold;

        AgregarSombra(texto, new Color(0.01f, 0.03f, 0.04f, 0.92f), new Vector2(2f, -2f));
        return texto;
    }

    private Button CrearBoton(
        Transform padre,
        string nombre,
        string etiqueta,
        Vector2 ancla,
        Vector2 posicion,
        Vector2 tamano,
        UnityAction accion,
        bool esPrimario = false)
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
        EstilizarBoton(boton, esPrimario);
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
        texto.fontSize = 25f;
        texto.characterSpacing = 4f;
        texto.fontStyle = FontStyles.Bold;
        texto.color = new Color(0.97f, 0.92f, 0.74f, 1f);
        texto.alignment = TextAlignmentOptions.Center;
        texto.raycastTarget = false;
        AgregarSombra(texto, new Color(0f, 0f, 0f, 0.85f), new Vector2(1.5f, -1.5f));

        return boton;
    }

    private void EstilizarBoton(Button boton, bool esPrimario)
    {
        ColorBlock colores = boton.colors;
        if (esPrimario)
        {
            colores.normalColor = new Color(0.08f, 0.24f, 0.25f, 0.86f);
            colores.highlightedColor = new Color(0.14f, 0.40f, 0.40f, 0.95f);
            colores.pressedColor = new Color(0.05f, 0.16f, 0.18f, 0.95f);
        }
        else
        {
            colores.normalColor = new Color(0.05f, 0.11f, 0.14f, 0.80f);
            colores.highlightedColor = new Color(0.11f, 0.22f, 0.26f, 0.92f);
            colores.pressedColor = new Color(0.03f, 0.08f, 0.10f, 0.92f);
        }

        colores.selectedColor = colores.highlightedColor;
        colores.fadeDuration = 0.15f;
        boton.colors = colores;

        if (boton.targetGraphic != null)
            boton.targetGraphic.color = colores.normalColor;

        // Borde dorado fino estilo fantasía élfica
        Outline borde = boton.GetComponent<Outline>();
        if (borde == null) borde = boton.gameObject.AddComponent<Outline>();
        borde.effectColor = esPrimario
            ? new Color(0.92f, 0.78f, 0.40f, 0.90f)
            : new Color(0.75f, 0.64f, 0.36f, 0.65f);
        borde.effectDistance = new Vector2(2f, -2f);

        MenuButtonVisual visual = boton.GetComponent<MenuButtonVisual>();
        if (visual == null) visual = boton.gameObject.AddComponent<MenuButtonVisual>();
        visual.colorBordeNormal = borde.effectColor;
        visual.colorBordeHover = new Color(1f, 0.92f, 0.58f, 1f);
    }

    private void AgregarSombra(TMP_Text texto, Color color, Vector2 distancia)
    {
        Shadow sombra = texto.GetComponent<Shadow>();
        if (sombra == null) sombra = texto.gameObject.AddComponent<Shadow>();
        sombra.effectColor = color;
        sombra.effectDistance = distancia;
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
            nextButtonText.text = indice == TitulosHistoria.Length - 1 ? "COMENZAR" : "SIGUIENTE";

        yield return Desvanecer(1f, 0.55f);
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
            yield return new WaitForSecondsRealtime(0.022f);
        }

        storyBody.maxVisibleCharacters = cantidadCaracteres;
        isTyping = false;
    }

    private void SiguienteHistoria()
    {
        if (isTyping)
        {
            if (storyCoroutine != null) StopCoroutine(storyCoroutine);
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
