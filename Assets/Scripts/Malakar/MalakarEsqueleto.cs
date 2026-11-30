using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer), typeof(Animator))]
public class MalakarEsqueleto : MonoBehaviour, IMalakarDanable
{
    public int vida = 100;
    public int danio = 12;
    public float velocidad = 2.1f;
    public float alcance = 0.8f;
    public float radioAtaque = 0.65f;
    public float tiempoImpacto = 4f / 12f;
    public float pausaAtaque = 0.65f;
    public float tiempoSpawn = 1f;
    public float tiempoHurt = 4f / 12f;
    public float tiempoMuerte = 1f;
    public bool spriteMiraDerecha = true;
    public bool Muerto { get; private set; }
    private Transform jugador;
    private LayerMask capaJugador;
    private Rigidbody2D cuerpo;
    private SpriteRenderer sprite;
    private Animator anim;
    private int direccion = 1;
    private float velocidadX;
    private bool atacando, impactoHecho, apareciendo, herido;
    private string estado;

    private void Awake()
    {
        cuerpo = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        if (anim != null) anim.applyRootMotion = false;
    }

    private void Start()
    {
        StartCoroutine(Aparecer());
    }

    private IEnumerator Aparecer()
    {
        apareciendo = true;
        velocidadX = 0;
        Reproducir("SPAWN", true);
        yield return new WaitForSeconds(tiempoSpawn);
        apareciendo = false;
        Reproducir("IDLE", true);
    }

    public void Iniciar(Transform objetivo, LayerMask capa)
    {
        jugador = objetivo;
        capaJugador = capa;
    }

    private void Update()
    {
        if (Muerto || atacando || apareciendo || herido) return;
        if (jugador == null || !jugador.gameObject.activeInHierarchy)
        { velocidadX = 0; Reproducir("IDLE"); return; }
        float dx = jugador.position.x - transform.position.x;
        if (Mathf.Abs(dx) > 0.05f) direccion = dx > 0 ? 1 : -1;
        sprite.flipX = spriteMiraDerecha ? direccion < 0 : direccion > 0;
        if (Mathf.Abs(dx) > alcance)
        { velocidadX = direccion * velocidad; Reproducir("WALK"); }
        else
        { velocidadX = 0; StartCoroutine(Atacar()); }
    }

    private void FixedUpdate()
    { cuerpo.linearVelocity = new Vector2(Muerto ? 0 : velocidadX, cuerpo.linearVelocity.y); }

    private void Reproducir(string nombre, bool reiniciar = false)
    {
        if (anim == null || (!reiniciar && estado == nombre)) return;
        int hash = Animator.StringToHash("Base Layer." + nombre);
        if (anim.HasState(0, hash)) anim.Play(hash, 0, 0f);
        estado = nombre;
    }

    private IEnumerator Atacar()
    {
        atacando = true;
        impactoHecho = false;
        Reproducir("ATTACK", true);
        yield return new WaitForSeconds(tiempoImpacto);
        ImpactoEsqueleto();
        yield return new WaitForSeconds(Mathf.Max(0, 8f / 12f - tiempoImpacto));
        Reproducir("IDLE", true);
        yield return new WaitForSeconds(pausaAtaque);
        atacando = false;
    }

    public void ImpactoEsqueleto()
    {
        if (Muerto || !atacando || impactoHecho) return;
        impactoHecho = true;
        Vector2 punto = (Vector2)transform.position + Vector2.right * direccion * alcance + Vector2.up * 0.45f;
        MalakarDanio.Area(punto, radioAtaque, capaJugador, danio);
    }

    public void RecibirDanio(int cantidad)
    {
        if (Muerto || cantidad <= 0) return;
        vida = Mathf.Max(0, vida - cantidad);
        if (vida > 0)
        {
            if (!atacando && !apareciendo && !herido) StartCoroutine(ReaccionDanio());
            return;
        }
        Muerto = true;
        StopAllCoroutines();
        velocidadX = 0;
        cuerpo.linearVelocity = new Vector2(0, cuerpo.linearVelocity.y);
        Reproducir("DEATH", true);
        Destroy(gameObject, tiempoMuerte);
    }

    private IEnumerator ReaccionDanio()
    {
        herido = true;
        velocidadX = 0;
        Reproducir("HURT", true);
        yield return new WaitForSeconds(tiempoHurt);
        herido = false;
        Reproducir("IDLE", true);
    }

    public void TakeDamage(int cantidad) { RecibirDanio(cantidad); }
}
