using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MenuButtonVisual : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public float escalaHover = 1.05f;
    public float velocidadAnimacion = 12f;
    public Color colorBordeNormal = new Color(0.84f, 0.70f, 0.36f, 0.78f);
    public Color colorBordeHover = new Color(1f, 0.90f, 0.56f, 1f);

    private Vector3 escalaBase = Vector3.one;
    private Vector3 escalaObjetivo = Vector3.one;
    private Outline borde;
    private bool hovered;

    private void Awake()
    {
        escalaBase = transform.localScale;
        escalaObjetivo = escalaBase;
        borde = GetComponent<Outline>();
    }

    private void Update()
    {
        transform.localScale = Vector3.Lerp(transform.localScale, escalaObjetivo, Time.unscaledDeltaTime * velocidadAnimacion);

        if (borde != null)
        {
            Color objetivoBorde = hovered ? colorBordeHover : colorBordeNormal;
            borde.effectColor = Color.Lerp(borde.effectColor, objetivoBorde, Time.unscaledDeltaTime * velocidadAnimacion);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovered = true;
        escalaObjetivo = escalaBase * escalaHover;
        MenuManager.ReproducirSonidoHover();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
        escalaObjetivo = escalaBase;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        transform.localScale = escalaBase * 0.97f;
        MenuManager.ReproducirSonidoClick();
    }
}
