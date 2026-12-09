using UnityEngine;

public class EnemigoParcaIA : EnemigoCombateBase
{
    [Header("Comportamiento de La Parca Sombría")]
    public float rangoDeteccion = 13.0f;
    public float distanciaPreferida = 7.5f;
    public float velocidadFlotacion = 2.0f;
    public float danioOrbeSombra = 15f;
    public float intervaloDisparo = 2.5f;

    [Header("Levitación y postura procedural (quitar T-pose)")]
    public float amplitudLevitacion = 0.28f;
    public float frecuenciaLevitacion = 1.8f;
    public float anguloBajarBrazos = 66f;
    public float flexionAntebrazos = 22f;

    [Header("Límites del corredor (evita chocar con pilares/muros)")]
    public float minX = -2.4f;
    public float maxX = 2.4f;
    public float minZ = 103.5f;
    public float maxZ = 116.0f;

    private float alturaBaseY;
    private float proximoDisparo;
    private float tiempoUltimoDisparo = -5f;
    private Transform contenedorVisual;
    private Vector3 rotBaseVisual;

    protected override void Awake()
    {
        nombreEnemigo = "La Parca Sombría";
        vidaMaxima = 140f;
        alturaBarraVida = 2.75f;
        colorParticulasMuerte = new Color(0.75f, 0.35f, 1f, 1f);
        base.Awake();

        alturaBaseY = transform.position.y;
        contenedorVisual = transform.childCount > 0 ? transform.GetChild(0) : null;
        if (contenedorVisual != null) rotBaseVisual = contenedorVisual.localEulerAngles;

        // Si el .glb no trae esqueleto (malla estática en T-pose), dobla suavemente los brazos/mangas hacia abajo.
        if (!huesosDetectados)
        {
            DoblarBrazosMallaEstatica();
        }
    }

    private void DoblarBrazosMallaEstatica()
    {
        foreach (MeshFilter mf in GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf == null || mf.sharedMesh == null) continue;
            Mesh copia = Instantiate(mf.sharedMesh);
            Vector3[] verts = copia.vertices;
            Bounds b = copia.bounds;
            float hombroX = b.extents.x * 0.24f;
            float hombroY = b.min.y + b.size.y * 0.72f;

            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 v = verts[i];
                float distX = Mathf.Abs(v.x - b.center.x);
                if (distX > hombroX && v.y > b.min.y + b.size.y * 0.42f)
                {
                    float signo = Mathf.Sign(v.x - b.center.x);
                    float t = Mathf.Clamp01((distX - hombroX) / Mathf.Max(0.001f, b.extents.x - hombroX));
                    float anguloRad = -46f * Mathf.Deg2Rad * Mathf.SmoothStep(0f, 1f, t);

                    Vector3 pivote = new Vector3(b.center.x + signo * hombroX, hombroY, v.z);
                    float dx = (v.x - pivote.x) * signo;
                    float dy = v.y - pivote.y;
                    float cosA = Mathf.Cos(anguloRad);
                    float sinA = Mathf.Sin(anguloRad);

                    float nx = dx * cosA - dy * sinA;
                    float ny = dx * sinA + dy * cosA;
                    v.x = pivote.x + nx * signo;
                    v.y = pivote.y + ny;
                    verts[i] = v;
                }
            }

