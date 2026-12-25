using UnityEngine;
using UnityEngine.SceneManagement;

// Botón que cambia de escena al dispararle.
// Se oculta mientras la ronda está activa y reaparece al acabar (igual que BotonPlay).
[RequireComponent(typeof(Collider2D))]
public class BotonCambiarEscena : MonoBehaviour, IDisparable
{
    [SerializeField] private string nombreEscena;
    [SerializeField] private bool bloquearDuranteRonda = true;

    private Collider2D col;
    private bool? estabaVisible; // null = todavía no se ha aplicado

    private void Awake()
    {
        col = GetComponent<Collider2D>();
    }

    private void Update()
    {
        if (TiempoRonda.Instancia == null) return; // Escena sin ronda (p. ej. la tienda): siempre visible

        bool visible = !TiempoRonda.Instancia.Activa;
        if (estabaVisible == visible) return;
        estabaVisible = visible;

        col.enabled = visible;
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true)) r.enabled = visible;
    }

    public void RecibirDisparo()
    {
        if (bloquearDuranteRonda && TiempoRonda.Instancia != null && TiempoRonda.Instancia.Activa) return;
        AudioManager.SonarInterfaz();
        SceneManager.LoadScene(nombreEscena);
    }
}