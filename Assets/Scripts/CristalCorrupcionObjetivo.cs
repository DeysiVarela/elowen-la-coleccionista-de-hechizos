using UnityEngine;

public class CristalCorrupcionObjetivo : MonoBehaviour
{
    public Zona3PurificacionController controlador;
    public int impactosNecesarios = 1;

    private int impactosRecibidos;
    private bool purificado;

    private static float tiempoAvisoBloqueoHasta;
    private static string mensajeAvisoActual = "¡Derrota primero a La Parca Sombría para romper el sello de los Cristales!";
    private static Texture2D texAviso;
    private static GUIStyle estiloAviso;

    public bool EstaPurificado => purificado || !gameObject.activeInHierarchy;

    public void NotificarElementoIncorrecto()
    {
        if (purificado) return;

        EnemigoParcaIA parca = FindFirstObjectByType<EnemigoParcaIA>();
        if (parca != null && !parca.EstaMuerto)
        {
            mensajeAvisoActual = "¡Derrota primero a La Parca Sombría para romper el sello de los Cristales!";
        }
        else
        {
            mensajeAvisoActual = "Solo el Hechizo de Luz (tecla 5) puede destruir los Cristales de Corrupción.";
        }
        tiempoAvisoBloqueoHasta = Time.time + 2.8f;
    }

    public void RecibirHechizoLuz()
    {
        if (purificado)
        {
            return;
        }

        // Regla: los Cristales/Torres de Corrupción están sellados hasta derrotar primero a La Parca Sombría.
        EnemigoParcaIA parca = FindFirstObjectByType<EnemigoParcaIA>();
        if (parca != null && !parca.EstaMuerto)
        {
            mensajeAvisoActual = "¡Derrota primero a La Parca Sombría para romper el sello de los Cristales!";
            tiempoAvisoBloqueoHasta = Time.time + 3.0f;
            Debug.Log("Los Cristales están sellados: derrota primero a La Parca Sombría.");
            return;
        }

        impactosRecibidos++;
        if (impactosRecibidos < Mathf.Max(1, impactosNecesarios))
        {
            return;
        }

        purificado = true;
        gameObject.SetActive(false);

        if (controlador != null)
        {
            controlador.NotificarCristalPurificado(this);
        }
    }

    private void OnGUI()
    {
        if (Time.time > tiempoAvisoBloqueoHasta) return;

        // Solo el primer cristal activo dibuja el aviso para no duplicarlo
        if (texAviso == null)
        {
            texAviso = new Texture2D(1, 1);
            texAviso.SetPixel(0, 0, Color.white);
            texAviso.Apply();
        }
        if (estiloAviso == null)
        {
            estiloAviso = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 17,
                fontStyle = FontStyle.Bold
            };
            estiloAviso.normal.textColor = new Color(1f, 0.88f, 0.55f, 1f);
        }

        float w = 540f;
        float h = 42f;
        Rect r = new Rect((Screen.width - w) * 0.5f, 82f, w, h);
        Color prev = GUI.color;
        GUI.color = new Color(0.10f, 0.03f, 0.16f, 0.85f);
        GUI.DrawTexture(r, texAviso);
        GUI.color = Color.white;
        GUI.Label(r, mensajeAvisoActual, estiloAviso);
        GUI.color = prev;
    }
}
