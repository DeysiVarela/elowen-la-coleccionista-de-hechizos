using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelGoal : MonoBehaviour
{
    private const string MenuSceneName = "MenuPrincipal";

    public AudioClip victorySound;
    bool reached;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || reached) return;

        reached = true;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        PlayerController playerController = other.GetComponent<PlayerController>();
        if (playerController != null)
            playerController.enabled = false;

        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            ThirdPersonCamera cameraController = mainCamera.GetComponent<ThirdPersonCamera>();
            if (cameraController != null)
                cameraController.enabled = false;
        }

        if (victorySound != null)
            AudioSource.PlayClipAtPoint(victorySound, transform.position);
    }

    void OnGUI()
    {
        if (!reached) return;

        float panelWidth = Mathf.Min(440f, Mathf.Max(280f, Screen.width - 32f));
        float panelHeight = 280f;
        Rect panel = new Rect(
            (Screen.width - panelWidth) / 2f,
            (Screen.height - panelHeight) / 2f,
            panelWidth,
            panelHeight);

        Color colorAnterior = GUI.color;
        GUI.color = new Color(0.08f, 0.14f, 0.10f, 0.96f);
        GUI.Box(panel, GUIContent.none);
        GUI.color = colorAnterior;

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 34;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.MiddleCenter;
        titleStyle.normal.textColor = Color.white;

        GUIStyle messageStyle = new GUIStyle(GUI.skin.label);
        messageStyle.fontSize = 20;
        messageStyle.alignment = TextAnchor.MiddleCenter;
        messageStyle.normal.textColor = Color.white;

        GUI.Label(
            new Rect(panel.x + 20f, panel.y + 24f, panel.width - 40f, 54f),
            "¡Victoria!",
            titleStyle);
        GUI.Label(
            new Rect(panel.x + 20f, panel.y + 82f, panel.width - 40f, 40f),
            "¡Zona completada!",
            messageStyle);

        float buttonWidth = panel.width - 64f;
        float buttonX = panel.x + 32f;
        if (GUI.Button(new Rect(buttonX, panel.y + 142f, buttonWidth, 44f), "Reiniciar"))
            Reiniciar();

        if (GUI.Button(new Rect(buttonX, panel.y + 202f, buttonWidth, 44f), "Menú"))
            IrAlMenu();
    }

    public void Reiniciar()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void IrAlMenu()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string rutaEscena = SceneUtility.GetScenePathByBuildIndex(i);
            string nombreEscena = System.IO.Path.GetFileNameWithoutExtension(rutaEscena);

            if (nombreEscena == MenuSceneName)
            {
                SceneManager.LoadScene(MenuSceneName);
                return;
            }
        }

        // Si el menú no está en Build Settings, vuelve a cargar el nivel actual.
        Reiniciar();
    }
}