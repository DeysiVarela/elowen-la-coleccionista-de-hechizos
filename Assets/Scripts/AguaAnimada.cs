using UnityEngine;

public class AguaAnimada : MonoBehaviour
{
    [Header("Corriente de Agua")]
    public Vector2 velocidadUV = new Vector2(0.06f, 0.26f);
    public Vector2 velocidadNormalUV = new Vector2(-0.04f, 0.19f);
    public float amplitudBrillo = 0.06f;
    public float velocidadBrillo = 2.4f;

    private Material[] materialesInstancia;
    private float[] smoothnessBase;
    private Vector2 offsetActual;
    private Vector2 offsetNormalActual;

    private void Start()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        materialesInstancia = new Material[renderers.Length];
        smoothnessBase = new float[renderers.Length];

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null || renderers[i] is ParticleSystemRenderer) continue;

            Material mat = renderers[i].material;
            materialesInstancia[i] = mat;
            smoothnessBase[i] = mat.HasProperty("_Smoothness")
                ? mat.GetFloat("_Smoothness")
                : (mat.HasProperty("_Glossiness") ? mat.GetFloat("_Glossiness") : 0.75f);
        }
    }

    private void Update()
    {
        if (materialesInstancia == null)
        {
            return;
        }

        offsetActual += velocidadUV * Time.deltaTime;
        offsetNormalActual += velocidadNormalUV * Time.deltaTime;
        offsetActual.x %= 1f;
        offsetActual.y %= 1f;
        offsetNormalActual.x %= 1f;
        offsetNormalActual.y %= 1f;

        float ondaBrillo = Mathf.Sin(Time.time * velocidadBrillo) * amplitudBrillo;

        for (int i = 0; i < materialesInstancia.Length; i++)
        {
            Material mat = materialesInstancia[i];
            if (mat == null) continue;

            mat.mainTextureOffset = offsetActual;
            if (mat.HasProperty("_BaseMap")) mat.SetTextureOffset("_BaseMap", offsetActual);
            if (mat.HasProperty("_MainTex")) mat.SetTextureOffset("_MainTex", offsetActual);
            if (mat.HasProperty("baseColorTexture")) mat.SetTextureOffset("baseColorTexture", offsetActual);

            if (mat.HasProperty("_BumpMap")) mat.SetTextureOffset("_BumpMap", offsetNormalActual);
            if (mat.HasProperty("normalTexture")) mat.SetTextureOffset("normalTexture", offsetNormalActual);

            float smooth = Mathf.Clamp01(smoothnessBase[i] + ondaBrillo);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smooth);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smooth);
        }
    }
}
