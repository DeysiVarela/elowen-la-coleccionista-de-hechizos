using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class SpellZone : MonoBehaviour
{
    public SpellType requiredSpell = SpellType.Plants;
    public GameObject[] objectsToActivate; // lo que aparece al lanzar el hechizo
    public ParticleSystem effect;
    public AudioClip castSound;
    public float growTime = 1f;

    bool playerInside;
    bool used;
    PlayerSpells spells;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        spells = other.GetComponent<PlayerSpells>();
        playerInside = true;
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player")) playerInside = false;
    }

    void Update()
    {
        // Solo funciona si el jugador está dentro, tiene el hechizo y no se usó antes
        if (used || !playerInside || spells == null || !spells.Has(requiredSpell)) return;

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            used = true;

            if (effect != null) effect.Play();
            if (castSound != null)
                AudioSource.PlayClipAtPoint(castSound, transform.position);

            foreach (GameObject obj in objectsToActivate)
                StartCoroutine(Grow(obj));
        }
    }

    // Hace crecer el objeto poco a poco, de tamaño cero a su tamaño final
    IEnumerator Grow(GameObject obj)
    {
        Vector3 finalScale = obj.transform.localScale;
        obj.transform.localScale = Vector3.zero;
        obj.SetActive(true);

        float t = 0f;
        while (t < growTime)
        {
            t += Time.deltaTime;
            obj.transform.localScale = Vector3.Lerp(Vector3.zero, finalScale, t / growTime);
            yield return null;
        }
        obj.transform.localScale = finalScale;
    }
}
