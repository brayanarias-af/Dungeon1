using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class DungeonAudioPersonaje : MonoBehaviour
{
    private AudioSource fuente;

    private void Awake()
    {
        fuente = GetComponent<AudioSource>();
    }

    public void ReproducirAudioDungeon(AudioClip clip)
    {
        if (fuente != null && clip != null)
            fuente.PlayOneShot(clip);
    }
}
