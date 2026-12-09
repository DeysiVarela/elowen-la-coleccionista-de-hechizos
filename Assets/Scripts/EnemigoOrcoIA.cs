using System.Collections;
using UnityEngine;

public class EnemigoOrcoIA : EnemigoCombateBase
{
    [Header("Comportamiento del Orco Guerrero")]
    public float radioPatrulla = 2.6f;
    public float velocidadPatrulla = 1.35f;
    public float velocidadPersecucion = 2.65f;
    public float rangoDeteccion = 11.0f;
    public float rangoAtaque = 2.2f;
    public float danioAtaque = 15f;
    public float intervaloAtaque = 1.8f;

    [Header("Postura procedural (quitar T-pose)")]
    public float anguloBajarBrazos = 64f;
    public float flexionAntebrazos = 24f;

    [Header("Límites del patio (evita salir de los muros)")]
    public float minX = -3.8f;
    public float maxX = 3.8f;
    public float minZ = 49.5f;
    public float maxZ = 62.5f;

    private Vector3 posicionOrigen;
    private Vector3 puntoPatrullaActual;
    private float proximoAtaque;
    private bool atacando;
    private float progresoGolpe; // 0..1 para animar el tajo
    private float faseCaminata;
    private Vector3 rotBaseVisual;
    private Transform contenedorVisual;
    private Transform pieIzq;
    private Transform pieDer;
    private bool piesAlineados;

