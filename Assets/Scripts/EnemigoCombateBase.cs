using System.Collections.Generic;
using UnityEngine;

public abstract class EnemigoCombateBase : MonoBehaviour
{
    [Header("Salud y UI flotante")]
    public string nombreEnemigo = "Enemigo";
    public float vidaMaxima = 120f;
    public float alturaBarraVida = 2.45f;
    public Color colorParticulasMuerte = new Color(0.95f, 0.55f, 0.2f, 1f);

    protected float vidaActual;
    protected bool muerto;
    public bool EstaMuerto => muerto;
    protected float ralentizadoHasta;
    protected float quemaduraRestante;
    protected float danioQuemaduraPorSegundo = 6f;
    protected Vector3 velocidadEmpuje;
    protected float tiempoFlashDanio;

    protected Transform jugador;
    protected JugadorSalud saludJugador;

    // Huesos de brazos detectados automáticamente para quitar T-pose
    protected Transform brazoIzq;
    protected Transform brazoDer;
    protected Transform antebrazoIzq;
    protected Transform antebrazoDer;
    protected Transform manoIzq;
    protected Transform manoDer;
    protected Quaternion rotBaseBrazoIzq;
    protected Quaternion rotBaseBrazoDer;
    protected Quaternion rotBaseAntebrazoIzq;
    protected Quaternion rotBaseAntebrazoDer;
    protected bool huesosDetectados;

    private static Texture2D texBarra;
    private static GUIStyle estiloNombreBarra;

    protected virtual void Awake()
    {
        vidaActual = vidaMaxima;
        DetectarHuesosBrazos();

        if (texBarra == null)
        {
            texBarra = new Texture2D(1, 1);
            texBarra.SetPixel(0, 0, Color.white);
            texBarra.Apply();
        }
    }

    protected virtual void Update()
    {
        if (muerto) return;

        if (jugador == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null)
            {
                jugador = p.transform;
                saludJugador = p.GetComponent<JugadorSalud>();
            }
        }

        // Quemadura progresiva (Fuego)
        if (quemaduraRestante > 0f)
        {
            quemaduraRestante -= Time.deltaTime;
            vidaActual -= danioQuemaduraPorSegundo * Time.deltaTime;
            if (vidaActual <= 0f)
            {
                Morir();
                return;
            }
        }

        // Decaimiento suave del empuje (Viento)
        if (velocidadEmpuje.sqrMagnitude > 0.01f)
        {
            AplicarMovimientoPlano(velocidadEmpuje * Time.deltaTime);
            velocidadEmpuje = Vector3.Lerp(velocidadEmpuje, Vector3.zero, Time.deltaTime * 6f);
        }

