
using System.Collections;
using UnityEngine;

public class EfectoDanio : MonoBehaviour
{
    [Header("Configuracion visual")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    [SerializeField] private Color colorDanio =
        new Color(1f, 0.3f, 0.3f, 1f);

    [SerializeField] private float duracionDestello = 0.12f;

    [SerializeField] private int cantidadDestellos = 2;

    private Color colorOriginal;
    private Coroutine rutinaDanio;

    private void Awake()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer =
                GetComponentInChildren<SpriteRenderer>();
        }

        if (spriteRenderer != null)
            colorOriginal = spriteRenderer.color;
    }

    public void ActivarEfecto()
    {
        if (spriteRenderer == null ||
            !isActiveAndEnabled)
            return;

        if (rutinaDanio != null)
        {
            StopCoroutine(rutinaDanio);
        }
        else
        {
            colorOriginal = spriteRenderer.color;
        }

        rutinaDanio = StartCoroutine(Destello());
    }

    private IEnumerator Destello()
    {
        Color colorTemporal = colorDanio;
        colorTemporal.a = colorOriginal.a;

        for (int i = 0; i < cantidadDestellos; i++)
        {
            spriteRenderer.color = colorTemporal;

            yield return new WaitForSeconds(
                duracionDestello
            );

            spriteRenderer.color = colorOriginal;

            yield return new WaitForSeconds(
                duracionDestello
            );
        }

        rutinaDanio = null;
    }

    private void OnDisable()
    {
        if (rutinaDanio != null)
        {
            StopCoroutine(rutinaDanio);

            if (spriteRenderer != null)
                spriteRenderer.color = colorOriginal;

            rutinaDanio = null;
        }
    }

    [ContextMenu("Probar efecto de danio")]
    public void ProbarEfecto()
    {
        if (Application.isPlaying)
            ActivarEfecto();
    }
}

