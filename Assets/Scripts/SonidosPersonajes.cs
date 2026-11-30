
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class SonidosPersonaje : MonoBehaviour
{
    private AudioSource audioSource;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
    }

    public void ReproducirSonido(AudioClip sonido)
    {
        if (sonido != null && audioSource != null)
        {
            audioSource.PlayOneShot(sonido);
        }
    }
}

