using System.Collections;
using UnityEngine;

public class JugadorSalud : MonoBehaviour
{
    [Header("Salud de Elowen")]
    public float vidaMaxima = 100f;
    public float vidaActual = 100f;

    [Header("Puntos de reaparición por zona")]
    public Vector3 respawnZona1 = new Vector3(0f, 0.25f, 0f);
    public Vector3 respawnZona2 = new Vector3(0f, 0.25f, 46.2f);
    public Vector3 respawnZona3 = new Vector3(0f, 2.65f, 99.0f);

    private float alphaFlashDanio;
    private bool reapareciendo;
    private Texture2D texBlanca;

    public float PorcentajeVida => vidaMaxima > 0f ? Mathf.Clamp01(vidaActual / vidaMaxima) : 0f;

    private void Awake()
    {
        vidaActual = vidaMaxima;
        texBlanca = new Texture2D(1, 1);
        texBlanca.SetPixel(0, 0, Color.white);
        texBlanca.Apply();

        GameObject spawn = GameObject.Find("SpawnPoint");
        if (spawn != null)
        {
            respawnZona1 = spawn.transform.position + Vector3.up * 0.15f;
        }
    }

    private void OnDestroy()
    {
        if (texBlanca != null) Destroy(texBlanca);
    }

    private void Update()
    {
        if (alphaFlashDanio > 0f)
        {
            alphaFlashDanio = Mathf.MoveTowards(alphaFlashDanio, 0f, Time.deltaTime * 1.8f);
        }
    }

    public void RecibirDanio(float cantidad)
    {
        if (reapareciendo || cantidad <= 0f) return;

        vidaActual = Mathf.Max(0f, vidaActual - cantidad);
        alphaFlashDanio = 0.42f;

        if (vidaActual <= 0f)
        {
            StartCoroutine(ReaparecerEnZonaActual());
        }
    }

    private IEnumerator ReaparecerEnZonaActual()
    {
        reapareciendo = true;
        alphaFlashDanio = 0.7f;

        Vector3 destino = CalcularRespawnZonaActual(transform.position.z);

        CharacterController cc = GetComponent<CharacterController>();
        bool ccActivo = cc != null && cc.enabled;
        if (cc != null) cc.enabled = false;

        transform.position = destino;
        transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);

        // Restaura salud al 100% conservando todos los hechizos obtenidos en PlayerSpells.
        vidaActual = vidaMaxima;

        yield return new WaitForSeconds(0.08f);

        if (cc != null) cc.enabled = ccActivo;
        reapareciendo = false;
        Debug.Log("Elowen reapareció con 100% de salud al inicio de la zona actual.");
    }

    private Vector3 CalcularRespawnZonaActual(float zActual)
    {
        if (zActual >= 95f) return respawnZona3;
        if (zActual >= 40f) return respawnZona2;
        return respawnZona1;
    }

    private void OnGUI()
    {
        if (alphaFlashDanio <= 0.01f || texBlanca == null) return;

        Color anterior = GUI.color;
        GUI.color = new Color(0.75f, 0.08f, 0.08f, alphaFlashDanio);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), texBlanca);
        GUI.color = anterior;
    }
}
