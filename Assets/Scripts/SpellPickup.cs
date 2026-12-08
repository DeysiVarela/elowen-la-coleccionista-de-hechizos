using UnityEngine;

public class SpellPickup : MonoBehaviour
{
    public SpellType spell = SpellType.Ice; // qué hechizo da este cristal
    public AudioClip pickupSound;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        PlayerSpells spells = other.GetComponent<PlayerSpells>();
        if (spells == null) return;

        spells.Learn(spell);

        if (pickupSound != null)
            AudioSource.PlayClipAtPoint(pickupSound, transform.position);

        Destroy(gameObject);
    }
}

