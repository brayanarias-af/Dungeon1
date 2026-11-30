
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class FinalAltar : MonoBehaviour
{
    [Header("Altar sagrado")]
    public GameObject calizApagado;
    public GameObject calizEncendido;
    public GameObject luzSagrada;
    public GameObject resplandorSuelo;

    [Header("Audio opcional")]
    public AudioSource fuenteAudio;
    public AudioClip sonidoEncendido;

    [Header("Transicion")]
    public CanvasGroup panelTransicion;
    public string escenaCreditos = "Creditos";

    [Header("Tiempos de la cinematica")]
    public float esperaEncendido = 1f;
    public float duracionLuz = 1.5f;
    public float esperaCreditos = 4f;
    public float duracionTransicion = 2f;

    private bool activado;

    private void Awake()
    {
        if (calizApagado != null)
            calizApagado.SetActive(true);

        if (calizEncendido != null)
            calizEncendido.SetActive(false);

        if (luzSagrada != null)
            luzSagrada.SetActive(false);

        if (resplandorSuelo != null)
            resplandorSuelo.SetActive(false);

        if (panelTransicion != null)
        {
            panelTransicion.alpha = 0f;
            panelTransicion.blocksRaycasts = false;
            panelTransicion.gameObject.SetActive(false);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (activado)
            return;

        DungeonJugador jugador =
            other.GetComponentInParent<DungeonJugador>();

        if (jugador == null || jugador.Muerto)
            return;

        activado = true;

        StartCoroutine(SecuenciaFinal(jugador));
    }

    private IEnumerator SecuenciaFinal(
        DungeonJugador jugador)
    {
        jugador.enabled = false;

        Rigidbody2D rb =
            jugador.GetComponent<Rigidbody2D>();

        Animator anim =
            jugador.GetComponent<Animator>();

        SpriteRenderer sprite =
            jugador.GetComponent<SpriteRenderer>();

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }

        if (sprite != null)
        {
            sprite.flipX = false;
        }

        if (anim != null)
        {
            anim.Play("IDLE", 0, 0f);
        }

        yield return new WaitForSecondsRealtime(
            esperaEncendido
        );

        if (calizApagado != null)
            calizApagado.SetActive(false);

        if (calizEncendido != null)
            calizEncendido.SetActive(true);

        if (resplandorSuelo != null)
            resplandorSuelo.SetActive(true);

        if (fuenteAudio != null &&
            sonidoEncendido != null)
        {
            fuenteAudio.PlayOneShot(sonidoEncendido);
        }

        if (luzSagrada != null)
        {
            Vector3 escalaFinal =
                luzSagrada.transform.localScale;

            luzSagrada.transform.localScale =
                escalaFinal * 0.05f;

            luzSagrada.SetActive(true);

            float tiempo = 0f;

            while (tiempo < duracionLuz)
            {
                tiempo += Time.unscaledDeltaTime;

                float progreso = Mathf.Clamp01(
                    tiempo / duracionLuz
                );

                luzSagrada.transform.localScale =
                    Vector3.Lerp(
                        escalaFinal * 0.05f,
                        escalaFinal,
                        progreso
                    );

                yield return null;
            }

            luzSagrada.transform.localScale =
                escalaFinal;
        }

        yield return new WaitForSecondsRealtime(
            esperaCreditos
        );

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

        SceneManager.LoadScene(escenaCreditos);
    }
}