    protected override void Awake()
    {
        nombreEnemigo = "Orco Guerrero";
        vidaMaxima = 120f;
        alturaBarraVida = 2.45f;
        colorParticulasMuerte = new Color(0.95f, 0.45f, 0.14f, 1f);
        base.Awake();

        posicionOrigen = transform.position;
        puntoPatrullaActual = posicionOrigen;
        contenedorVisual = transform.childCount > 0 ? transform.GetChild(0) : null;
        if (contenedorVisual != null) rotBaseVisual = contenedorVisual.localEulerAngles;

        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            string n = t.name.ToLowerInvariant();
            if (n.Contains("toebase") || n.EndsWith("_foot") || n.Contains("leftfoot"))
            {
                if (pieIzq == null) pieIzq = t;
                else if (pieDer == null) pieDer = t;
            }
        }
    }

    private void Start()
    {
        AlinearPiesAlSuelo();
    }

    private void AlinearPiesAlSuelo()
    {
        if (contenedorVisual == null) return;

        // Detecta la altura exacta del suelo bajo el Orco (ignorando al propio Orco y al jugador).
        float ySuelo = 0f;
        Ray ray = new Ray(transform.position + Vector3.up * 2.5f, Vector3.down);
        RaycastHit[] hits = Physics.RaycastAll(ray, 8f);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit h in hits)
        {
            if (h.collider == null || h.collider.isTrigger) continue;
            if (h.collider.transform.IsChildOf(transform)) continue;
            if (h.collider.CompareTag("Player")) continue;
            ySuelo = h.point.y;
            break;
        }

        // Calcula el punto más bajo real de los pies (huesos de pie o SkinnedMeshRenderer.bounds).
        float yMinPies = float.MaxValue;
        if (pieIzq != null) yMinPies = Mathf.Min(yMinPies, pieIzq.position.y - 0.06f);
        if (pieDer != null) yMinPies = Mathf.Min(yMinPies, pieDer.position.y - 0.06f);

        if (yMinPies == float.MaxValue)
        {
            foreach (Renderer r in contenedorVisual.GetComponentsInChildren<Renderer>(true))
            {
                if (r != null && r.bounds.size.sqrMagnitude > 0.001f)
                {
                    yMinPies = Mathf.Min(yMinPies, r.bounds.min.y);
                }
            }
        }

        if (yMinPies < float.MaxValue)
        {
            float deltaY = ySuelo - yMinPies;
            contenedorVisual.position += new Vector3(0f, deltaY, 0f);
            piesAlineados = true;
        }
    }

    protected override void Update()
    {
        base.Update();
        if (muerto || jugador == null) return;

        Vector3 aJugador = jugador.position - transform.position;
        aJugador.y = 0f;
        float distancia = aJugador.magnitude;
        float factorVel = FactorVelocidadActual();

        if (distancia < rangoDeteccion)
        {
            // Gira hacia Elowen
            if (aJugador.sqrMagnitude > 0.001f)
            {
                Quaternion objetivoRot = Quaternion.LookRotation(aJugador.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, objetivoRot, Time.deltaTime * 6f);
            }

            if (distancia <= rangoAtaque)
            {
                if (!atacando && Time.time >= proximoAtaque)
                {
                    StartCoroutine(EjecutarGolpeCuerpoACuerpo());
                }
            }
            else if (!atacando)
            {
                Vector3 paso = aJugador.normalized * (velocidadPersecucion * factorVel * Time.deltaTime);
                AplicarMovimientoPlano(paso);
                faseCaminata += Time.deltaTime * 6.5f * factorVel;
            }
        }
        else if (!atacando)
        {
            // Patrulla lenta en su patio de la Zona 2
            Vector3 aPunto = puntoPatrullaActual - transform.position;
            aPunto.y = 0f;
            if (aPunto.magnitude < 0.35f)
            {
                float offsetX = Random.Range(-radioPatrulla, radioPatrulla);
                float offsetZ = Random.Range(-radioPatrulla * 0.6f, radioPatrulla * 0.6f);
                puntoPatrullaActual = posicionOrigen + new Vector3(offsetX, 0f, offsetZ);
            }
            else
            {
                Quaternion rotPat = Quaternion.LookRotation(aPunto.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, rotPat, Time.deltaTime * 3.5f);
                AplicarMovimientoPlano(aPunto.normalized * (velocidadPatrulla * factorVel * Time.deltaTime));
                faseCaminata += Time.deltaTime * 4.0f * factorVel;
            }
        }

        // Mantiene al Orco siempre dentro de los muros de Zona 2
        Vector3 posClamped = transform.position;
        posClamped.x = Mathf.Clamp(posClamped.x, minX, maxX);
        posClamped.z = Mathf.Clamp(posClamped.z, minZ, maxZ);
        transform.position = posClamped;

        // Balanceo pesado al caminar o telegrafiado del golpe
        if (contenedorVisual != null)
        {
            float balanceoZ = atacando ? 0f : Mathf.Sin(faseCaminata) * 4.5f;
            float inclinacionX = atacando ? Mathf.Sin(progresoGolpe * Mathf.PI) * 18f : 0f;
            contenedorVisual.localEulerAngles = rotBaseVisual + new Vector3(inclinacionX, 0f, balanceoZ);
        }
    }

    private IEnumerator EjecutarGolpeCuerpoACuerpo()
    {
        atacando = true;
        proximoAtaque = Time.time + intervaloAtaque;

        // Telegrafía el golpe (0.35s levantando brazo/cuerpo)
        float t = 0f;
        while (t < 0.35f)
        {
            t += Time.deltaTime;
            progresoGolpe = -(t / 0.35f) * 0.6f;
            yield return null;
        }

        // Descarga del golpe (0.20s)
        t = 0f;
        bool danioAplicado = false;
        while (t < 0.25f)
        {
            t += Time.deltaTime;
            progresoGolpe = Mathf.Clamp01(t / 0.25f);
            if (!danioAplicado && progresoGolpe >= 0.45f)
            {
                danioAplicado = true;
                if (jugador != null && saludJugador != null)
                {
                    float dist = Vector3.Distance(
                        new Vector3(transform.position.x, 0f, transform.position.z),
                        new Vector3(jugador.position.x, 0f, jugador.position.z));
                    if (dist <= rangoAtaque + 0.7f)
                    {
                        saludJugador.RecibirDanio(danioAtaque);
                    }
                }
            }
            yield return null;
        }

        progresoGolpe = 0f;
        atacando = false;
    }

    private void LateUpdate()
    {
        if (muerto || !huesosDetectados) return;

        float respiro = Mathf.Sin(Time.time * 2.4f) * 3.0f;
        float swingBrazo = atacando ? (progresoGolpe * 52f) : (Mathf.Sin(faseCaminata) * 10f);

        AplicarPosturaBrazoMundo(
            brazoIzq, rotBaseBrazoIzq,
            antebrazoIzq, rotBaseAntebrazoIzq,
            manoIzq,
            anguloBajarBrazos + respiro,
            14f - swingBrazo * 0.4f,
            flexionAntebrazos);

        AplicarPosturaBrazoMundo(
            brazoDer, rotBaseBrazoDer,
            antebrazoDer, rotBaseAntebrazoDer,
            manoDer,
            anguloBajarBrazos + respiro,
            18f + swingBrazo,
            flexionAntebrazos + (atacando ? 18f : 0f));
    }

    protected override float CalcularDanioElemental(
        float danioBase,
        SpellType elemento,
        ref float fuerzaEmpuje,
        ref float duracionQuemadura)
    {
        // Debilidad: doble daño con Fuego (x2), ralentizado 3s con Plantas o Hielo.
        if (elemento == SpellType.Fire)
        {
            return danioBase * 2.0f;
        }

        if (elemento == SpellType.Plants || elemento == SpellType.Ice)
        {
            ralentizadoHasta = Time.time + 3.0f;
        }

        return danioBase;
    }
}
