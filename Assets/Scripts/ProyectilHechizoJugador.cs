using UnityEngine;

public class ProyectilHechizoJugador : MonoBehaviour
{
    public SpellType tipoHechizo = SpellType.Fire;
    public float velocidad = 22f;
    public float danioBase = 35f;
    public float fuerzaEmpuje = 0f;
    public float duracionQuemadura = 0f;
    public float radioImpacto = 0.55f;
    public float tiempoVida = 3.2f;

    private Vector3 direccion = Vector3.forward;
    private bool impactado;

    public static ProyectilHechizoJugador Lanzar(
        SpellType tipo,
        Vector3 origen,
        Vector3 direccionDisparo)
    {
        GameObject obj = new GameObject("Proyectil_" + tipo);
        obj.transform.position = origen;
        obj.transform.rotation = Quaternion.LookRotation(direccionDisparo.normalized, Vector3.up);

        ProyectilHechizoJugador p = obj.AddComponent<ProyectilHechizoJugador>();
        p.tipoHechizo = tipo;
        p.direccion = direccionDisparo.normalized;
        p.ConfigurarSegunTipo();
        return p;
    }

    private void ConfigurarSegunTipo()
    {
        Color colorPrincipal;
        Color colorSecundario;
        Vector3 escalaMalla;

        switch (tipoHechizo)
        {
            case SpellType.Fire:
                velocidad = 25f;
                danioBase = 35f;
                fuerzaEmpuje = 2.0f;
                duracionQuemadura = 3.0f;
                radioImpacto = 0.6f;
                colorPrincipal = new Color(1f, 0.36f, 0.08f, 1f);
                colorSecundario = new Color(1f, 0.82f, 0.25f, 1f);
                escalaMalla = new Vector3(0.42f, 0.42f, 0.48f);
                break;

            case SpellType.Wind:
                velocidad = 19f;
                danioBase = 20f;
                fuerzaEmpuje = 14.0f;
                duracionQuemadura = 0f;
                radioImpacto = 1.05f; // Ráfaga ancha
                colorPrincipal = new Color(0.48f, 0.96f, 0.92f, 0.72f);
                colorSecundario = new Color(0.92f, 1f, 1f, 0.65f);
                escalaMalla = new Vector3(1.15f, 0.35f, 0.75f);
                break;

            case SpellType.Ice:
                velocidad = 21f;
                danioBase = 20f;
                fuerzaEmpuje = 1.5f;
                duracionQuemadura = 0f;
                radioImpacto = 0.55f;
                colorPrincipal = new Color(0.28f, 0.85f, 1f, 1f);
                colorSecundario = new Color(0.85f, 0.98f, 1f, 1f);
                escalaMalla = new Vector3(0.36f, 0.36f, 0.55f);
                break;

            case SpellType.Plants:
                velocidad = 20f;
                danioBase = 20f;
                fuerzaEmpuje = 1.5f;
                duracionQuemadura = 0f;
                radioImpacto = 0.6f;
                colorPrincipal = new Color(0.20f, 0.88f, 0.40f, 1f);
                colorSecundario = new Color(0.75f, 1f, 0.48f, 1f);
                escalaMalla = new Vector3(0.42f, 0.42f, 0.42f);
                break;

            case SpellType.Light:
            default:
                velocidad = 24f;
                danioBase = 28f;
                fuerzaEmpuje = 2.5f;
                duracionQuemadura = 0f;
                radioImpacto = 0.65f;
                colorPrincipal = new Color(1f, 0.90f, 0.48f, 1f);
                colorSecundario = Color.white;
                escalaMalla = new Vector3(0.44f, 0.44f, 0.44f);
                break;
        }

        // Malla visual principal sin collider bloqueante
        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        visual.name = "MallaProyectil";
        visual.transform.SetParent(transform, false);
        visual.transform.localScale = escalaMalla;
        Collider colVisual = visual.GetComponent<Collider>();
        if (colVisual != null) Destroy(colVisual);

        MeshRenderer mr = visual.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            if (sh != null)
            {
                Material mat = new Material(sh);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", colorPrincipal);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", colorPrincipal);
                mr.sharedMaterial = mat;
            }
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // Para Viento añadimos un anillo espiral cruzado translúcido
        if (tipoHechizo == SpellType.Wind)
        {
            GameObject espiral = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            espiral.name = "EspiralViento";
            espiral.transform.SetParent(transform, false);
            espiral.transform.localScale = new Vector3(1.35f, 0.08f, 1.35f);
            espiral.transform.localRotation = Quaternion.Euler(18f, 0f, 12f);
            Collider cEsp = espiral.GetComponent<Collider>();
            if (cEsp != null) Destroy(cEsp);
            MeshRenderer mrEsp = espiral.GetComponent<MeshRenderer>();
            if (mrEsp != null && mr != null) mrEsp.sharedMaterial = mr.sharedMaterial;
        }

