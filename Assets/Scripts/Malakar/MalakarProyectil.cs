using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class MalakarProyectil : MonoBehaviour
{
    public float velocidad = 5f;
    public float duracion = 4f;
    public LayerMask capasObstaculos;
    public bool rotarConDireccion = true;
    public GameObject efectoImpacto;
    public float duracionImpacto = 0.5f;
    private int danio;
    private LayerMask capaJugador;
    private bool usado, iniciado;
    private Rigidbody2D cuerpo;

    private void Awake()
    {
        cuerpo = GetComponent<Rigidbody2D>();
        cuerpo.gravityScale = 0;
        var col = GetComponent<Collider2D>();
        if (col == null) col = gameObject.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
    }

    public void Iniciar(Vector2 direccion, int cantidad, LayerMask objetivo)
    {
        danio = cantidad;
        capaJugador = objetivo;
        iniciado = true;
        Vector2 dir = direccion.normalized;
        if (dir.sqrMagnitude < 0.01f) dir = Vector2.right;
        if (rotarConDireccion) transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        else
        {
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null) sr.flipX = dir.x < 0;
        }
        cuerpo.linearVelocity = dir * velocidad;
        Destroy(gameObject, duracion);
    }

    private void MostrarImpacto()
    {
        if (efectoImpacto != null)
            Destroy(Instantiate(efectoImpacto, transform.position, Quaternion.identity), duracionImpacto);
    }

    private void OnTriggerEnter2D(Collider2D otro)
    {
        if (!iniciado || usado) return;
        int bit = 1 << otro.gameObject.layer;
        if ((capaJugador.value & bit) != 0)
        {
            var objetivo = otro.GetComponentInParent<IMalakarDanable>();
            if (objetivo == null) return;
            usado = true;
            objetivo.RecibirDanio(danio);
            MostrarImpacto();
            Destroy(gameObject);
        }
        else if (!otro.isTrigger && (capasObstaculos.value & bit) != 0)
        {
            usado = true;
            MostrarImpacto();
            Destroy(gameObject);
        }
    }
}
