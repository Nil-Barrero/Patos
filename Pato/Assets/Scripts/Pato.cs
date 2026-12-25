using System;
using UnityEngine;

// 2n: Patos. Aparecen por abajo, suben hasta su casilla, siguen su movimiento, bajan y se destruyen.
// Dispararles los hace bajar y da puntos según su tipo.
// En cuanto un pato empieza a bajar (disparo, fin de su tiempo, fin de su recorrido o fin de ronda)
// deja de ser un objetivo: ya no puntúa y el disparo pasa a lo que haya detrás.
[RequireComponent(typeof(Collider2D))]
public class Pato : MonoBehaviour, IDisparable
{
    private enum Estado { Subiendo, Moviendose, Bajando }

    [SerializeField] private TipoPato tipo = TipoPato.Normal;
    [SerializeField] private float velocidadVertical = 4f; // Subida y bajada (unidades/segundo)

    private Estado estado = Estado.Subiendo;
    private PatoData datos;
    private Vector2 inicio;     // Casilla del mapa (coordenadas de pantalla 0-1)
    private int ordenFila;      // Orden en la capa que le da la fila donde sale
    private Camera cam;
    private Collider2D col;
    private float t;
    private bool disparado;
    private Action alBajar;     // Deja de ser objetivo: lo han disparado o se le ha acabado el tiempo / el recorrido
    private Action alSalir;     // Ha salido de pantalla
    private bool avisoBajada;

    private void Awake()
    {
        col = GetComponent<Collider2D>();
    }

    // Lo llama el spawner justo después de instanciar.
    public void Inicializar(PatoData datos, Vector2 inicio, int ordenFila, Action alBajar = null, Action alSalir = null)
    {
        this.datos = datos;
        this.inicio = inicio;
        this.ordenFila = ordenFila;
        this.alBajar = alBajar;
        this.alSalir = alSalir;
        cam = Camera.main;
        AplicarFlip();
        AplicarCapa();
    }

    private void AplicarFlip()
    {
        if (!datos.flipSprite) return;
        Vector3 s = transform.localScale;
        s.x = -s.x;
        transform.localScale = s;
    }

    // Sorting Layer y orden de dibujado definidos en el pato (afecta a todos sus sprites).
    private void AplicarCapa()
    {
        foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>())
        {
            if (!string.IsNullOrEmpty(datos.capaSorting)) sr.sortingLayerName = datos.capaSorting;
            sr.sortingOrder += datos.ordenEnCapa + ordenFila; // Prefab + extra del pato + orden de la fila
        }
    }

    private void Update()
    {
        if (datos == null) return;

        // Si se acaba el tiempo de la ronda, el pato baja sin esperar a terminar su movimiento.
        if (estado != Estado.Bajando && TiempoRonda.Instancia != null && !TiempoRonda.Instancia.Activa)
            Bajar();

        switch (estado)
        {
            case Estado.Subiendo:
                transform.Translate(Vector3.up * velocidadVertical * Time.deltaTime, Space.World);
                if (cam.WorldToViewportPoint(transform.position).y >= inicio.y)
                {
                    estado = Estado.Moviendose;
                    t = 0f;
                }
                break;

            case Estado.Moviendose:
                t += Time.deltaTime;
                Vector2 vp = Patrones.Evaluar(datos, inicio, t, cam.aspect, out bool finRecorrido);
                Vector3 mundo = cam.ViewportToWorldPoint(new Vector3(vp.x, vp.y, 0f));
                transform.position = new Vector3(mundo.x, mundo.y, transform.position.z);

                if (finRecorrido || t >= datos.tiempoEnPantalla) EmpezarBajada();
                break;

            case Estado.Bajando:
                transform.Translate(Vector3.down * velocidadVertical * Time.deltaTime, Space.World);
                if (cam.WorldToViewportPoint(transform.position).y < -0.2f)
                {
                    alSalir?.Invoke();
                    Destroy(gameObject);
                }
                break;
        }
    }

    public void RecibirDisparo()
    {
        // Solo cuenta durante la ronda y una única vez, y solo si el pato todavía no se va.
        if (disparado || estado == Estado.Bajando || TiempoRonda.Instancia == null || !TiempoRonda.Instancia.Activa) return;

        disparado = true;
        AudioManager.SonarGolpePato();
        int puntos = Puntuacion.Instancia.ObtenerValor(tipo);
        Puntuacion.Instancia.Sumar(puntos);

        Vector3 encima = PosicionSuperior(); // Se calcula antes de desactivar el collider
        EmpezarBajada();

        if (FeedbackDisparo.Instancia != null)
            FeedbackDisparo.Instancia.MostrarNumero(puntos, encima);
    }

    // Punto justo encima del pato (centro del borde superior de su collider).
    private Vector3 PosicionSuperior()
    {
        Bounds b = col.bounds;
        return new Vector3(b.center.x, b.max.y, transform.position.z);
    }

    // Pasa a bajar y deja de ser un objetivo: se desactiva su collider.
    private void Bajar()
    {
        estado = Estado.Bajando;
        if (col != null) col.enabled = false;
    }

    // Empieza a bajar por disparo, por tiempo o por fin de recorrido (no por fin de ronda) y avisa una sola vez.
    private void EmpezarBajada()
    {
        Bajar();
        if (avisoBajada) return;
        avisoBajada = true;
        alBajar?.Invoke();
    }
}