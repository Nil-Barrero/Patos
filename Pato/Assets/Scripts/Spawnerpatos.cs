using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Lee los eventos del NivelData activo y genera cada pato en su momento y posición.
// Solo se usan los primeros N patos de la lista: N = patosIniciales + mejoras compradas.
public class SpawnerPatos : MonoBehaviour
{
    [SerializeField] private float alturaAparicion = -0.15f; // Fuera de pantalla, por debajo

    private NivelData nivel;
    private List<EventoSpawn> eventos;
    private int indice;
    private float temporizador;
    private bool estabaActiva;

    private void Update()
    {
        TiempoRonda tr = TiempoRonda.Instancia;
        bool activa = tr != null && tr.Activa;

        if (activa && !estabaActiva) Preparar(tr.Nivel); // Ha empezado una ronda
        estabaActiva = activa;

        if (!activa || eventos == null) return;

        temporizador += Time.deltaTime;

        while (indice < eventos.Count && eventos[indice].tiempo <= temporizador)
        {
            Generar(eventos[indice]);
            indice++;
        }

        if (nivel.repetir && temporizador >= nivel.duracion)
        {
            temporizador -= nivel.duracion;
            indice = 0;
        }
    }

    private void Preparar(NivelData n)
    {
        nivel = n;
        indice = 0;
        temporizador = 0f;

        if (n == null) { eventos = null; return; }

        int activos = n.patosIniciales + Mejoras.Instancia.PatosExtra;
        eventos = n.eventos.OrderBy(e => e.tiempo).Take(activos).ToList(); // OrderBy es estable
    }

    private void Generar(EventoSpawn e)
    {
        if (e.prefab == null) return;

        Vector3 pos = Camera.main.ViewportToWorldPoint(new Vector3(e.posX, alturaAparicion, 0f));
        pos.z = 0f;

        Pato pato = Instantiate(e.prefab, pos, Quaternion.identity);
        pato.Inicializar(e);
    }
}