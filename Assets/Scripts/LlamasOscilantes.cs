using UnityEngine;

public class LlamasOscilantes : MonoBehaviour
{
    public float velocidadOscilacionY = 4f;
    public float amplitudOscilacionY = 0.08f;
    public float velocidadPulsoEmision = 3f;
    public float rangoPulsoEmision = 0.4f;
    public float velocidadScrollTextura = 0.18f;

    private Vector3 escalaBase;
    private float factorIntensidad = 1f;
    private Material[] materialesInstancia;
    private Color[] coloresEmisionBase;
    private bool inicializado;

    private void Awake()
    {
        Inicializar();
    }

    private void Inicializar()
    {
        if (inicializado)
        {
            return;
        }

        inicializado = true;
        escalaBase = transform.localScale;

        MeshRenderer[] renderers = GetComponentsInChildren<MeshRenderer>(true);
        materialesInstancia = new Material[renderers.Length];
        coloresEmisionBase = new Color[renderers.Length];

        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            Material mat = renderers[i].material;
            materialesInstancia[i] = mat;

            if (mat.HasProperty("_EmissionColor"))
            {
                coloresEmisionBase[i] = mat.GetColor("_EmissionColor");
            }
            else if (mat.HasProperty("_EmissiveColor"))
            {
                coloresEmisionBase[i] = mat.GetColor("_EmissiveColor");
            }
            else if (mat.HasProperty("emissiveFactor"))
            {
                coloresEmisionBase[i] = mat.GetColor("emissiveFactor");
            }
            else
            {
                coloresEmisionBase[i] = new Color(0.616f, 0.231f, 1f, 1f);
            }
        }
    }

    public void EstablecerIntensidad(float factor)
    {
        Inicializar();
        factorIntensidad = Mathf.Clamp01(factor);
        AplicarEstado(Time.time);
    }

    private void Update()
    {
        if (!inicializado)
        {
            Inicializar();
        }

        AplicarEstado(Time.time);
    }

    private void AplicarEstado(float tiempo)
    {
        float factorActivo = Mathf.Max(0.01f, factorIntensidad);
        float oscilacionY = 1.0f + Mathf.Sin(tiempo * velocidadOscilacionY) * amplitudOscilacionY;
        transform.localScale = new Vector3(
            escalaBase.x,
            escalaBase.y * factorActivo * oscilacionY,
            escalaBase.z);

        float pulso = (0.8f + Mathf.PingPong(tiempo * velocidadPulsoEmision, rangoPulsoEmision)) * factorIntensidad;
        float offsetY = -(tiempo * velocidadScrollTextura) % 1f;

        if (materialesInstancia == null)
        {
            return;
        }

        for (int i = 0; i < materialesInstancia.Length; i++)
        {
            Material mat = materialesInstancia[i];
            if (mat == null) continue;

            Color emision = coloresEmisionBase[i] * pulso;
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.SetColor("_EmissionColor", emision);
            }
            if (mat.HasProperty("_EmissiveColor"))
            {
                mat.SetColor("_EmissiveColor", emision);
            }
            if (mat.HasProperty("emissiveFactor"))
            {
                mat.SetColor("emissiveFactor", emision);
            }

            if (mat.HasProperty("_BaseMap"))
            {
                Vector2 offset = mat.GetTextureOffset("_BaseMap");
                offset.y = offsetY;
                mat.SetTextureOffset("_BaseMap", offset);
            }
            else if (mat.HasProperty("baseColorTexture"))
            {
                Vector2 offset = mat.GetTextureOffset("baseColorTexture");
                offset.y = offsetY;
                mat.SetTextureOffset("baseColorTexture", offset);
            }
        }
    }
}
