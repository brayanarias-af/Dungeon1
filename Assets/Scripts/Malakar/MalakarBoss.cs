using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

[RequireComponent(typeof(Rigidbody2D), typeof(Animator), typeof(SpriteRenderer))]
public class MalakarBoss : MonoBehaviour, IMalakarDanable
{
    private enum Ataque { Espada, Embestida, Suelo, Magia, Invocar, Combo }

    [Header("Vida y activacion")]
    public int vidaMaxima = 2000;
    public Transform jugador;
    public LayerMask capaJugador;
    public float distanciaActivacion = 9f;
    public Slider barraVida;
    public GameObject panelVida;
    public UnityEvent alMorir;
    public UnityEvent alFaseDos;
    public UnityEvent alFaseTres;

    [Header("Movimiento")]
    public float velocidad = 2f;
    public float velocidadEmbestida = 7f;
    public float duracionEmbestida = 0.8f;
    public float alcanceEspada = 2.2f;
    public float distanciaEmbestida = 5f;
    public Transform limiteIzquierdo;
    public Transform limiteDerecho;
    public bool spriteMiraDerecha = true;

    [Header("Puntos de ataque (colocar a la derecha del boss)")]
    public Transform puntoEspada;
    public Transform puntoMagia;
    public Transform puntoOnda;
    public float radioEspada = 1.4f;
    public float radioSuelo = 2f;

    [Header("Danio base")]
    public int danioEspada = 25;
    public int danioEmbestida = 35;
    public int danioSuelo = 30;
    public int danioMagia = 25;

    [Header("Poderes")]
    public MalakarProyectil proyectilOscuro;
    public MalakarProyectil ondaOscura;
    public MalakarEsqueleto esqueletoPrefab;
    public Transform[] puntosInvocacion;
    public int maxEsqueletos = 3;
    public GameObject efectoInvocacion;
    public GameObject auraFaseDos;
    public GameObject auraFaseTres;
    public GameObject fuegoEspada;
    public Color colorFaseDos = new Color(0.85f, 0.72f, 1f);
    public Color colorFaseTres = new Color(0.9f, 0.45f, 1f);

    [Header("Animacion")]
    public float tiempoMaximoAnimacion = 5f;
    public float pausaEntreAtaques = 1.15f;
    public float tiempoHurt = 0.4f;

    public int VidaActual { get; private set; }
    public int Fase { get; private set; } = 1;
    public bool Muerto { get; private set; }

    private Rigidbody2D cuerpo;
    private Animator anim;
    private SpriteRenderer sprite;
    private Color colorOriginal;
    private float velocidadX, siguienteAtaque, hurtHasta;
    private int direccion = 1, indiceAtaque;
    private bool activo, ocupado, golpeActivo, impactoHecho, finAnimacion;
    private Ataque ataqueActual;
    private string estadoActual;
    private readonly List<MalakarEsqueleto> esqueletos = new List<MalakarEsqueleto>();

    private static readonly Ataque[] fase1 = { Ataque.Espada, Ataque.Embestida, Ataque.Suelo };
    private static readonly Ataque[] fase2 = { Ataque.Espada, Ataque.Magia, Ataque.Invocar, Ataque.Embestida, Ataque.Suelo };
    private static readonly Ataque[] fase3 = { Ataque.Combo, Ataque.Magia, Ataque.Embestida, Ataque.Combo, Ataque.Suelo, Ataque.Invocar };

    private void Awake()
    {
        cuerpo = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        sprite = GetComponent<SpriteRenderer>();
        colorOriginal = sprite.color;
        VidaActual = Mathf.Max(1, vidaMaxima);
        anim.applyRootMotion = false;
        if (barraVida != null) { barraVida.minValue = 0; barraVida.maxValue = VidaActual; barraVida.value = VidaActual; }
        if (panelVida != null) panelVida.SetActive(false);
        if (auraFaseDos != null) auraFaseDos.SetActive(false);
        if (auraFaseTres != null) auraFaseTres.SetActive(false);
        if (fuegoEspada != null) fuegoEspada.SetActive(false);
    }

    private void Start() { Reproducir("IDLE"); }

