using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuManager : MonoBehaviour
{
    void Awake()
    {
        // En el menu el cursor debe estar visible y poder moverse libremente.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Jugar()
    {
        // Carga el nivel principal del juego.
        SceneManager.LoadScene("SampleScene");
    }

    public void Salir()
    {
        // Cierra el juego compilado. En el editor no cierra Unity.
        Application.Quit();
    }
}
