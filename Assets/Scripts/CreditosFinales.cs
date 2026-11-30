
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(CanvasGroup))]
public class CreditosFinales : MonoBehaviour
{
    [Header("Configuracion")]
    public string escenaMenu = "MenuPrincipal";
    public float duracionEntrada = 2f;
    public float duracionSalida = 1f;

    private CanvasGroup grupo;
    private bool cambiandoEscena;

    private void Awake()
    {
        Time.timeScale = 1f;

        grupo = GetComponent<CanvasGroup>();
        grupo.alpha = 0f;
        grupo.interactable = false;
        grupo.blocksRaycasts = false;
    }

    private IEnumerator Start()
    {
        yield return Desvanecer(1f, duracionEntrada);

        grupo.interactable = true;
        grupo.blocksRaycasts = true;
    }

    public void VolverMenu()
    {
        if (cambiandoEscena)
            return;

        if (!Application.CanStreamedLevelBeLoaded(escenaMenu))
        {
            Debug.LogError("No existe la escena: " + escenaMenu);
            return;
        }

        cambiandoEscena = true;
        StartCoroutine(Regresar());
    }

    private IEnumerator Regresar()
    {
        grupo.interactable = false;
        grupo.blocksRaycasts = false;

        yield return Desvanecer(0f, duracionSalida);

        SceneManager.LoadScene(escenaMenu);
    }

    private IEnumerator Desvanecer(float destino, float duracion)
    {
        float inicio = grupo.alpha;
        float tiempo = 0f;

        while (tiempo < duracion)
        {
            tiempo += Time.unscaledDeltaTime;

            grupo.alpha = Mathf.Lerp(
                inicio,
                destino,
                tiempo / duracion
            );

            yield return null;
        }

        grupo.alpha = destino;
    }
}
