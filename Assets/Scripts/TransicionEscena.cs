
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TransicionEscena : MonoBehaviour
{
    [Header("Panel de transicion")]
    public CanvasGroup panelTransicion;

    [Header("Configuracion")]
    public string siguienteEscena = "TerceraEscena";
    public float esperaMuerte = 2f;
    public float duracionTransicion = 1.5f;

    private bool transicionActiva;

    private void Awake()
    {
        if (panelTransicion != null)
        {
            panelTransicion.alpha = 0f;
            panelTransicion.interactable = false;
            panelTransicion.blocksRaycasts = false;
            panelTransicion.gameObject.SetActive(false);
        }
    }

    public void IniciarTransicion()
    {
        if (transicionActiva)
            return;

        if (!Application.CanStreamedLevelBeLoaded(
            siguienteEscena))
        {
            Debug.LogError(
                "La escena no esta disponible: " +
                siguienteEscena
            );

            return;
        }

        transicionActiva = true;

        StartCoroutine(CambiarEscena());
    }

    private IEnumerator CambiarEscena()
    {
        yield return new WaitForSeconds(esperaMuerte);

        if (panelTransicion != null)
        {
            panelTransicion.gameObject.SetActive(true);

            panelTransicion.transform.SetAsLastSibling();

            panelTransicion.blocksRaycasts = true;

            float tiempo = 0f;

            while (tiempo < duracionTransicion)
            {
                tiempo += Time.unscaledDeltaTime;

                panelTransicion.alpha =
                    Mathf.Clamp01(
                        tiempo / duracionTransicion
                    );

                yield return null;
            }

            panelTransicion.alpha = 1f;
        }

        Time.timeScale = 1f;

        SceneManager.LoadScene(siguienteEscena);
    }

    [ContextMenu("Probar transicion")]
    public void ProbarTransicion()
    {
        if (Application.isPlaying)
            IniciarTransicion();
    }
}
