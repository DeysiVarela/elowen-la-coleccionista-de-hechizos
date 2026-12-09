using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerSpells))]
public class CombateElementalJugador : MonoBehaviour
{
    [Header("Disparo")]
    public float cooldownDisparo = 0.42f;
    public Vector3 offsetOrigenDisparo = new Vector3(0.35f, 1.35f, 0.75f);

    [Header("Punta del báculo (opcional, se crea automáticamente si está vacío)")]
    public Light luzPuntaBaculo;
    public ParticleSystem particulasPuntaBaculo;

    private PlayerSpells spells;
    private JugadorSalud salud;
    private float proximoDisparo;
    private SpellType ultimoHechizoVisual = (SpellType)(-1);

    private static Texture2D texHud;
    private static GUIStyle estiloTituloHud;
    private static GUIStyle estiloSlotHud;
    private static GUIStyle estiloVidaHud;

    private static readonly SpellType[] OrdenSelector =
    {
        SpellType.Fire,
        SpellType.Wind,
        SpellType.Ice,
        SpellType.Plants,
        SpellType.Light
    };

    private void Awake()
    {
        spells = GetComponent<PlayerSpells>();
        salud = GetComponent<JugadorSalud>();
        if (salud == null) salud = gameObject.AddComponent<JugadorSalud>();

        if (texHud == null)
        {
            texHud = new Texture2D(1, 1);
            texHud.SetPixel(0, 0, Color.white);
            texHud.Apply();
        }

        AsegurarEfectoPuntaBaculo();
        ActualizarColorBaculo();
    }

    private void Update()
    {
        if (spells == null) return;

        ManejarSelectorRapido();

        if (spells.activeSpell != ultimoHechizoVisual)
        {
            ActualizarColorBaculo();
        }

        ManejarDisparo();
    }