    private void Update()
    {
        if (Muerto) return;
        if (jugador == null)
        {
            GameObject encontrado = GameObject.FindWithTag("Player");
            if (encontrado != null) jugador = encontrado.transform;
        }
        if (jugador == null || !jugador.gameObject.activeInHierarchy)
        { velocidadX = 0; if (!ocupado) Reproducir("IDLE"); return; }
        if (!activo)
        {
            if (Vector2.Distance(transform.position, jugador.position) > distanciaActivacion) return;
            ActivarCombate();
        }
        if (ocupado) return;
        if (Time.time < hurtHasta) { velocidadX = 0; return; }
        Orientar();
        if (Time.time < siguienteAtaque) { velocidadX = 0; Reproducir("IDLE"); return; }

        Ataque[] secuencia = Fase == 1 ? fase1 : Fase == 2 ? fase2 : fase3;
        Ataque siguiente = secuencia[indiceAtaque % secuencia.Length];
        esqueletos.RemoveAll(e => e == null || e.Muerto);
        if (siguiente == Ataque.Invocar && (esqueletoPrefab == null || esqueletos.Count >= maxEsqueletos)) siguiente = Ataque.Magia;
        if (siguiente == Ataque.Magia && proyectilOscuro == null) siguiente = Ataque.Suelo;
        float distancia = Mathf.Abs(jugador.position.x - transform.position.x);
        float alcance = siguiente == Ataque.Embestida ? distanciaEmbestida : alcanceEspada;
        bool cercano = siguiente == Ataque.Espada || siguiente == Ataque.Combo || siguiente == Ataque.Suelo || siguiente == Ataque.Embestida;
        if (cercano && distancia > alcance)
        {
            velocidadX = direccion * velocidad * (Fase == 1 ? 1f : Fase == 2 ? 1.25f : 1.55f);
            Reproducir("WALK");
            return;
        }
        indiceAtaque++;
        StartCoroutine(EjecutarAtaque(siguiente));
    }

    private void FixedUpdate()
    {
        float vx = Muerto ? 0 : velocidadX;
        if (limiteIzquierdo != null && cuerpo.position.x <= limiteIzquierdo.position.x && vx < 0) vx = 0;
        if (limiteDerecho != null && cuerpo.position.x >= limiteDerecho.position.x && vx > 0) vx = 0;
        cuerpo.linearVelocity = new Vector2(vx, cuerpo.linearVelocity.y);
    }

    public void ActivarCombate()
    {
        if (activo || Muerto) return;
        activo = true;
        siguienteAtaque = Time.time + 0.6f;
        if (panelVida != null) panelVida.SetActive(true);
    }

    private void Orientar()
    {
        if (jugador == null) return;
        float dx = jugador.position.x - transform.position.x;
        if (Mathf.Abs(dx) > 0.05f) direccion = dx > 0 ? 1 : -1;
        sprite.flipX = spriteMiraDerecha ? direccion < 0 : direccion > 0;
    }

    private Vector2 Punto(Transform referencia, Vector2 defecto)
    {
        Vector2 centro = transform.position;
        Vector2 offset = referencia != null ? (Vector2)referencia.position - centro : defecto;
        return centro + new Vector2(offset.x * direccion, offset.y);
    }

    private bool Reproducir(string estado, bool reiniciar = false)
    {
        if (!reiniciar && estadoActual == estado) return true;
        int hash = Animator.StringToHash("Base Layer." + estado);
        if (!anim.HasState(0, hash))
        {
            if (reiniciar || estadoActual != estado) Debug.LogWarning("Malakar: falta el estado " + estado, this);
            estadoActual = estado;
            return false;
        }
        anim.Play(hash, 0, 0f);
        estadoActual = estado;
        return true;
    }

    private IEnumerator EjecutarAtaque(Ataque tipo)
    {
        ocupado = true;
        velocidadX = 0;
        Orientar();
        if (tipo == Ataque.Combo)
        {
            yield return EjecutarGolpe(Ataque.Espada);
            if (!Muerto) { Orientar(); yield return EjecutarGolpe(Ataque.Espada); }
        }
        else
        {
            if (tipo == Ataque.Embestida)
            {
                // Carga primero y ejecuta el espadazo al llegar o agotar el tiempo.
                Reproducir("WALK", true);
                anim.speed = 1.5f;
                float finCarga = Time.time + duracionEmbestida;
                while (!Muerto && jugador != null && jugador.gameObject.activeInHierarchy && Time.time < finCarga)
                {
                    float dx = jugador.position.x - transform.position.x;
                    if (Mathf.Abs(dx) <= alcanceEspada * 0.75f || dx * direccion < 0) break;
                    velocidadX = direccion * velocidadEmbestida * (Fase == 3 ? 1.25f : 1f);
                    yield return null;
                }
                velocidadX = 0;
                Orientar();
            }
            if (!Muerto) yield return EjecutarGolpe(tipo);
        }
        velocidadX = 0;
        ocupado = false;
        siguienteAtaque = Time.time + pausaEntreAtaques * (Fase == 1 ? 1f : Fase == 2 ? 0.75f : 0.45f);
        if (!Muerto) Reproducir("IDLE", true);
    }

