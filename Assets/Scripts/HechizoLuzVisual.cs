using UnityEngine;

public class HechizoLuzVisual : MonoBehaviour
{
    public Vector3 velocidadRotacion = new Vector3(180f, 360f, 90f);

    private void Update()
    {
        transform.Rotate(velocidadRotacion * Time.deltaTime);
    }
}