    private void ManejarSelectorRapido()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.digit1Key.wasPressedThisFrame) spells.Select(SpellType.Fire);
            else if (kb.digit2Key.wasPressedThisFrame) spells.Select(SpellType.Wind);
            else if (kb.digit3Key.wasPressedThisFrame) spells.Select(SpellType.Ice);
            else if (kb.digit4Key.wasPressedThisFrame) spells.Select(SpellType.Plants);
            else if (kb.digit5Key.wasPressedThisFrame) spells.Select(SpellType.Light);
        }

        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            float scrollY = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scrollY) > 0.05f)
            {
                CambiarConRueda(scrollY > 0f ? -1 : 1);
            }
        }
    }

    private void CambiarConRueda(int direccion)
    {
        List<SpellType> desbloqueados = new List<SpellType>();
        foreach (SpellType s in OrdenSelector)
        {
            if (spells.Has(s)) desbloqueados.Add(s);
        }

        if (desbloqueados.Count <= 1) return;

        int idx = desbloqueados.IndexOf(spells.activeSpell);
        if (idx < 0) idx = 0;
        idx = (idx + direccion + desbloqueados.Count) % desbloqueados.Count;
        spells.Select(desbloqueados[idx]);
    }

    private void ManejarDisparo()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
        if (Time.time < proximoDisparo) return;

        // Evita disparar si se está haciendo clic sobre un botón de UI (por ejemplo el diálogo del Guardián).
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        SpellType activo = spells.activeSpell;
        if (!spells.Has(activo)) return;

        proximoDisparo = Time.time + cooldownDisparo;

        Vector3 origen = luzPuntaBaculo != null
            ? luzPuntaBaculo.transform.position
            : transform.TransformPoint(offsetOrigenDisparo);

        Vector3 dir = transform.forward;
        Camera cam = Camera.main;
        if (cam != null)
        {
            Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            Vector3 puntoObjetivo = ray.origin + ray.direction * 35f;
            if (Physics.Raycast(ray, out RaycastHit hit, 45f))
            {
                if (!hit.collider.CompareTag("Player"))
                {
                    puntoObjetivo = hit.point;
                }
            }
            dir = (puntoObjetivo - origen).normalized;
            if (Vector3.Dot(dir, cam.transform.forward) < 0.25f)
            {
                dir = cam.transform.forward;
            }
        }

        ProyectilHechizoJugador.Lanzar(activo, origen, dir);
        SpellAudioController.ReproducirHechizo(activo);
    }

    private void AsegurarEfectoPuntaBaculo()
    {
        if (luzPuntaBaculo != null && particulasPuntaBaculo != null) return;

        // Busca un punto de báculo o mano derecha; si no existe, lo coloca en el costado derecho de Elowen.
        Transform padrePunta = transform;
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            string n = t.name.ToLowerInvariant();
            if (n.Contains("staff") || n.Contains("baston") || n.Contains("righthand") || n.Contains("hand_r") || n.Contains("r_hand"))
            {
                padrePunta = t;
                break;
            }
        }

        Transform existente = transform.Find("PuntaBaculo_Magia");
        GameObject puntaObj = existente != null ? existente.gameObject : new GameObject("PuntaBaculo_Magia");
        if (existente == null)
        {
            puntaObj.transform.SetParent(padrePunta, false);
            puntaObj.transform.localPosition = padrePunta == transform
                ? new Vector3(0.42f, 1.45f, 0.45f)
                : new Vector3(0f, 0.35f, 0.15f);
        }

        luzPuntaBaculo = puntaObj.GetComponent<Light>();
        if (luzPuntaBaculo == null) luzPuntaBaculo = puntaObj.AddComponent<Light>();
        luzPuntaBaculo.type = LightType.Point;
        luzPuntaBaculo.range = 4.2f;
        luzPuntaBaculo.intensity = 2.0f;

        particulasPuntaBaculo = puntaObj.GetComponent<ParticleSystem>();
        if (particulasPuntaBaculo == null)
        {
            particulasPuntaBaculo = puntaObj.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particulasPuntaBaculo.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
            main.maxParticles = 30;

            ParticleSystem.EmissionModule em = particulasPuntaBaculo.emission;
            em.rateOverTime = 16f;

            ParticleSystem.ShapeModule shape = particulasPuntaBaculo.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.12f;

            ParticleSystemRenderer rend = puntaObj.GetComponent<ParticleSystemRenderer>();
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            if (rend != null && sh != null) rend.sharedMaterial = new Material(sh);
        }
    }

    private void ActualizarColorBaculo()
    {
        if (spells == null) return;
        ultimoHechizoVisual = spells.activeSpell;
        Color col = ObtenerColorHechizo(ultimoHechizoVisual);

        if (luzPuntaBaculo != null)
        {
            luzPuntaBaculo.color = col;
        }

        if (particulasPuntaBaculo != null)
        {
            ParticleSystem.MainModule main = particulasPuntaBaculo.main;
            main.startColor = new ParticleSystem.MinMaxGradient(col, Color.white);
        }
    }

    public static Color ObtenerColorHechizo(SpellType tipo)
    {
        switch (tipo)
        {
            case SpellType.Fire: return new Color(1f, 0.38f, 0.10f, 1f);
            case SpellType.Wind: return new Color(0.50f, 0.96f, 0.92f, 1f);
            case SpellType.Ice: return new Color(0.28f, 0.85f, 1f, 1f);
            case SpellType.Plants: return new Color(0.24f, 0.90f, 0.42f, 1f);
            case SpellType.Light: return new Color(1f, 0.88f, 0.42f, 1f);
            default: return Color.white;
        }
    }

    public static string ObtenerNombreHechizo(SpellType tipo)
    {
        switch (tipo)
        {
            case SpellType.Fire: return "Fuego";
            case SpellType.Wind: return "Viento";
            case SpellType.Ice: return "Hielo";
            case SpellType.Plants: return "Plantas";
            case SpellType.Light: return "Luz";
            default: return tipo.ToString();
        }
    }

    private void OnGUI()
    {
        if (spells == null || texHud == null) return;

        if (estiloTituloHud == null)
        {
            estiloTituloHud = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold };
            estiloTituloHud.normal.textColor = new Color(0.98f, 0.93f, 0.78f, 1f);

            estiloVidaHud = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            estiloVidaHud.normal.textColor = Color.white;

            estiloSlotHud = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        }

        Color anterior = GUI.color;

        // Panel discreto inferior izquierdo: Vida de Elowen + Hechizo activo + Selector rápido 1-5
        float margen = 18f;
        float anchoPanel = 340f;
        float altoPanel = 94f;
        Rect panel = new Rect(margen, Screen.height - altoPanel - margen, anchoPanel, altoPanel);

        GUI.color = new Color(0.04f, 0.07f, 0.09f, 0.78f);
        GUI.DrawTexture(panel, texHud);
        GUI.color = new Color(0.86f, 0.72f, 0.38f, 0.65f);
        GUI.DrawTexture(new Rect(panel.x, panel.y, panel.width, 2f), texHud);

        // Barra de vida (100 HP)
        float pctVida = salud != null ? salud.PorcentajeVida : 1f;
        float hpActual = salud != null ? Mathf.Ceil(salud.vidaActual) : 100f;
        float hpMax = salud != null ? salud.vidaMaxima : 100f;
        Rect barraFondo = new Rect(panel.x + 12f, panel.y + 12f, panel.width - 24f, 20f);
        GUI.color = new Color(0.12f, 0.06f, 0.08f, 0.92f);
        GUI.DrawTexture(barraFondo, texHud);
        GUI.color = new Color(0.82f, 0.18f, 0.24f, 0.95f);
        GUI.DrawTexture(new Rect(barraFondo.x, barraFondo.y, barraFondo.width * pctVida, barraFondo.height), texHud);
        GUI.color = Color.white;
        GUI.Label(barraFondo, "Elowen  " + hpActual + " / " + hpMax + " HP", estiloVidaHud);

        // Indicador de hechizo activo
        Color colActivo = ObtenerColorHechizo(spells.activeSpell);
        GUI.color = colActivo;
        GUI.DrawTexture(new Rect(panel.x + 12f, panel.y + 40f, 12f, 12f), texHud);
        GUI.color = Color.white;
        GUI.Label(new Rect(panel.x + 30f, panel.y + 36f, panel.width - 40f, 20f),
            "Hechizo activo: " + ObtenerNombreHechizo(spells.activeSpell), estiloTituloHud);

        // Slots rápidos 1..5
        float slotW = (panel.width - 24f - 16f) / 5f;
        float slotY = panel.y + 62f;
        for (int i = 0; i < OrdenSelector.Length; i++)
        {
            SpellType s = OrdenSelector[i];
            bool desbloqueado = spells.Has(s);
            bool seleccionado = spells.activeSpell == s;
            Rect rSlot = new Rect(panel.x + 12f + i * (slotW + 4f), slotY, slotW, 22f);

            GUI.color = seleccionado
                ? ObtenerColorHechizo(s)
                : (desbloqueado ? new Color(0.14f, 0.18f, 0.22f, 0.9f) : new Color(0.08f, 0.08f, 0.10f, 0.55f));
            GUI.DrawTexture(rSlot, texHud);

            estiloSlotHud.normal.textColor = seleccionado
                ? new Color(0.05f, 0.06f, 0.08f, 1f)
                : (desbloqueado ? new Color(0.92f, 0.94f, 0.96f, 0.95f) : new Color(0.45f, 0.45f, 0.48f, 0.7f));
            GUI.color = Color.white;
            GUI.Label(rSlot, (i + 1) + " " + ObtenerNombreHechizo(s).Substring(0, 3), estiloSlotHud);
        }

        GUI.color = anterior;
    }
}
