using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class DungeonAudioMalakar : MonoBehaviour
{
    public AudioClip cambioFase;
    public AudioClip embestida;
    public AudioClip impactoOrbe;
    public bool reproducirImpactoAlAparecer;
    private AudioSource fuente;
    private MalakarBoss boss;

    private void Awake()
    {
        fuente = GetComponent<AudioSource>();
        boss = GetComponent<MalakarBoss>();
        if (boss != null)
        {
            boss.alFaseDos?.AddListener(SonidoFase);
            boss.alFaseTres?.AddListener(SonidoFase);
        }
    }

    private void Start()
    {
        if (!reproducirImpactoAlAparecer || impactoOrbe == null) return;
        // El efecto visual puede destruirse antes de que termine el audio.
        var objeto = new GameObject("AudioImpactoMalakar");
        objeto.transform.position = transform.position;
        var audio = objeto.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.spatialBlend = 0f;
        audio.reverbZoneMix = 0f;
        audio.outputAudioMixerGroup = fuente.outputAudioMixerGroup;
        audio.volume = fuente.volume;
        audio.clip = impactoOrbe;
        audio.Play();
        Destroy(objeto, impactoOrbe.length + 0.1f);
    }

    public void SonidoFase() { Reproducir(cambioFase); }
    public void SonidoEmbestida() { Reproducir(embestida); }

    private void Reproducir(AudioClip clip)
    {
        if (fuente != null && clip != null) fuente.PlayOneShot(clip);
    }

    private void OnDestroy()
    {
        if (boss == null) return;
        boss.alFaseDos?.RemoveListener(SonidoFase);
        boss.alFaseTres?.RemoveListener(SonidoFase);
    }
}
