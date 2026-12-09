using UnityEngine;

public class CristalCorrupcionObjetivo : MonoBehaviour
{
    public Zona3PurificacionController controlador;
    public int impactosNecesarios = 1;

    private int impactosRecibidos;
    private bool purificado;

    public bool EstaPurificado => purificado || !gameObject.activeInHierarchy;

    public void RecibirHechizoLuz()
    {
        if (purificado)
        {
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
}
