using UnityEngine;

public class HechizoZona2Visual : MonoBehaviour
{
    [Header("Movimiento Procedural")]
    public Vector3 velocidadRotacion = new Vector3(180f, 340f, 110f);
    public Vector3 velocidadContraRotacion = new Vector3(-110f, -220f, 130f);
    public float frecuenciaPulso = 10f;
    public float amplitudPulso = 0.06f;

    [Header("Referencias Opcionales")]
    public Transform[] hijosContraRotacion;
    public ParticleSystem particulasElementales;
    public int chispasImpacto = 28;

    private Vector3 escalaBase;
    private bool impactoLiberado;

    private void Awake()
    {
        escalaBase = transform.localScale;
        if (particulasElementales == null)
        {
            particulasElementales = GetComponentInChildren<ParticleSystem>(true);
        }
    }

    private void Update()
    {
        transform.Rotate(velocidadRotacion * Time.deltaTime);

        float pulso = 1.0f + Mathf.Sin(Time.time * frecuenciaPulso) * amplitudPulso;
        transform.localScale = escalaBase * pulso;

        if (hijosContraRotacion != null)
        {
            for (int i = 0; i < hijosContraRotacion.Length; i++)
            {
                Transform hijo = hijosContraRotacion[i];
                if (hijo == null) continue;
                float signo = (i % 2 == 0) ? 1f : -1f;
                hijo.Rotate(velocidadContraRotacion * signo * Time.deltaTime, Space.Self);
            }
        }
    }

    public void LiberarDestelloImpacto()
    {
        if (impactoLiberado || !Application.isPlaying || particulasElementales == null)
        {
            return;
        }

        impactoLiberado = true;
        Transform psTransform = particulasElementales.transform;
        psTransform.SetParent(null, true);

        ParticleSystem.EmissionModule emission = particulasElementales.emission;
        emission.rateOverTime = 0f;
        particulasElementales.Emit(chispasImpacto);
        particulasElementales.Stop(true, ParticleSystemStopBehavior.StopEmitting);

        Destroy(particulasElementales.gameObject, 1.0f);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            LiberarDestelloImpacto();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        LiberarDestelloImpacto();
    }
}