        // Luz puntual elemental
        Light luz = gameObject.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = colorPrincipal;
        luz.intensity = 2.6f;
        luz.range = 5.0f;

        // Estela elemental
        TrailRenderer trail = gameObject.AddComponent<TrailRenderer>();
        trail.time = tipoHechizo == SpellType.Wind ? 0.30f : 0.22f;
        trail.startWidth = tipoHechizo == SpellType.Wind ? 0.65f : 0.28f;
        trail.endWidth = 0.02f;
        Shader shTrail = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        if (shTrail != null) trail.material = new Material(shTrail);
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(colorSecundario, 0f), new GradientColorKey(colorPrincipal, 1f) },
            new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = grad;

        // Partículas de chispas / aire
        GameObject psObj = new GameObject("ChispasProyectil");
        psObj.transform.SetParent(transform, false);
        ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.42f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
        main.startColor = new ParticleSystem.MinMaxGradient(colorSecundario, colorPrincipal);
        main.maxParticles = 45;

        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = tipoHechizo == SpellType.Fire ? 50f : 35f;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = tipoHechizo == SpellType.Wind ? 0.55f : 0.22f;

        ParticleSystemRenderer psRend = psObj.GetComponent<ParticleSystemRenderer>();
        if (psRend != null && shTrail != null) psRend.sharedMaterial = trail.material;

        Destroy(gameObject, tiempoVida);
    }

    private void Update()
    {
        if (impactado) return;

        float paso = velocidad * Time.deltaTime;
        Vector3 siguiente = transform.position + direccion * paso;

        // Rotación dinámica sobre sus ejes
        transform.Rotate(
            tipoHechizo == SpellType.Wind
                ? new Vector3(0f, 520f, 240f) * Time.deltaTime
                : new Vector3(180f, 340f, 110f) * Time.deltaTime,
            Space.Self);

        // Detección precisa de impacto contra enemigos, cristales o muros
        Collider[] tocados = Physics.OverlapSphere(siguiente, radioImpacto);
        foreach (Collider col in tocados)
        {
            if (col == null) continue;
            if (col.CompareTag("Player") || col.GetComponentInParent<PlayerController>() != null) continue;

            EnemigoCombateBase enemigo = col.GetComponentInParent<EnemigoCombateBase>();
            if (enemigo != null)
            {
                enemigo.RecibirDanioElemental(danioBase, tipoHechizo, direccion, fuerzaEmpuje, duracionQuemadura);
                Detonar();
                return;
            }

            CristalCorrupcionObjetivo cristal = col.GetComponentInParent<CristalCorrupcionObjetivo>();
            if (cristal != null && !cristal.EstaPurificado)
            {
                if (tipoHechizo == SpellType.Light)
                {
                    cristal.RecibirHechizoLuz();
                }
                else
                {
                    cristal.NotificarElementoIncorrecto();
                }
                Detonar();
                return;
            }

            if (!col.isTrigger)
            {
                Detonar();
                return;
            }
        }

        transform.position = siguiente;
    }

    private void Detonar()
    {
        impactado = true;
        Destroy(gameObject);
    }
}
