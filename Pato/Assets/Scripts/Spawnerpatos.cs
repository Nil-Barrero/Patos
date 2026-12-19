using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;

// Lee los eventos del NivelData activo y genera cada pato en su momento y posición.
// Solo se usan los primeros N patos de la lista: N = patosIniciales + mejoras compradas.
// Cuando han desaparecido todos los patos que iban a salir (disparados o porque se han ido solos):
//   - Si el nivel tiene boss y el jugador ha comprado su mejora, sale el boss.
//   - Si no, y quedan más de X segundos de ronda, sale el personaje final.
public class SpawnerPatos : MonoBehaviour
{
    [SerializeField] private float alturaAparicion = -0.15f; // Fuera de pantalla, por debajo

    [Header("Boss")]
    [Tooltip("Segundos entre que sale el último pato y que aparece el boss.")]
    [SerializeField] private float retrasoBoss = 1f;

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
    private bool hayBoss;       // El nivel tiene boss y el jugador lo ha desbloqueado
    private bool bossPendiente;
    private float esperaBoss;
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
            bossPendiente = false;
            return;
        }

        // El boss sale con el reloj en marcha: tiene que derrotarlo antes de que se acabe el tiempo.
        if (bossPendiente)
        {
            esperaBoss -= Time.deltaTime;
            if (esperaBoss <= 0f)
            {
                bossPendiente = false;
                GenerarBoss();
            }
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
        hayBoss = false;
        bossPendiente = false;
        personajePendiente = false;

        if (n == null) { eventos = null; return; }

        int activos = n.patosIniciales + Mejoras.Instancia.PatosExtra;
        eventos = n.eventos.OrderBy(e => e.tiempo).Take(activos).ToList(); // OrderBy es estable

        // Patos que de verdad saldrán: los que aparecen antes de que acabe el tiempo de esta ronda.
        float total = Mejoras.Instancia.DuracionTotal;
        previstos = eventos.Count(e => e.pato != null && e.pato.prefab != null && e.tiempo < total);

        hayBoss = !n.repetir && n.boss != null && n.boss.prefab != null && Mejoras.Instancia.BossDesbloqueado(n);
        vigilarFinal = !n.repetir && previstos > 0 && (hayBoss || prefabPersonaje != null);

        // Sin patos que esperar, el boss sale directamente.
        if (hayBoss && previstos == 0)
        {
            bossPendiente = true;
            esperaBoss = retrasoBoss;
        }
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

        // Ya no queda ninguno.
        vigilarFinal = false;

        // Con el boss desbloqueado sale él (y no el personaje).
        if (hayBoss)
        {
            bossPendiente = true;
            esperaBoss = retrasoBoss;
            return;
        }

        // Si no, sale el personaje solo si quedan más de X segundos.
        TiempoRonda tr = TiempoRonda.Instancia;
        if (prefabPersonaje != null && tr.Restante > segundosMinimosParaPersonaje)
        {
            tr.Pausar(); // El reloj se para mientras sale y habla el personaje
            personajePendiente = true;
            esperaPersonaje = retrasoPersonaje;
        }
        // Si quedan pocos segundos no sale: la ronda acaba cuando se acabe el tiempo.
    }

    private void GenerarBoss()
    {
        BossData datos = nivel.boss;
        Vector2 inicio = RejillaNivel.Posicion(nivel.bossFila, nivel.bossColumna);

        Vector3 pos = Camera.main.ViewportToWorldPoint(new Vector3(inicio.x, alturaAparicion, 0f));
        pos.z = 0f;

        Boss boss = Instantiate(datos.prefab, pos, Quaternion.identity);
        boss.Inicializar(datos, inicio, nivel.OrdenFila(nivel.bossFila));
    }

    private void GenerarPersonaje()
    {
        PersonajeFinRonda personaje = Instantiate(prefabPersonaje);
        personaje.Activar(); // El prefab viene con "activo" en false; solo este lo activa
        personaje.Inicializar(alturaAparicion);
    }
}