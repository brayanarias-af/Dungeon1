using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D), typeof(Animator))]
[RequireComponent(typeof(SpriteRenderer))]
public class DungeonJugador : MonoBehaviour, IMalakarDanable
{
    public enum Clase { Caballero, Mago, Paladin, Asesino }
    public Clase clase;
    [Header("Movimiento")]
    public float caminar = 3.5f, correr = 5.5f, salto = 9f;
    public float aceleracion = 28f, frenado = 35f;
    public float toleranciaSuelo = 0.09f, coyote = 0.10f, bufferSalto = 0.12f;
    public LayerMask capaSuelo, capaEnemigo;
    [Header("Combate")]
    public int vidaMaxima = 180;
    public int[] danos = {45,60,85};
    [Range(0f,1f)] public float reduccionBloqueo = .7f;
    public float invulnerabilidad = .4f, pausaAtaque = .12f;
    public float enfriamientoEspecial = 2f;
    public float pixelsPorUnidad = 32f;
    public Slider barraVida;
    public UnityEvent<int> alRecibirDanio;
    public UnityEvent alMorir;
    public int VidaActual { get; private set; }
    public bool Muerto { get; private set; }
    Rigidbody2D rb;
    CapsuleCollider2D col;
    Animator anim;
    SpriteRenderer sr;
    readonly RaycastHit2D[] sueloHits = new RaycastHit2D[12];
    float eje, ultimoSuelo = -999f, saltoHasta = -999f, ignorarSueloHasta;
    float inicioAccion, finAccion, ataqueDisponible, especialDisponible, siguienteDanio;
    float impactoEn;
    bool suelo, rapido, bloqueo, ataqueImpactado;
    int direccion = 1, ataque = -1, ataqueBuffer = -1;
    float bufferHasta;
    string estado = "";
    enum Accion { Libre, Ataque, Herido, Muerto }
    Accion accion;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>(); col = GetComponent<CapsuleCollider2D>();
        anim = GetComponent<Animator>(); sr = GetComponent<SpriteRenderer>();
        VidaActual = Mathf.Max(1, vidaMaxima);
        ActualizarVida();
        if (capaSuelo.value == 0 || capaEnemigo.value == 0) Debug.LogWarning("[DungeonJugador] Revisa las capas Suelo y Enemigo.", this);
        Reproducir("IDLE");
    }
    public void ConfigurarClase(Clase tipo)
    {
        clase = tipo;
        switch (tipo)
        {
            case Clase.Caballero: caminar=3.5f; correr=5.5f; salto=9; vidaMaxima=180; danos=new[]{45,60,85}; reduccionBloqueo=.7f; break;
            case Clase.Mago: caminar=3.2f; correr=5; salto=9; vidaMaxima=120; danos=new[]{35,65,95}; reduccionBloqueo=.5f; break;
            case Clase.Paladin: caminar=2.8f; correr=4.5f; salto=8; vidaMaxima=250; danos=new[]{50,65,90}; reduccionBloqueo=.9f; break;
            case Clase.Asesino: caminar=4.5f; correr=7; salto=11; vidaMaxima=140; danos=new[]{40,55,80}; reduccionBloqueo=.4f; break;
        }
    }
    void LeerEntrada(out bool saltar, out int golpe)
    {
        eje=0; rapido=false; bloqueo=false; saltar=false; golpe=-1;
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k != null)
        {
            eje = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
            rapido=k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
            bloqueo=k.qKey.isPressed; saltar=k.spaceKey.wasPressedThisFrame;
            golpe=k.lKey.wasPressedThisFrame?2:k.kKey.wasPressedThisFrame?1:k.jKey.wasPressedThisFrame?0:-1;
            return;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        eje = (Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0);
        rapido=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
        bloqueo=Input.GetKey(KeyCode.Q); saltar=Input.GetKeyDown(KeyCode.Space);
        golpe=Input.GetKeyDown(KeyCode.L)?2:Input.GetKeyDown(KeyCode.K)?1:Input.GetKeyDown(KeyCode.J)?0:-1;
#endif
    }
    void Update()
    {
        if (Muerto) return;
        LeerEntrada(out bool saltar, out int golpe);
        if (saltar && accion==Accion.Libre && !bloqueo) saltoHasta=Time.time+bufferSalto;
        if (golpe>=0 && suelo && !bloqueo && accion!=Accion.Herido)
        { ataqueBuffer=golpe; bufferHasta=Time.time+.2f; }
        if (accion==Accion.Ataque)
        {
            if (!ataqueImpactado && Time.time>=impactoEn) ImpactoJugador();
            if (Time.time<finAccion) return;
            accion=Accion.Libre; ataqueDisponible=Time.time+pausaAtaque;
        }
        if (accion==Accion.Herido)
        {
            if (Time.time<finAccion) return;
            accion=Accion.Libre;
        }
        if (!bloqueo && Mathf.Abs(eje)>.01f)
        { direccion=eje>0?1:-1; sr.flipX=direccion<0; }
        if (ataqueBuffer>=0 && Time.time>bufferHasta) ataqueBuffer=-1;
        if (suelo && !bloqueo && ataqueBuffer>=0 && Time.time>=ataqueDisponible)
        {
            int n=ataqueBuffer; ataqueBuffer=-1;
            if(n!=2 || Time.time>=especialDisponible) { IniciarAtaque(n); return; }
        }
        if (!suelo)
        {
            float vy=rb.linearVelocity.y;
            Reproducir(vy>.8f?"JUMP_START":vy<-.8f?"JUMP_FALL":"JUMP_TRANSITION");
        }
        else if (bloqueo) Reproducir("BLOCK");
        else if (Mathf.Abs(eje)>.01f) Reproducir(rapido?"RUN":"WALK");
        else Reproducir("IDLE");
    }
    void FixedUpdate()
    {
        if (Muerto) { rb.linearVelocity=new Vector2(0,rb.linearVelocity.y); return; }
        suelo = Time.time>=ignorarSueloHasta && DetectarSuelo();
        if(suelo) ultimoSuelo=Time.time;
        float objetivo=accion==Accion.Libre && !(bloqueo&&suelo)?eje*(rapido?correr:caminar):0;
        Vector2 v=rb.linearVelocity;
        v.x=Mathf.MoveTowards(v.x,objetivo,(Mathf.Abs(objetivo)>.01f?aceleracion:frenado)*Time.fixedDeltaTime);
        if(accion==Accion.Libre && !bloqueo && Time.time<=saltoHasta && Time.time-ultimoSuelo<=coyote)
        {
            v.y=salto; suelo=false; ultimoSuelo=-999f; saltoHasta=-999f;
            ignorarSueloHasta=Time.time+.12f; Reproducir("JUMP_START",true);
        }
        rb.linearVelocity=v;
    }
    bool DetectarSuelo()
    {
        var filtro=new ContactFilter2D(); filtro.SetLayerMask(capaSuelo); filtro.useTriggers=false;
        int n=col.Cast(Vector2.down,filtro,sueloHits,toleranciaSuelo);
        for(int i=0;i<n;i++) if(sueloHits[i].normal.y>.5f) return true;
        return false;
    }
    void Reproducir(string nombre, bool reiniciar=false)
    {
        if(!reiniciar && estado==nombre) return;
        estado=nombre; anim.Play(nombre,0,0f);
    }
    float Duracion(string nombre,float respaldo)
    {
        if(anim.runtimeAnimatorController!=null)
            foreach(var clip in anim.runtimeAnimatorController.animationClips)
                if(clip.name==nombre) return clip.length;
        return respaldo;
    }
    public static int FrameImpacto(Clase tipo,int n)
    {
        if(n==0) return 3;
        if(n==2) return 4;
        if(tipo==Clase.Mago) return 5;
        if(tipo==Clase.Paladin) return 5;
        if(tipo==Clase.Asesino) return 4;
        return 4;
    }
    public static int FpsAtaque(Clase tipo,int n)
    { return tipo==Clase.Asesino?14:tipo==Clase.Paladin?10:12; }
    void IniciarAtaque(int n)
    {
        accion=Accion.Ataque; ataque=n; ataqueImpactado=false;
        inicioAccion=Time.time; string nombre="ATTACK_"+(n+1);
        impactoEn=inicioAccion+FrameImpacto(clase,n)/(float)FpsAtaque(clase,n);
        finAccion=inicioAccion+Duracion(nombre,(n==0?8:n==1?9:11)/(float)FpsAtaque(clase,n));
        if(n==2) especialDisponible=Time.time+enfriamientoEspecial;
        rb.linearVelocity=new Vector2(0,rb.linearVelocity.y);
        Reproducir(nombre,true);
    }
    public void ImpactoJugador()
    {
        if(accion!=Accion.Ataque || ataqueImpactado || ataque<0 || Muerto) return;
        ataqueImpactado=true;
        // Las areas corresponden a la posicion aproximada del efecto dibujado en cada hoja.
        float x=21,y=18,w=48,h=44;
        if(clase==Clase.Caballero && ataque==1){x=5;w=76;}
        if(clase==Clase.Mago && ataque==1){x=36;w=44;y=23;h=33;}
        if(clase==Clase.Mago && ataque==2){x=37;w=36;y=40;h=90;}
        if(clase==Clase.Paladin && ataque==1){x=12;w=90;y=12;h=34;}
        if(clase==Clase.Paladin && ataque==2){x=34;w=40;y=43;h=90;}
        if(clase==Clase.Asesino && ataque>0){x=33;w=54;y=19;h=43;}
        float ppu=Mathf.Max(1,pixelsPorUnidad);
        Vector2 centro=transform.TransformPoint(new Vector3(direccion*x/ppu,y/ppu,0));
        Vector2 size=new Vector2(w/ppu*Mathf.Abs(transform.lossyScale.x),h/ppu*Mathf.Abs(transform.lossyScale.y));
        int dano=danos!=null && ataque<danos.Length?danos[ataque]:40;
        var golpeados=new System.Collections.Generic.HashSet<IMalakarDanable>();
        foreach(var c in Physics2D.OverlapBoxAll(centro,size,0,capaEnemigo))
        {
            var enemigo=c.GetComponentInParent<IMalakarDanable>();
            if(enemigo!=null && !ReferenceEquals(enemigo,this) && golpeados.Add(enemigo)) enemigo.RecibirDanio(dano);
        }
    }
    public void RecibirDanio(int cantidad)
    {
        if(Muerto || cantidad<=0 || Time.time<siguienteDanio) return;
        bool protegido=bloqueo && suelo && accion==Accion.Libre;
        int real=protegido?Mathf.Max(1,Mathf.RoundToInt(cantidad*(1-reduccionBloqueo))):cantidad;
        siguienteDanio=Time.time+invulnerabilidad; VidaActual=Mathf.Max(0,VidaActual-real);
        GetComponent<EfectoDanio>()?.ActivarEfecto();
        Camera.main?.GetComponent<CamaraJugador>()
            ?.Vibrar(0.15f, 0.20f);
        ActualizarVida(); ataqueBuffer=-1; saltoHasta=-999f;
        if(VidaActual==0)
        {
            Muerto=true; accion=Accion.Muerto; rb.linearVelocity=new Vector2(0,rb.linearVelocity.y);
            Reproducir("DEATH",true); alRecibirDanio?.Invoke(real); alMorir?.Invoke(); return;
        }
        if(!protegido)
        { accion=Accion.Herido; finAccion=Time.time+Duracion("HURT",.5f); Reproducir("HURT",true); }
        alRecibirDanio?.Invoke(real);
    }
    void ActualizarVida()
    {
        if(barraVida==null) return;
        barraVida.minValue=0; barraVida.maxValue=vidaMaxima; barraVida.value=VidaActual;
    }
    public void AsignarBarra(Slider barra) { barraVida=barra; ActualizarVida(); }
}
