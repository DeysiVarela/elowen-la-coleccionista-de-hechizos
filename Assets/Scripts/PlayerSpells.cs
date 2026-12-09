using UnityEngine;

// Los hechizos del juego (Ice=0, Plants=1, Light=2 se conservan por compatibilidad con SampleScene)
public enum SpellType { Ice = 0, Plants = 1, Light = 2, Fire = 3, Wind = 4 }

public class PlayerSpells : MonoBehaviour
{
    [Header("Hechizos iniciales (desbloqueados desde el comienzo)")]
    public bool hasFire = true;
    public bool hasWind = true;

    [Header("Hechizos coleccionables por zona")]
    public bool hasIce = false;
    public bool hasPlants = false;
    public bool hasLight = false;

    [Header("Hechizo activo en el báculo")]
    public SpellType activeSpell = SpellType.Fire;

    private void Awake()
    {
        hasFire = true;
        hasWind = true;
        if (!Has(activeSpell))
        {
            activeSpell = SpellType.Fire;
        }
    }

    // Pregunta si el jugador ya aprendió un hechizo
    public bool Has(SpellType spell)
    {
        switch (spell)
        {
            case SpellType.Fire: return hasFire;
            case SpellType.Wind: return hasWind;
            case SpellType.Ice: return hasIce;
            case SpellType.Plants: return hasPlants;
            case SpellType.Light: return hasLight;
            default: return false;
        }
    }

    // Marca un hechizo como aprendido y lo selecciona automáticamente
    public void Learn(SpellType spell)
    {
        switch (spell)
        {
            case SpellType.Fire: hasFire = true; break;
            case SpellType.Wind: hasWind = true; break;
            case SpellType.Ice: hasIce = true; break;
            case SpellType.Plants: hasPlants = true; break;
            case SpellType.Light: hasLight = true; break;
        }

        activeSpell = spell;
    }

    public bool Select(SpellType spell)
    {
        if (!Has(spell)) return false;
        activeSpell = spell;
        return true;
    }
}
