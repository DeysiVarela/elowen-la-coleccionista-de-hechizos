using UnityEngine;

public class ProyectilSombraParca : MonoBehaviour
{
    public float velocidad = 12.5f;
    public float danio = 15f;
    public float radioImpacto = 0.55f;
    public float tiempoVida = 4.5f;

    private Vector3 direccion = Vector3.forward;
    private float tiempoTranscurrido;

    public static ProyectilSombraParca Crear(Vector3 origen, Vector3 dir, float danioImpacto)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        obj.name = "OrbeSombra_Parca";
        obj.transform.position = origen;
        obj.transform.localScale = Vector3.one * 0.46f;

        Collider col = obj.GetComponent<Collider>();
        if (col != null) Destroy(col);

        MeshRenderer mr = obj.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            if (sh != null)
            {
                Material mat = new Material(sh);
                Color moradoOscuro = new Color(0.28f, 0.04f, 0.48f, 1f);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", moradoOscuro);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", moradoOscuro);
                mr.sharedMaterial = mat;
            }
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        Light luz = obj.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = new Color(0.61f, 0.19f, 1f, 1f);
        luz.intensity = 2.4f;
        luz.range = 4.5f;

        TrailRenderer trail = obj.AddComponent<TrailRenderer>();
        trail.time = 0.35f;
        trail.startWidth = 0.32f;
        trail.endWidth = 0.02f;
        Shader shTrail = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        if (shTrail != null) trail.material = new Material(shTrail);
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(new Color(0.61f, 0.19f, 1f), 0f), new GradientColorKey(new Color(0.10f, 0.02f, 0.18f), 1f) },
            new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = grad;

        ProyectilSombraParca proj = obj.AddComponent<ProyectilSombraParca>();
        proj.direccion = dir.normalized;
        proj.danio = danioImpacto;
        Destroy(obj, proj.tiempoVida);
        return proj;
    }

    private void Update()
    {
        tiempoTranscurrido += Time.deltaTime;
        Vector3 siguiente = transform.position + direccion * (velocidad * Time.deltaTime);

        Collider[] tocados = Physics.OverlapSphere(siguiente, radioImpacto);
        foreach (Collider c in tocados)
        {
            if (c == null) continue;
            if (c.GetComponentInParent<EnemigoCombateBase>() != null) continue;

            JugadorSalud salud = c.GetComponentInParent<JugadorSalud>();
            if (salud != null)
            {
                salud.RecibirDanio(danio);
                Destroy(gameObject);
                return;
            }

            if (!c.isTrigger && tiempoTranscurrido > 0.22f)
            {
                Destroy(gameObject);
                return;
            }
        }

        transform.position = siguiente;
    }
}