            copia.vertices = verts;
            copia.RecalculateNormals();
            copia.RecalculateBounds();
            mf.mesh = copia;
        }
    }

    protected override void Update()
    {
        base.Update();
        if (muerto) return;

        // Levitación espectral continua y contención dentro del pasillo de Zona 3A
        float nuevaY = alturaBaseY + Mathf.Sin(Time.time * frecuenciaLevitacion) * amplitudLevitacion;
        Vector3 pos = transform.position;
        pos.x = Mathf.Clamp(pos.x, minX, maxX);
        pos.y = nuevaY;
        pos.z = Mathf.Clamp(pos.z, minZ, maxZ);
        transform.position = pos;

        if (contenedorVisual != null)
        {
            float inclinacionZ = Mathf.Sin(Time.time * 1.3f) * 4.5f;
            float inclinacionX = Mathf.Cos(Time.time * 1.1f) * 3.0f;
            contenedorVisual.localEulerAngles = rotBaseVisual + new Vector3(inclinacionX, 0f, inclinacionZ);
        }

        if (jugador == null) return;

        Vector3 aJugador = jugador.position - transform.position;
        aJugador.y = 0f;
        float distancia = aJugador.magnitude;

        if (distancia < rangoDeteccion)
        {
            if (aJugador.sqrMagnitude > 0.001f)
            {
                Quaternion rotObjetivo = Quaternion.LookRotation(aJugador.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, rotObjetivo, Time.deltaTime * 5f);
            }

            // Desplazamiento espectral fluido en el centro libre (sin atascarse en pilares)
            float factorVel = FactorVelocidadActual();
            Vector3 lateral = Vector3.Cross(Vector3.up, aJugador.normalized) * Mathf.Sin(Time.time * 0.9f);
            Vector3 mov = lateral * (velocidadFlotacion * 0.65f * factorVel * Time.deltaTime);

            if (distancia < distanciaPreferida - 2.2f && transform.position.z < maxZ - 0.5f)
            {
                mov += -aJugador.normalized * (velocidadFlotacion * 0.55f * factorVel * Time.deltaTime);
            }
            else if (distancia > distanciaPreferida + 2.2f)
            {
                mov += aJugador.normalized * (velocidadFlotacion * 0.75f * factorVel * Time.deltaTime);
            }

            AplicarMovimientoPlano(mov);

            if (Time.time >= proximoDisparo)
            {
                LanzarOrbeSombra();
            }
        }
    }

    private void LanzarOrbeSombra()
    {
        proximoDisparo = Time.time + intervaloDisparo;
        tiempoUltimoDisparo = Time.time;

        Vector3 objetivo = jugador != null ? jugador.position + Vector3.up * 1.0f : transform.position + transform.forward * 10f;
        Vector3 dir = (objetivo - (transform.position + Vector3.up * 1.45f)).normalized;
        Vector3 origen = transform.position + Vector3.up * 1.45f + dir * 1.15f;

        ProyectilSombraParca.Crear(origen, dir, danioOrbeSombra);
    }

    private void LateUpdate()
    {
        if (muerto || !huesosDetectados) return;

        float pulso = Mathf.Sin(Time.time * 2.0f) * 3.5f;
        float gestoCasteo = Mathf.Clamp01(1f - (Time.time - tiempoUltimoDisparo) / 0.45f) * 28f;

        if (brazoIzq != null)
        {
            brazoIzq.localRotation = rotBaseBrazoIzq * Quaternion.Euler(12f + gestoCasteo, 0f, anguloBajarBrazos + pulso);
        }

        if (brazoDer != null)
        {
            brazoDer.localRotation = rotBaseBrazoDer * Quaternion.Euler(12f + gestoCasteo, 0f, -(anguloBajarBrazos + pulso));
        }

        if (antebrazoIzq != null)
        {
            antebrazoIzq.localRotation = rotBaseAntebrazoIzq * Quaternion.Euler(flexionAntebrazos + gestoCasteo * 0.5f, 0f, 0f);
        }

        if (antebrazoDer != null)
        {
            antebrazoDer.localRotation = rotBaseAntebrazoDer * Quaternion.Euler(flexionAntebrazos + gestoCasteo * 0.5f, 0f, 0f);
        }
    }

    protected override float CalcularDanioElemental(
        float danioBase,
        SpellType elemento,
        ref float fuerzaEmpuje,
        ref float duracionQuemadura)
    {
        // Aura de sombra: daño crítico x2.5 con Luz, empuje fuerte con Viento, mitad de daño con otros elementos.
        if (elemento == SpellType.Light)
        {
            return danioBase * 2.5f;
        }

        if (elemento == SpellType.Wind)
        {
            fuerzaEmpuje = Mathf.Max(fuerzaEmpuje, 16.0f);
            return danioBase * 0.5f;
        }

        return danioBase * 0.5f;
    }

    protected override void Morir()
    {
        if (muerto) return;
        // Destello adicional dorado + violeta al desvanecerse
        CrearExplosionMuerte(transform.position + Vector3.up * 1.4f, new Color(1f, 0.88f, 0.45f, 1f));
        muerto = true;

        Zona3PurificacionController ctrl = FindFirstObjectByType<Zona3PurificacionController>();
        if (ctrl != null)
        {
            ctrl.NotificarParcaDerrotada();
        }

        CrearExplosionMuerte(transform.position + Vector3.up * 1.1f, colorParticulasMuerte);
        Destroy(gameObject);
    }
}
