
using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CamaraJugador : MonoBehaviour
{
    [Header("Jugador")]
    [SerializeField] private Transform jugador;

    [Header("Seguimiento")]
    [SerializeField] private bool seguirHorizontal = true;
    [SerializeField] private bool seguirVertical = true;

    [SerializeField] private float suavizado = 0.18f;
    [SerializeField] private Vector2 desplazamiento =
        new Vector2(0f, 1.5f);

    [Header("Limites del mapa")]
    [SerializeField] private Transform limiteInferiorIzquierdo;
    [SerializeField] private Transform limiteSuperiorDerecho;

    [Header("Configuracion")]
    [SerializeField] private bool ajustarTamanoAutomaticamente = true;

    private Camera camara;
    private Vector3 velocidad;
    private float tamanoOriginal;

    private void Awake()
    {
        camara = GetComponent<Camera>();
        camara.orthographic = true;
        tamanoOriginal = camara.orthographicSize;
    }

    private void LateUpdate()
    {
        if (jugador == null)
        {
            GameObject personaje =
                GameObject.FindGameObjectWithTag("Player");

            if (personaje != null)
                jugador = personaje.transform;
        }

        if (jugador == null)
            return;

        Vector3 destino = transform.position;

        if (seguirHorizontal)
            destino.x = jugador.position.x + desplazamiento.x;

        if (seguirVertical)
            destino.y = jugador.position.y + desplazamiento.y;

        destino = AplicarLimites(destino);

        Vector3 nuevaPosicion = Vector3.SmoothDamp(
            transform.position,
            destino,
            ref velocidad,
            Mathf.Max(0.01f, suavizado)
        );

        nuevaPosicion.z = transform.position.z;

        transform.position = AplicarLimites(nuevaPosicion);
    }

    private Vector3 AplicarLimites(Vector3 posicion)
    {
        if (limiteInferiorIzquierdo == null ||
            limiteSuperiorDerecho == null)
            return posicion;

        float minX = Mathf.Min(
            limiteInferiorIzquierdo.position.x,
            limiteSuperiorDerecho.position.x
        );

        float maxX = Mathf.Max(
            limiteInferiorIzquierdo.position.x,
            limiteSuperiorDerecho.position.x
        );

        float minY = Mathf.Min(
            limiteInferiorIzquierdo.position.y,
            limiteSuperiorDerecho.position.y
        );

        float maxY = Mathf.Max(
            limiteInferiorIzquierdo.position.y,
            limiteSuperiorDerecho.position.y
        );

        float anchoMapa = maxX - minX;
        float altoMapa = maxY - minY;

        if (anchoMapa <= 0f || altoMapa <= 0f)
            return posicion;

        if (ajustarTamanoAutomaticamente)
        {
            float tamanoMaximo = Mathf.Min(
                altoMapa / 2f,
                anchoMapa / (2f * camara.aspect)
            );

            camara.orthographicSize = Mathf.Min(
                tamanoOriginal,
                tamanoMaximo
            );
        }

        float mitadAltura = camara.orthographicSize;
        float mitadAnchura = mitadAltura * camara.aspect;

        float izquierda = minX + mitadAnchura;
        float derecha = maxX - mitadAnchura;

        float inferior = minY + mitadAltura;
        float superior = maxY - mitadAltura;

        posicion.x = izquierda <= derecha
            ? Mathf.Clamp(posicion.x, izquierda, derecha)
            : (minX + maxX) / 2f;

        posicion.y = inferior <= superior
            ? Mathf.Clamp(posicion.y, inferior, superior)
            : (minY + maxY) / 2f;

        return posicion;
    }

    private void OnDrawGizmosSelected()
    {
        if (limiteInferiorIzquierdo == null ||
            limiteSuperiorDerecho == null)
            return;

        Vector3 a = limiteInferiorIzquierdo.position;
        Vector3 b = limiteSuperiorDerecho.position;

        Vector3 centro = (a + b) / 2f;

        Vector3 tamano = new Vector3(
            Mathf.Abs(b.x - a.x),
            Mathf.Abs(b.y - a.y),
            0f
        );

        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(centro, tamano);
    }
}

