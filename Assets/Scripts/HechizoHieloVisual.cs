using UnityEngine;

public class HechizoHieloVisual : MonoBehaviour
{
    [Header("Movimiento Gélido")]
    public Vector3 velocidadRotacion = new Vector3(180f, 340f, 110f);
    public float frecuenciaPulso = 8f;
    public float amplitudPulso = 0.05f;

    [Header("Partículas de Escarcha")]
    public ParticleSystem particulasEscarcha;
    public int chispasImpacto = 32;

    private Vector3 escalaBase;
    private bool impactoLiberado;

    private void Awake()
    {
        escalaBase = transform.localScale;
        if (particulasEscarcha == null)
        {
            particulasEscarcha = GetComponentInChildren<ParticleSystem>(true);
        }
    }

    private void Update()
    {
        transform.Rotate(velocidadRotacion * Time.deltaTime);

        float pulso = 1.0f + Mathf.Sin(Time.time * frecuenciaPulso) * amplitudPulso;
        transform.localScale = escalaBase * pulso;
    }

    public void LiberarDestelloHelado()
    {
        if (impactoLiberado || !Application.isPlaying || particulasEscarcha == null)
        {
            return;
        }

        impactoLiberado = true;
        Transform psTransform = particulasEscarcha.transform;
        psTransform.SetParent(null, true);

        ParticleSystem.EmissionModule emission = particulasEscarcha.emission;
        emission.rateOverTime = 0f;
        particulasEscarcha.Emit(chispasImpacto);
        particulasEscarcha.Stop(true, ParticleSystemStopBehavior.StopEmitting);

        Destroy(particulasEscarcha.gameObject, 1.2f);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            LiberarDestelloHelado();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        LiberarDestelloHelado();
    }
}
