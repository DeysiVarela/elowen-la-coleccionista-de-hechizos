using UnityEngine;
using UnityEngine.InputSystem;

public class SpellZoneDeactivator : MonoBehaviour
{
    public SpellType requiredSpell = SpellType.Light;
    public GameObject[] objectsToDeactivate;
    public GameObject[] objectsToActivate;
    public ParticleSystem effect;
    public AudioClip castSound;

    bool playerInside;
    bool used;
    PlayerSpells spells;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        // Busca los hechizos en el jugador o en su objeto padre.
        spells = other.GetComponent<PlayerSpells>();
        if (spells == null)
            spells = other.GetComponentInParent<PlayerSpells>();
        playerInside = true;
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player")) playerInside = false;
    }

    void Update()
    {
        // Detecta el mismo clic izquierdo que SpellZone mientras el jugador está dentro.
        if (used || !playerInside) return;
        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;

        if (spells == null)
        {
            Debug.LogError("El jugador entró en ZonaLuz, pero no tiene PlayerSpells asignado.", this);
            return;
        }

        if (!spells.Has(requiredSpell))
        {
            Debug.LogWarning("Recoge el cristal del hechizo requerido antes de lanzarlo.", this);
            return;
        }

        if (objectsToDeactivate == null || objectsToDeactivate.Length == 0)
        {
            Debug.LogError("Asigna al menos un objeto para desactivar en SpellZoneDeactivator.", this);
            return;
        }

        if (objectsToActivate == null || objectsToActivate.Length == 0)
        {
            Debug.LogError("Asigna al menos un objeto para activar en SpellZoneDeactivator.", this);
            return;
        }

        used = true;

        if (effect != null) effect.Play();
        if (castSound != null)
            AudioSource.PlayClipAtPoint(castSound, transform.position);

        foreach (GameObject obj in objectsToDeactivate)
        {
            if (obj == null)
            {
                Debug.LogError("Hay una referencia vacía en objectsToDeactivate.", this);
                continue;
            }

            obj.SetActive(false);
        }

        foreach (GameObject obj in objectsToActivate)
        {
            if (obj == null)
            {
                Debug.LogError("Hay una referencia vacía en objectsToActivate.", this);
                continue;
            }

            obj.SetActive(true);
        }
    }
}
