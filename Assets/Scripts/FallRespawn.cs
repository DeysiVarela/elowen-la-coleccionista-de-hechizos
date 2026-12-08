using UnityEngine;
using UnityEngine.SceneManagement;

public class FallRespawn : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        // Reconoce al jugador por su etiqueta o por su controlador.
        bool esJugador = other.CompareTag("Player")
            || other.GetComponentInParent<PlayerController>() != null;

        if (!esJugador) return;

        // Recarga la escena activa para que el jugador vuelva a empezar.
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
