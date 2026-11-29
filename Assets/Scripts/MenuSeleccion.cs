using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class MenuSeleccion : MonoBehaviour
{
    [Header("Tarjetas de personajes")]
    public Image[] tarjetas;

    [Header("Sprites de tarjetas")]
    public Sprite tarjetaNormal;
    public Sprite tarjetaSeleccionada;

    [Header("Panel de descripcion")]
    public GameObject panelDescripcion;
    public TMP_Text nombrePersonaje;
    public TMP_Text descripcionPersonaje;

    [Header("Botones")]
    public Button botonContinuar;

    private int personajeSeleccionado = -1;
    private int personajeHover = -1;

    private string[] nombres =
    {
        "Caballero",
        "Mago",
        "Paladín",
        "Asesino"
    };

    private string[] descripciones =
    {
        "Un guerrero equilibrado y resistente, experto en combate cuerpo a cuerpo.",

        "Un maestro de la magia capaz de realizar poderosos ataques a distancia.",

        "Un guerrero sagrado con gran resistencia y excelentes habilidades defensivas.",

        "Un combatiente veloz y sigiloso, especializado en ataques rápidos y precisos."
    };

    private void Start()
    {
        panelDescripcion.SetActive(false);
        botonContinuar.interactable = false;

        ActualizarTarjetas();
    }

    public void Seleccionar(int indice)
    {
        if (indice < 0 || indice >= nombres.Length)
        {
            return;
        }

        personajeSeleccionado = indice;

        ActualizarTarjetas();

        nombrePersonaje.text = nombres[indice];
        descripcionPersonaje.text = descripciones[indice];

        panelDescripcion.SetActive(true);
        botonContinuar.interactable = true;

        Debug.Log("Personaje seleccionado: " + nombres[indice]);
    }

    // Cuando el cursor entra al boton
    public void EntrarHover(int indice)
    {
        personajeHover = indice;
        ActualizarTarjetas();
    }

    // Cuando el cursor sale del boton
    public void SalirHover(int indice)
    {
        if (personajeHover == indice)
        {
            personajeHover = -1;
        }

        ActualizarTarjetas();
    }

    // Actualizar la apariencia de los botones
    private void ActualizarTarjetas()
    {
        for (int i = 0; i < tarjetas.Length; i++)
        {
            if (tarjetas[i] == null)
            {
                continue;
            }

            bool resaltado =
                i == personajeSeleccionado ||
                i == personajeHover;

            Sprite marco = resaltado
                ? tarjetaSeleccionada
                : tarjetaNormal;

            if (marco != null)
            {
                tarjetas[i].overrideSprite = null;
                tarjetas[i].sprite = marco;
            }
        }
    }

    public void Continuar()
    {
        if (personajeSeleccionado == -1)
        {
            return;
        }

        PlayerPrefs.SetInt(
            "PersonajeSeleccionado",
            personajeSeleccionado
        );

        PlayerPrefs.Save();

        SceneManager.LoadScene("PrimeraEscena");
    }

    public void Volver()
    {
        SceneManager.LoadScene("MenuPrincipal");
    }
}