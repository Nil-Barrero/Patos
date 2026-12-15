using UnityEngine;

// Botón Play: al dispararle empieza la ronda de patos.
// Se oculta mientras la ronda está activa y reaparece al acabar.
[RequireComponent(typeof(Collider2D))]
public class BotonPlay : MonoBehaviour, IDisparable
{
    private Collider2D col;
    private SpriteRenderer[] visuales;

    private void Awake()
    {
        col = GetComponent<Collider2D>();
        visuales = GetComponentsInChildren<SpriteRenderer>();
    }

    private void Update()
    {
        if (TiempoRonda.Instancia == null) return;
        bool visible = !TiempoRonda.Instancia.Activa;
        col.enabled = visible;
        foreach (SpriteRenderer s in visuales) s.enabled = visible;
    }

    public void RecibirDisparo()
    {
        if (TiempoRonda.Instancia == null || TiempoRonda.Instancia.Activa) return;
        TiempoRonda.Instancia.IniciarRonda();
    }
}