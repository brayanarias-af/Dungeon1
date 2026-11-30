
using UnityEngine;
using UnityEngine.EventSystems;

public class SonidoBoton : MonoBehaviour,
    IPointerEnterHandler,
    IPointerClickHandler
{
    [Header("Configuracion de audio")]
    public AudioSource fuenteAudio;

    public AudioClip sonidoHover;
    public AudioClip sonidoClick;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (fuenteAudio != null && sonidoHover != null)
        {
            fuenteAudio.PlayOneShot(sonidoHover);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        if (fuenteAudio != null && sonidoClick != null)
        {
            fuenteAudio.PlayOneShot(sonidoClick);
        }
    }
}
