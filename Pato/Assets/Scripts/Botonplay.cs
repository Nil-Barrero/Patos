using UnityEngine;

// Botón Play: al dispararle empieza la ronda de patos.
// Se oculta mientras la ronda está activa y reaparece al acabar.
[RequireComponent(typeof(Collider2D))]
public class BotonPlay : MonoBehaviour, IDisparable
{
    private Collider2D col;
    private bool? estabaVisible; // null = todavía no se ha aplicado

    private void Awake()
    {
        col = GetComponent<Collider2D>();
    }

    private void Update()
    {
        if (TiempoRonda.Instancia == null) return;

        bool visible = !TiempoRonda.Instancia.Activa;
        if (estabaVisible == visible) return;
        estabaVisible = visible;

        // Se buscan los renderers en el momento del cambio para incluir también
        // los que se hayan añadido después (por ejemplo los agujeros de bala).
        col.enabled = visible;
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true)) r.enabled = visible;
    }

    public void RecibirDisparo()
    {
        if (TiempoRonda.Instancia == null || TiempoRonda.Instancia.Activa) return;
        AudioManager.SonarInterfaz();
        TiempoRonda.Instancia.IniciarRonda();
    }
}