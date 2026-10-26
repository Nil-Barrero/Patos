using UnityEngine;
using UnityEngine.SceneManagement;

// Botón que cambia de escena al dispararle.
[RequireComponent(typeof(Collider2D))]
public class BotonCambiarEscena : MonoBehaviour, IDisparable
{
    [SerializeField] private string nombreEscena;
    [SerializeField] private bool bloquearDuranteRonda = true;

    public void RecibirDisparo()
    {
        if (bloquearDuranteRonda && TiempoRonda.Instancia != null && TiempoRonda.Instancia.Activa) return;
        SceneManager.LoadScene(nombreEscena);
    }
}