        if (tiempoFlashDanio > 0f)
        {
            tiempoFlashDanio -= Time.deltaTime;
        }
    }

    public virtual void RecibirDanioElemental(
        float danioBase,
        SpellType elemento,
        Vector3 direccionImpacto,
        float fuerzaEmpuje,
        float duracionQuemadura)
    {
        if (muerto) return;

        float danioFinal = CalcularDanioElemental(danioBase, elemento, ref fuerzaEmpuje, ref duracionQuemadura);
        vidaActual = Mathf.Max(0f, vidaActual - danioFinal);
        tiempoFlashDanio = 0.22f;

        if (duracionQuemadura > 0f)
        {
            quemaduraRestante = Mathf.Max(quemaduraRestante, duracionQuemadura);
        }

        if (fuerzaEmpuje > 0.05f)
        {
            Vector3 dirPlana = new Vector3(direccionImpacto.x, 0f, direccionImpacto.z);
            if (dirPlana.sqrMagnitude < 0.001f) dirPlana = -transform.forward;
            velocidadEmpuje += dirPlana.normalized * fuerzaEmpuje;
        }

        if (vidaActual <= 0f)
        {
            Morir();
        }
    }

    protected virtual float CalcularDanioElemental(
        float danioBase,
        SpellType elemento,
        ref float fuerzaEmpuje,
        ref float duracionQuemadura)
    {
        return danioBase;
    }

    protected float FactorVelocidadActual()
    {
        return Time.time < ralentizadoHasta ? 0.45f : 1f;
    }

    protected virtual void AplicarMovimientoPlano(Vector3 desplazamiento)
    {
        CharacterController cc = GetComponent<CharacterController>();
        if (cc != null && cc.enabled)
        {
            cc.Move(desplazamiento);
        }
        else
        {
            transform.position += new Vector3(desplazamiento.x, 0f, desplazamiento.z);
        }
    }

    protected virtual void Morir()
    {
        if (muerto) return;
        muerto = true;

        CrearExplosionMuerte(transform.position + Vector3.up * 1.1f, colorParticulasMuerte);
        Destroy(gameObject);
    }

    protected static void CrearExplosionMuerte(Vector3 pos, Color color)
    {
        GameObject fx = new GameObject("FX_MuerteEnemigo");
        fx.transform.position = pos;

        ParticleSystem ps = fx.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;
        main.loop = false;
        main.playOnAwake = true;
        main.duration = 0.8f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 1.1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 5.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.34f);
        main.startColor = new ParticleSystem.MinMaxGradient(color, Color.white);
        main.maxParticles = 60;

        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)42) });

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.45f;

        ParticleSystemRenderer rend = fx.GetComponent<ParticleSystemRenderer>();
        if (rend != null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            if (sh != null)
            {
                Material m = new Material(sh);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
                if (m.HasProperty("_Color")) m.SetColor("_Color", color);
                rend.sharedMaterial = m;
            }
        }

        ps.Play();
        Destroy(fx, 1.8f);
    }

    protected void DetectarHuesosBrazos()
    {
        Transform[] hijos = GetComponentsInChildren<Transform>(true);
        foreach (Transform t in hijos)
        {
            if (t == transform) continue;
            string n = t.name.ToLowerInvariant();

            // Ignora huesos auxiliares Twist / ShareBone para apuntar a las articulaciones reales (L_Upperarm, L_Forearm, etc.)
            if (n.Contains("twist") || n.Contains("sharebone") || n.Contains("clavicle")) continue;

            bool esIzq = n.Contains("left") || n.Contains("_l") || n.StartsWith("l_") || n.EndsWith(".l") || n.Contains("izq");
            bool esDer = n.Contains("right") || n.Contains("_r") || n.StartsWith("r_") || n.EndsWith(".r") || n.Contains("der");

            if (n.Contains("hand"))
            {
                if (esIzq && manoIzq == null) manoIzq = t;
                else if (esDer && manoDer == null) manoDer = t;
            }
            else if (n.Contains("forearm") || n.Contains("lowerarm") || n.Contains("elbow"))
            {
                if (esIzq && antebrazoIzq == null) { antebrazoIzq = t; rotBaseAntebrazoIzq = t.localRotation; }
                else if (esDer && antebrazoDer == null) { antebrazoDer = t; rotBaseAntebrazoDer = t.localRotation; }
            }
            else if (n.Contains("upperarm") || (n.Contains("arm") && !n.Contains("armature")))
            {
                if (esIzq && brazoIzq == null) { brazoIzq = t; rotBaseBrazoIzq = t.localRotation; }
                else if (esDer && brazoDer == null) { brazoDer = t; rotBaseBrazoDer = t.localRotation; }
            }
        }

        huesosDetectados = brazoIzq != null || brazoDer != null;
    }

    protected void AplicarPosturaBrazoMundo(
        Transform brazo,
        Quaternion rotBaseBrazo,
        Transform antebrazo,
        Quaternion rotBaseAntebrazo,
        Transform mano,
        float gradosHaciaAbajo,
        float gradosAdelante,
        float gradosFlexionAntebrazo)
    {
        if (brazo == null) return;

        brazo.localRotation = rotBaseBrazo;
        if (antebrazo != null) antebrazo.localRotation = rotBaseAntebrazo;

        Vector3 dirBrazo = antebrazo != null
            ? (antebrazo.position - brazo.position).normalized
            : (brazo.position - transform.position).normalized;

        Vector3 ejeBajar = Vector3.Cross(dirBrazo, -transform.up);
        if (ejeBajar.sqrMagnitude > 0.0001f)
        {
            brazo.rotation = Quaternion.AngleAxis(gradosHaciaAbajo, ejeBajar.normalized) * brazo.rotation;
        }

        Vector3 dirActual = antebrazo != null
            ? (antebrazo.position - brazo.position).normalized
            : -transform.up;
        Vector3 ejeAdelante = Vector3.Cross(dirActual, transform.forward);
        if (ejeAdelante.sqrMagnitude > 0.0001f && Mathf.Abs(gradosAdelante) > 0.01f)
        {
            brazo.rotation = Quaternion.AngleAxis(gradosAdelante, ejeAdelante.normalized) * brazo.rotation;
        }

        if (antebrazo != null && mano != null && Mathf.Abs(gradosFlexionAntebrazo) > 0.01f)
        {
            Vector3 dirAntebrazo = (mano.position - antebrazo.position).normalized;
            Vector3 ejeFlex = Vector3.Cross(dirAntebrazo, transform.forward);
            if (ejeFlex.sqrMagnitude > 0.0001f)
            {
                antebrazo.rotation = Quaternion.AngleAxis(gradosFlexionAntebrazo, ejeFlex.normalized) * antebrazo.rotation;
            }
        }
    }

    protected virtual void OnGUI()
    {
        if (muerto || Camera.main == null || texBarra == null) return;

        float dist = Vector3.Distance(Camera.main.transform.position, transform.position);
        if (dist > 28f) return;

        Vector3 posMundo = transform.position + Vector3.up * alturaBarraVida;
        Vector3 pantalla = Camera.main.WorldToScreenPoint(posMundo);
        if (pantalla.z <= 0f) return;

        float x = pantalla.x;
        float y = Screen.height - pantalla.y;

        const float ancho = 112f;
        const float alto = 11f;
        Rect fondo = new Rect(x - ancho * 0.5f, y, ancho, alto);
        float pct = vidaMaxima > 0f ? Mathf.Clamp01(vidaActual / vidaMaxima) : 0f;

        Color anterior = GUI.color;
        GUI.color = new Color(0.05f, 0.05f, 0.08f, 0.85f);
        GUI.DrawTexture(new Rect(fondo.x - 2f, fondo.y - 2f, fondo.width + 4f, fondo.height + 4f), texBarra);

        Color colorVida = Time.time < ralentizadoHasta
            ? new Color(0.32f, 0.82f, 1f, 0.95f)
            : (quemaduraRestante > 0f ? new Color(1f, 0.45f, 0.12f, 0.95f) : new Color(0.86f, 0.18f, 0.22f, 0.95f));
        GUI.color = colorVida;
        GUI.DrawTexture(new Rect(fondo.x, fondo.y, fondo.width * pct, fondo.height), texBarra);

        if (estiloNombreBarra == null)
        {
            estiloNombreBarra = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 12,
                fontStyle = FontStyle.Bold
            };
            estiloNombreBarra.normal.textColor = new Color(0.98f, 0.94f, 0.80f, 1f);
        }

        GUI.color = Color.white;
        GUI.Label(new Rect(x - 85f, y - 20f, 170f, 18f), nombreEnemigo, estiloNombreBarra);
        GUI.color = anterior;
    }
}
