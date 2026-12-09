using UnityEngine;

public class LibroFlotanteAnim : MonoBehaviour
{
    public float velocidadFlotacion = 1.4f;
    public float amplitud = 0.28f;
    public float desfase;
    public float velocidadGiroY = 22f;
    public float anguloInclinacion = 8f;
    public float velocidadInclinacion = 1.1f;

    private Vector3 posicionInicial;
    private Quaternion rotacionInicial;

    private void Start()
    {
        posicionInicial = transform.position;
        rotacionInicial = transform.rotation;
    }

    private void Update()
    {
        float t = Time.time;
        Vector3 pos = posicionInicial;
        pos.y = posicionInicial.y + Mathf.Sin(t * velocidadFlotacion + desfase) * amplitud;
        transform.position = pos;

        float giroY = (t * velocidadGiroY) % 360f;
        float inclX = Mathf.Sin(t * velocidadInclinacion + desfase) * anguloInclinacion;
        float inclZ = Mathf.Cos(t * velocidadInclinacion * 0.85f + desfase) * (anguloInclinacion * 0.7f);
        transform.rotation = rotacionInicial * Quaternion.Euler(inclX, giroY, inclZ);
    }
}
