
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DungeonGeneradorSeleccion : MonoBehaviour
{
    [Header("Personajes")]
    public GameObject[] personajes = new GameObject[4];
    public Transform puntoJugador;

    [Header("Interfaz del jugador")]
    public Slider barraVidaJugador;
    public TMP_Text nombreJugador;

    [Header("Modo de prueba")]
    [Range(-1, 3)]
    public int personajePrueba = -1;

    void Start()
    {
        GameObject existente =
            GameObject.FindGameObjectWithTag("Player");

        if (existente != null)
        {
            Conectar(existente);
            return;
        }

        int indice = personajePrueba >= 0
            ? personajePrueba
            : PlayerPrefs.GetInt("PersonajeSeleccionado", -1);

        if (puntoJugador == null ||
            personajes == null ||
            indice < 0 ||
            indice >= personajes.Length ||
            personajes[indice] == null)
        {
            Debug.LogError("No se pudo generar el personaje.");
            return;
        }

        GameObject jugador = Instantiate(
            personajes[indice],
            puntoJugador.position,
            puntoJugador.rotation
        );

        jugador.tag = "Player";

        Conectar(jugador);
    }

    void Conectar(GameObject jugador)
    {
        DungeonJugador control =
            jugador.GetComponent<DungeonJugador>();

        if (control == null)
            return;

        if (barraVidaJugador != null)
        {
            control.AsignarBarra(barraVidaJugador);
        }

        if (nombreJugador != null)
        {
            switch (control.clase)
            {
                case DungeonJugador.Clase.Caballero:
                    nombreJugador.text = "CABALLERO";
                    break;

                case DungeonJugador.Clase.Mago:
                    nombreJugador.text = "MAGO";
                    break;

                case DungeonJugador.Clase.Paladin:
                    nombreJugador.text = "PALADÍN";
                    break;

                case DungeonJugador.Clase.Asesino:
                    nombreJugador.text = "ASESINO";
                    break;
            }
        }
    }
}
