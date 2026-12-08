using UnityEngine;

// Los tres hechizos del juego
public enum SpellType { Ice, Plants, Light }

public class PlayerSpells : MonoBehaviour
{
    public bool hasIce = false;
    public bool hasPlants = false;
    public bool hasLight = false;

    // Pregunta si el jugador ya aprendió un hechizo
    public bool Has(SpellType spell)
    {
        if (spell == SpellType.Ice) return hasIce;
        if (spell == SpellType.Plants) return hasPlants;
        if (spell == SpellType.Light) return hasLight;
        return false;
    }

    // Marca un hechizo como aprendido
    public void Learn(SpellType spell)
    {
        if (spell == SpellType.Ice) hasIce = true;
        if (spell == SpellType.Plants) hasPlants = true;
        if (spell == SpellType.Light) hasLight = true;
    }
}
