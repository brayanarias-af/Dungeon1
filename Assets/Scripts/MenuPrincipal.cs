using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuPrincipal : MonoBehaviour
{
    public GameObject panelCreditos;

    void Start()
    {
        if (panelCreditos != null)
        {
            panelCreditos.SetActive(false);
        }
    }

    public void Jugar()
    {
        SceneManager.LoadScene("SeleccionPersonaje");
    }

    public void MostrarCreditos()
    {
        Debug.Log("Boton de creditos presionado");

        if (panelCreditos != null)
        {
            panelCreditos.SetActive(true);
            Debug.Log("Panel de creditos activado");
        }
        else
        {
            Debug.LogError("Panel no asignado");
        }
    }

    public void CerrarCreditos()
    {
        if (panelCreditos != null)
        {
            panelCreditos.SetActive(false);
        }
    }

    public void Salir()
    {
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #else
        Application.Quit();
        #endif
    }
}