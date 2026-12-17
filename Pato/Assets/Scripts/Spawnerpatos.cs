using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;

// Lee los eventos del NivelData activo y genera cada pato en su momento y posición.
// Solo se usan los primeros N patos de la lista: N = patosIniciales + mejoras compradas.
// Cuando han desaparecido todos los patos que iban a salir (disparados o porque se han ido solos)
// y todavía queda tiempo de ronda, aparece el personaje final. Si quedan pocos segundos, no sale
// y la ronda acaba cuando se acabe el tiempo.
public class SpawnerPatos : MonoBehaviour
{
    [SerializeField] private float alturaAparicion = -0.15f; // Fuera de pantalla, por debajo

    [Header("Personaje final")]
    [SerializeField] private PersonajeFinRonda prefabPersonaje;
    [SerializeField] private float retrasoPersonaje = 1f; // Segundos entre que sale el último pato y que aparece
    [Tooltip("El personaje solo sale si quedan MÁS de estos segundos de ronda. Con estos segundos o menos no sale.")]
    [FormerlySerializedAs("segundosParaPersonaje")]
    [SerializeField] private float segundosMinimosParaPersonaje = 5f;

    private NivelData nivel;
    private List<EventoSpawn> eventos;
    private int indice;
    private float temporizador;
    private bool estabaActiva;

    private int idRonda;        // Para ignorar avisos de patos de rondas anteriores
    private int previstos;      // Patos que van a salir en esta ronda
    private int salidos;        // Patos que ya han salido de pantalla
    private bool vigilarFinal;
    private bool personajePendiente;
    private float esperaPersonaje;

    private void Update()
    {
        TiempoRonda tr = TiempoRonda.Instancia;
        bool activa = tr != null && tr.Activa;

        if (activa && !estabaActiva) Preparar(tr.Nivel); // Ha empezado una ronda
        estabaActiva = activa;

        if (!activa || eventos == null)
        {
            personajePendiente = false;
            return;
        }

        if (personajePendiente)
        {
            esperaPersonaje -= Time.deltaTime;
            if (esperaPersonaje <= 0f)
            {
                personajePendiente = false;
                GenerarPersonaje();
            }
            return;
        }

        if (tr.Pausada) return;

        temporizador += Time.deltaTime;

        while (indice < eventos.Count && eventos[indice].tiempo <= temporizador)
        {
            Generar(eventos[indice]);
            indice++;
        }

        // Modo bucle: cuando han salido todos, vuelven a empezar tras 1 s.
        if (nivel.repetir && eventos.Count > 0 && indice >= eventos.Count)
        {
            float periodo = eventos[eventos.Count - 1].tiempo + 1f;
            if (temporizador >= periodo)
            {
                temporizador -= periodo;
                indice = 0;
            }
        }
    }

    private void Preparar(NivelData n)
    {
        nivel = n;
        indice = 0;
        temporizador = 0f;
        idRonda++;
        salidos = 0;
        previstos = 0;
        vigilarFinal = false;
        personajePendiente = false;

        if (n == null) { eventos = null; return; }

        int activos = n.patosIniciales + Mejoras.Instancia.PatosExtra;
        eventos = n.eventos.OrderBy(e => e.tiempo).Take(activos).ToList(); // OrderBy es estable

        // Patos que de verdad saldrán: los que aparecen antes de que acabe el tiempo de esta ronda.
        float total = Mejoras.Instancia.DuracionTotal;
        previstos = eventos.Count(e => e.pato != null && e.pato.prefab != null && e.tiempo < total);
        vigilarFinal = prefabPersonaje != null && !n.repetir && previstos > 0;
    }

    private void Generar(EventoSpawn e)
    {
        if (e.pato == null || e.pato.prefab == null) return;

        Vector2 inicio = RejillaNivel.Posicion(e.fila, e.columna); // Casilla del mapa

        // Sale por debajo de la pantalla, en la vertical de su casilla, y sube hasta ella.
        Vector3 pos = Camera.main.ViewportToWorldPoint(new Vector3(inicio.x, alturaAparicion, 0f));
        pos.z = 0f;

        int rondaDelPato = idRonda;
        Pato pato = Instantiate(e.pato.prefab, pos, Quaternion.identity);
        pato.Inicializar(e.pato, inicio, nivel.OrdenFila(e.fila), null, () => AlSalirPato(rondaDelPato));
    }

    private bool RondaEnCurso(int ronda) =>
        ronda == idRonda && vigilarFinal && TiempoRonda.Instancia != null && TiempoRonda.Instancia.Activa;

    // Un pato sale de pantalla (disparado o porque se ha ido solo).
    private void AlSalirPato(int ronda)
    {
        if (!RondaEnCurso(ronda)) return;

        salidos++;
        if (salidos < previstos) return; // Todavía quedan patos

        // Ya no queda ninguno. Se decide ahora si sale el personaje.
        vigilarFinal = false;
        TiempoRonda tr = TiempoRonda.Instancia;

        if (tr.Restante > segundosMinimosParaPersonaje)
        {
            tr.Pausar(); // El reloj se para mientras sale y habla el personaje
            personajePendiente = true;
            esperaPersonaje = retrasoPersonaje;
        }
        // Si quedan pocos segundos no sale: la ronda acaba cuando se acabe el tiempo.
    }

    private void GenerarPersonaje()
    {
        PersonajeFinRonda personaje = Instantiate(prefabPersonaje);
        personaje.Activar(); // El prefab viene con "activo" en false; solo este lo activa
        personaje.Inicializar(alturaAparicion);
    }
}