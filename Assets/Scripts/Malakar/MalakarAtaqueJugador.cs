using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Adaptador opcional: usar solo si tu ataque actual no llama TakeDamage.
public class MalakarAtaqueJugador : MonoBehaviour
{
    public LayerMask capaEnemigo;
    public Transform puntoAtaque;
    public SpriteRenderer spriteJugador;
    public bool spriteMiraDerecha = true;
    public float alcance = 0.8f;
    public float radio = 0.75f;
    public int danio = 50;
    public float cooldown = 0.25f;
    public bool probarConTeclaT = false;
    private float siguienteAtaque;

    private void Update()
    {
        if (!probarConTeclaT) return;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame) Atacar();
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.T)) Atacar();
#endif
    }

    public void Atacar()
    {
        if (Time.time < siguienteAtaque) return;
        siguienteAtaque = Time.time + cooldown;
        float dir = spriteJugador == null ? (transform.lossyScale.x >= 0 ? 1f : -1f) : (spriteJugador.flipX == spriteMiraDerecha ? -1f : 1f);
        Vector2 centro = transform.position;
        Vector2 offset = puntoAtaque != null ? (Vector2)puntoAtaque.position - centro : new Vector2(alcance, 0);
        Vector2 posicion = centro + new Vector2(Mathf.Abs(offset.x) * dir, offset.y);
        MalakarDanio.Area(posicion, radio, capaEnemigo, danio);
    }

    [ContextMenu("Prueba: atacar")]
    private void Prueba() { if (Application.isPlaying) Atacar(); }
}
