using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class MalakarReceptorJugador : MonoBehaviour, IMalakarDanable
{
    [Header("Desactivar vida propia si ya tienes un sistema de vida")]
    public bool usarVidaPropia = true;
    public int vidaMaxima = 150;
    public float invulnerabilidad = 0.3f;
    public Slider barraVida;
    public UnityEvent<int> alRecibirDanio;
    public UnityEvent alMorir;
    public bool desactivarAlMorir = true;
    public int VidaActual { get; private set; }
    private float siguienteDanio;
    private bool muerto;

    private void Awake()
    {
        VidaActual = Mathf.Max(1, vidaMaxima);
        if (usarVidaPropia && barraVida != null)
        { barraVida.minValue = 0; barraVida.maxValue = VidaActual; barraVida.value = VidaActual; }
    }

    public void RecibirDanio(int cantidad)
    {
        if (muerto || cantidad <= 0 || Time.time < siguienteDanio) return;
        siguienteDanio = Time.time + invulnerabilidad;
        if (!usarVidaPropia) { alRecibirDanio?.Invoke(cantidad); return; }
        VidaActual = Mathf.Max(0, VidaActual - cantidad);
        if (barraVida != null) barraVida.value = VidaActual;
        alRecibirDanio?.Invoke(cantidad);
        if (VidaActual == 0)
        {
            muerto = true;
            alMorir?.Invoke();
            if (desactivarAlMorir) gameObject.SetActive(false);
        }
    }
}
