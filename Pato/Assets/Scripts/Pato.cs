using System;
using UnityEngine;

// 2n: Patos. Aparecen por abajo, suben, siguen su patrón de movimiento, bajan y se destruyen.
// Dispararles los hace bajar y da puntos según su tipo.
[RequireComponent(typeof(Collider2D))]
public class Pato : MonoBehaviour, IDisparable
{
    private enum Estado { Subiendo, Moviendose, Bajando }

    [SerializeField] private TipoPato tipo = TipoPato.Normal;
    [SerializeField] private float velocidadVertical = 4f; // Subida y bajada (unidades/segundo)

    private Estado estado = Estado.Subiendo;
    private EventoSpawn datos;
    private Camera cam;
    private float t;
    private bool disparado;
    private Action alBajar;   // Deja de ser objetivo: lo han disparado o se le ha acabado el tiempo
    private Action alSalir;   // Ha salido de pantalla
    private bool avisoBajada;

    // Lo llama el spawner justo después de instanciar.
    public void Inicializar(EventoSpawn datos, Action alBajar = null, Action alSalir = null)
    {
        this.datos = datos;
        this.alBajar = alBajar;
        this.alSalir = alSalir;
        cam = Camera.main;
        AplicarCapa();
    }

    // Sorting Layer y orden de dibujado definidos en el nivel (afecta a todos los sprites del pato).
    private void AplicarCapa()
    {
        foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>())
        {
            if (!string.IsNullOrEmpty(datos.capaSorting)) sr.sortingLayerName = datos.capaSorting;
            sr.sortingOrder += datos.ordenEnCapa;
        }
    }

    private void Update()
    {
        if (datos == null) return;

        // Si se acaba el tiempo de la ronda, el pato baja sin esperar a terminar su patrón.
        if (estado != Estado.Bajando && TiempoRonda.Instancia != null && !TiempoRonda.Instancia.Activa)
            estado = Estado.Bajando;

        switch (estado)
        {
            case Estado.Subiendo:
                transform.Translate(Vector3.up * velocidadVertical * Time.deltaTime, Space.World);
                if (cam.WorldToViewportPoint(transform.position).y >= datos.altura)
                {
                    estado = Estado.Moviendose;
                    t = 0f;
                }
                break;

            case Estado.Moviendose:
                t += Time.deltaTime;
                Vector2 vp = Patrones.Evaluar(datos, t, cam.aspect);
                Vector3 mundo = cam.ViewportToWorldPoint(new Vector3(vp.x, vp.y, 0f));
                transform.position = new Vector3(mundo.x, mundo.y, transform.position.z);
                if (t >= datos.tiempoEnPantalla) EmpezarBajada();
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
        // Solo cuenta durante la ronda y una única vez.
        if (disparado || TiempoRonda.Instancia == null || !TiempoRonda.Instancia.Activa) return;

        disparado = true;
        Puntuacion.Instancia.Sumar(Puntuacion.Instancia.ObtenerValor(tipo));
        EmpezarBajada();
    }

    // Empieza a bajar por disparo o por tiempo (no por fin de ronda) y avisa una sola vez.
    private void EmpezarBajada()
    {
        estado = Estado.Bajando;
        if (avisoBajada) return;
        avisoBajada = true;
        alBajar?.Invoke();
    }
}