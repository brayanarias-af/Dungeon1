
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PanelDerrota : MonoBehaviour
{
    [Header("Interfaz")]
    public GameObject panelDerrota;
    public Slider barraVidaJugador;

    [Header("Configuracion")]
    public float esperaMuerte = 1.5f;
    public string escenaMenu = "MenuPrincipal";

    private bool vidaInicializada = false;
    private bool derrotaActivada = false;

    private void Awake()
    {
        Time.timeScale = 1f;

        if (panelDerrota != null)
            panelDerrota.SetActive(false);
    }

    private void Update()
    {
        if (barraVidaJugador == null ||
            panelDerrota == null ||
            derrotaActivada)
            return;

        if (barraVidaJugador.value > 0)
            vidaInicializada = true;

        if (vidaInicializada &&
            barraVidaJugador.value <= 0)
        {
            derrotaActivada = true;
            StartCoroutine(MostrarDerrota());
        }
    }

    private IEnumerator MostrarDerrota()
    {
        yield return new WaitForSeconds(esperaMuerte);

        panelDerrota.SetActive(true);
        panelDerrota.transform.SetAsLastSibling();

        Time.timeScale = 0f;
    }

    public void Reintentar()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().name
        );
    }

    public void VolverMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(escenaMenu);
    }
}
