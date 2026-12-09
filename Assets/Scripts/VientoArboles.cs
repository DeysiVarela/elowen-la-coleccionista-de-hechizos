using UnityEngine;

public class VientoArboles : MonoBehaviour
{
    [Header("Brisa Natural")]
    public float amplitudGradosX = 1.1f;
    public float amplitudGradosZ = 1.2f;
    public float velocidadBrisa = 1.05f;
    public float desfase;

    private Quaternion rotacionInicial;

    private void Start()
    {
        rotacionInicial = transform.localRotation;
        if (Mathf.Approximately(desfase, 0f))
        {
            desfase = (transform.position.x * 0.73f + transform.position.z * 0.41f) % (Mathf.PI * 2f);
        }
    }

    private void Update()
    {
        float t = Time.time * velocidadBrisa + desfase;
        float inclX = Mathf.Sin(t) * amplitudGradosX;
        float inclZ = Mathf.Cos(t * 0.82f + 0.6f) * amplitudGradosZ;
        transform.localRotation = rotacionInicial * Quaternion.Euler(inclX, 0f, inclZ);
    }
}