    private IEnumerator EjecutarGolpe(Ataque tipo)
    {
        ataqueActual = tipo;
        impactoHecho = false;
        finAnimacion = false;
        string estado = tipo == Ataque.Invocar ? "INVOCAR" : (tipo == Ataque.Magia || tipo == Ataque.Suelo ? "ATTACK_MAGIA" : "ATTACK_ESPADA");
        golpeActivo = true;
        anim.speed = Fase == 1 ? 1f : Fase == 2 ? 1.15f : 1.35f;
        bool existe = Reproducir(estado, true);
        float inicio = Time.time;
        yield return null;
        int hash = Animator.StringToHash("Base Layer." + estado);
        while (!Muerto && !finAnimacion && Time.time - inicio < tiempoMaximoAnimacion)
        {
            float transcurrido = Time.time - inicio;
            var info = anim.GetCurrentAnimatorStateInfo(0);
            bool correcto = existe && info.fullPathHash == hash;
            float progreso = correcto ? info.normalizedTime : transcurrido / 0.8f;
            float momento = tipo == Ataque.Invocar ? 7f / 11f :
                (tipo == Ataque.Magia || tipo == Ataque.Suelo ? 6f / 9f : 5f / 10f);
            if (progreso >= momento + 0.02f && !impactoHecho) ImpactoAnimacion();
            if (progreso >= 1f) break;
            yield return null;
        }
        if (!Muerto && !impactoHecho) ImpactoAnimacion();
        golpeActivo = false;
        velocidadX = 0;
        anim.speed = 1f;
    }

    // Animation Event: colocar en el fotograma donde impacta la espada o sale el poder.
    public void ImpactoAnimacion()
    {
        if (!golpeActivo || impactoHecho || Muerto) return;
        impactoHecho = true;
        velocidadX = 0;
        if (jugador == null || !jugador.gameObject.activeInHierarchy) return;
        float multiplicador = Fase == 1 ? 1f : Fase == 2 ? 1.2f : 1.5f;
        switch (ataqueActual)
        {
            case Ataque.Espada:
            case Ataque.Embestida:
                int baseDanio = ataqueActual == Ataque.Embestida ? danioEmbestida : danioEspada;
                MalakarDanio.Area(Punto(puntoEspada, new Vector2(1.5f, 0.65f)), radioEspada, capaJugador, Mathf.RoundToInt(baseDanio * multiplicador));
                break;
            case Ataque.Suelo:
                int d = Mathf.RoundToInt(danioSuelo * multiplicador);
                if (ondaOscura != null)
                {
                    Vector2 p = Punto(puntoOnda, new Vector2(0.6f, 0.25f));
                    Lanzar(ondaOscura, p, Vector2.right * direccion, d);
                    if (Fase >= 2) Lanzar(ondaOscura, new Vector2(transform.position.x * 2f - p.x, p.y), Vector2.left * direccion, d);
                }
                else MalakarDanio.Area((Vector2)transform.position + Vector2.up * 0.5f, radioSuelo, capaJugador, d);
                break;
            case Ataque.Magia:
                Vector2 origen = Punto(puntoMagia, new Vector2(44f / 32f, 67f / 32f));
                var colJugador = jugador.GetComponentInChildren<Collider2D>();
                Vector2 destino = colJugador != null ? (Vector2)colJugador.bounds.center : (Vector2)jugador.position;
                Vector2 dir = destino - origen;
                if (dir.sqrMagnitude < 0.001f) dir = Vector2.right * direccion;
                int magia = Mathf.RoundToInt(danioMagia * multiplicador);
                Lanzar(proyectilOscuro, origen, dir, magia);
                if (Fase == 3)
                {
                    Lanzar(proyectilOscuro, origen, (Vector2)(Quaternion.Euler(0, 0, 12) * dir), magia);
                    Lanzar(proyectilOscuro, origen, (Vector2)(Quaternion.Euler(0, 0, -12) * dir), magia);
                }
                break;
            case Ataque.Invocar: InvocarEsqueletos(); break;
        }
    }

    public void FinAnimacion() { if (golpeActivo) finAnimacion = true; }

    private void Lanzar(MalakarProyectil prefab, Vector2 origen, Vector2 dir, int danio)
    {
        if (prefab == null) return;
        var poder = Instantiate(prefab, origen, Quaternion.identity);
        poder.Iniciar(dir, danio, capaJugador);
    }

    private void InvocarEsqueletos()
    {
        if (esqueletoPrefab == null) return;
        esqueletos.RemoveAll(e => e == null || e.Muerto);
        int cantidad = Fase == 3 ? 3 : 2;
        for (int i = 0; i < cantidad && esqueletos.Count < maxEsqueletos; i++)
        {
            Vector3 posicion = transform.position + Vector3.right * (i % 2 == 0 ? 2f : -2f);
            if (puntosInvocacion != null && puntosInvocacion.Length > 0 && puntosInvocacion[i % puntosInvocacion.Length] != null)
                posicion = puntosInvocacion[i % puntosInvocacion.Length].position;
            if (efectoInvocacion != null) Destroy(Instantiate(efectoInvocacion, posicion, Quaternion.identity), 2f);
            var e = Instantiate(esqueletoPrefab, posicion, Quaternion.identity);
            e.Iniciar(jugador, capaJugador);
            esqueletos.Add(e);
        }
    }

    public void RecibirDanio(int cantidad)
    {
        if (Muerto || cantidad <= 0) return;
        ActivarCombate();
        VidaActual = Mathf.Max(0, VidaActual - cantidad);
        if (barraVida != null) barraVida.value = VidaActual;
        if (VidaActual == 0) { Morir(); return; }
        float proporcion = (float)VidaActual / Mathf.Max(1, vidaMaxima);
        int nueva = proporcion <= 0.30f ? 3 : proporcion <= 0.70f ? 2 : 1;
        if (nueva != Fase)
        {
            Fase = nueva;
            indiceAtaque = 0;
            sprite.color = Fase == 2 ? colorFaseDos : colorFaseTres;
            if (auraFaseDos != null) auraFaseDos.SetActive(Fase == 2);
            if (auraFaseTres != null) auraFaseTres.SetActive(Fase == 3);
            if (fuegoEspada != null) fuegoEspada.SetActive(Fase == 3);
            if (Fase == 2) alFaseDos?.Invoke(); else alFaseTres?.Invoke();
        }
        if (!ocupado && Time.time >= hurtHasta)
        {
            velocidadX = 0;
            hurtHasta = Time.time + tiempoHurt;
            Reproducir("HURT", true);
        }
    }

    public void TakeDamage(int cantidad) { RecibirDanio(cantidad); }

    private void Morir()
    {
        Muerto = true;
        StopAllCoroutines();
        golpeActivo = false;
        velocidadX = 0;
        cuerpo.linearVelocity = new Vector2(0, cuerpo.linearVelocity.y);
        anim.speed = 1f;
        sprite.color = colorOriginal;
        if (auraFaseDos != null) auraFaseDos.SetActive(false);
        if (auraFaseTres != null) auraFaseTres.SetActive(false);
        if (fuegoEspada != null) fuegoEspada.SetActive(false);
        foreach (var e in esqueletos) if (e != null) e.RecibirDanio(int.MaxValue);
        Reproducir("DEATH", true);
        StartCoroutine(FinalizarMuerte());
    }

    private IEnumerator FinalizarMuerte()
    {
        // Mantiene las colisiones con el piso mientras se reproduce la muerte.
        yield return null;
        float inicio = Time.time;
        int hash = Animator.StringToHash("Base Layer.DEATH");
        while (Time.time - inicio < tiempoMaximoAnimacion)
        {
            var info = anim.GetCurrentAnimatorStateInfo(0);
            if (info.fullPathHash == hash && info.normalizedTime >= 1f) break;
            if (!anim.HasState(0, hash) && Time.time - inicio >= 1f) break;
            yield return null;
        }
        cuerpo.linearVelocity = Vector2.zero;
        cuerpo.simulated = false;
        if (panelVida != null) panelVida.SetActive(false);
        alMorir?.Invoke();
    }

    [ContextMenu("Prueba: recibir 200 de danio")]
    private void PruebaDanio() { if (Application.isPlaying) RecibirDanio(200); }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(Punto(puntoEspada, new Vector2(1.5f, 0.65f)), radioEspada);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, distanciaActivacion);
    }
}
