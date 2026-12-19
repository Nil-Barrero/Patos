using System;
using UnityEngine;

// Boss: un pato especial con vidas (cada disparo le quita una).
//   - Sube desde abajo hasta su casilla y se queda activo mientras tenga vidas y siga el tiempo de la ronda.
//   - Se mueve siguiendo el circuito de su BossData (horizontal, voltereta, bajar y subir). Al acabar repite.
//   - Al perder la última vida: el tiempo se pausa, da sus puntos, se va lentamente y entonces acaba la ronda.
//   - Si se acaba el tiempo antes, se retira como los patos y no da nada.
//
// Para un boss con un movimiento totalmente distinto, crea un script que herede de Boss y sobrescribe
// ActualizarMovimiento() (también puedes sobrescribir AlRecibirImpacto, AlDerrotado y ActualizarDerrota).
[RequireComponent(typeof(Collider2D))]
public class Boss : MonoBehaviour, IDisparable
{
    protected enum Estado { Subiendo, Activo, Derrotado, Saliendo }
    private enum FasePaso { Movimiento, Pausa, Bajando, Oculto, Subiendo }

    [SerializeField] private float velocidadVertical = 4f; // Subida, retirada y descenso (unidades/segundo)

    protected BossData datos;
    protected Vector2 inicio;           // Casilla de salida (coordenadas de pantalla 0-1)
    protected Camera cam;
    protected Estado estado = Estado.Subiendo;
    protected float tiempoActivo;       // Segundos desde que el boss está activo

    private Collider2D col;
    private int ordenFila;
    private int vidas;
    private Quaternion rotacionBase;

    // Circuito
    private int indicePaso;
    private bool pasoIniciado;
    private PasoBoss paso;
    private FasePaso fase;
    private float tFase;
    private float duracionFase;
    private Vector2 desde;
    private Vector2 hasta;
    private Vector2 posicion;           // Posición actual en coordenadas de pantalla (0-1)

    public int Vidas => vidas;
    public int VidasMaximas => datos != null ? Mathf.Max(1, datos.vidas) : 0;
    public event Action AlCambiarVidas; // Para una futura barra de vida

    // True cuando este boss ya ha sido derrotado en esta pelea.
    // (Para saber si algún boss se ha derrotado alguna vez: Mejoras.Instancia.BossDerrotado(datos).)
    public bool Derrotado { get; private set; }

    protected virtual void Awake()
    {
        col = GetComponent<Collider2D>();
    }

    // Lo llama el spawner justo después de instanciar.
    public void Inicializar(BossData datos, Vector2 inicio, int ordenFila)
    {
        this.datos = datos;
        this.inicio = inicio;
        this.ordenFila = ordenFila;
        vidas = Mathf.Max(1, datos.vidas);
        cam = Camera.main;
        rotacionBase = transform.rotation;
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

    private void AplicarCapa()
    {
        foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>())
        {
            if (!string.IsNullOrEmpty(datos.capaSorting)) sr.sortingLayerName = datos.capaSorting;
            sr.sortingOrder += datos.ordenEnCapa + ordenFila; // Prefab + extra del boss + orden de la fila
        }
    }

    // ---------- Para los bosses concretos ----------

    // Se llama cada frame mientras el boss está activo. Por defecto recorre el circuito del BossData.
    protected virtual void ActualizarMovimiento()
    {
        if (datos.circuito == null || datos.circuito.Count == 0) return; // Sin circuito: se queda quieto

        if (!pasoIniciado) IniciarPaso();
        tFase += Time.deltaTime;

        if (fase == FasePaso.Pausa)
        {
            if (tFase >= duracionFase) SiguientePaso();
            return;
        }

        switch (paso.tipo)
        {
            case TipoMovimientoBoss.Horizontal:
            case TipoMovimientoBoss.Voltereta:
                ActualizarSalto();
                break;
            case TipoMovimientoBoss.Descenso:
                ActualizarDescenso();
                break;
        }
    }

    // Se llama en cada disparo que le quita una vida (y no lo derrota). Por ejemplo, para un parpadeo.
    protected virtual void AlRecibirImpacto() { }

    // Se llama en el momento de ser derrotado.
    protected virtual void AlDerrotado() { }

    // Animación de derrota. Por defecto: se va lentamente hacia abajo.
    // Si la sobrescribes, llama a TerminarDerrota() cuando acabe.
    protected virtual void ActualizarDerrota()
    {
        transform.Translate(Vector3.down * datos.velocidadDerrota * Time.deltaTime, Space.World);
        if (FueraDePantalla()) TerminarDerrota();
    }

    // Fin de la animación de derrota: se acaba la ronda y desaparece el boss.
    protected void TerminarDerrota()
    {
        if (TiempoRonda.Instancia != null) TiempoRonda.Instancia.FinalizarRonda();
        Destroy(gameObject);
    }

    // ---------- Circuito ----------

    private void IniciarPaso()
    {
        paso = datos.circuito[indicePaso % datos.circuito.Count];
        desde = posicion;
        hasta = RejillaNivel.Posicion(paso.fila, paso.columna);
        tFase = 0f;
        pasoIniciado = true;

        switch (paso.tipo)
        {
            case TipoMovimientoBoss.Horizontal:
                fase = FasePaso.Movimiento;
                duracionFase = DuracionPorDistancia();
                break;
            case TipoMovimientoBoss.Voltereta:
                fase = FasePaso.Movimiento;
                duracionFase = Mathf.Max(0.1f, datos.duracionVoltereta);
                break;
            default: // Descenso
                fase = FasePaso.Bajando;
                break;
        }
    }

    private float DuracionPorDistancia()
    {
        Vector2 d = hasta - desde;
        float distancia = new Vector2(d.x, d.y / Mathf.Max(0.1f, cam.aspect)).magnitude;
        return Mathf.Max(0.1f, distancia / Mathf.Max(0.01f, datos.velocidadMovimiento));
    }

    // Movimiento horizontal (frena al llegar) y voltereta (salto con una vuelta en el eje Z).
    private void ActualizarSalto()
    {
        float u = Mathf.Clamp01(tFase / duracionFase);

        if (paso.tipo == TipoMovimientoBoss.Horizontal)
        {
            float freno = 1f - (1f - u) * (1f - u); // Empieza rápido y va frenando hasta parar
            Mover(Vector2.Lerp(desde, hasta, freno));
        }
        else
        {
            float suave = Mathf.SmoothStep(0f, 1f, u);
            Vector2 p = Vector2.Lerp(desde, hasta, suave);
            p.y += datos.alturaVoltereta * 4f * u * (1f - u); // Arco del salto
            Mover(p);

            float sentido = hasta.x > desde.x ? -1f : 1f; // Gira hacia el lado al que va
            float giro = 360f * Mathf.Max(1, datos.vueltasVoltereta) * suave * sentido;
            transform.rotation = rotacionBase * Quaternion.Euler(0f, 0f, giro);
        }

        if (u >= 1f)
        {
            Mover(hasta);
            transform.rotation = rotacionBase;
            TerminarPaso();
        }
    }

    // Baja hasta salir de pantalla, cambia de casilla escondido y sube hasta la nueva casilla.
    private void ActualizarDescenso()
    {
        switch (fase)
        {
            case FasePaso.Bajando:
                transform.Translate(Vector3.down * velocidadVertical * Time.deltaTime, Space.World);
                if (FueraDePantalla())
                {
                    fase = FasePaso.Oculto;
                    tFase = 0f;
                    duracionFase = Mathf.Max(0f, datos.pausaOculto);
                }
                break;

            case FasePaso.Oculto:
                if (tFase >= duracionFase)
                {
                    // Cambia de columna sin que se vea y empieza a subir por la columna de destino.
                    Vector3 w = cam.ViewportToWorldPoint(new Vector3(hasta.x, 0f, 0f));
                    transform.position = new Vector3(w.x, transform.position.y, transform.position.z);
                    fase = FasePaso.Subiendo;
                }
                break;

            case FasePaso.Subiendo:
                transform.Translate(Vector3.up * velocidadVertical * Time.deltaTime, Space.World);
                if (cam.WorldToViewportPoint(transform.position).y >= hasta.y)
                {
                    Mover(hasta);
                    TerminarPaso();
                }
                break;
        }
    }

    private void TerminarPaso()
    {
        posicion = hasta;
        fase = FasePaso.Pausa;
        tFase = 0f;
        duracionFase = Mathf.Max(0f, datos.pausaEntrePasos);
    }

    private void SiguientePaso()
    {
        indicePaso = (indicePaso + 1) % datos.circuito.Count; // Al acabar el circuito, vuelve a empezar
        pasoIniciado = false;
    }

    private void Mover(Vector2 pantalla)
    {
        Vector3 mundo = cam.ViewportToWorldPoint(new Vector3(pantalla.x, pantalla.y, 0f));
        transform.position = new Vector3(mundo.x, mundo.y, transform.position.z);
    }

    // ---------- Comportamiento común ----------

    protected virtual void Update()
    {
        if (datos == null) return;

        // Se acabó el tiempo de la ronda con el boss vivo: se retira.
        if ((estado == Estado.Subiendo || estado == Estado.Activo) &&
            TiempoRonda.Instancia != null && !TiempoRonda.Instancia.Activa)
        {
            estado = Estado.Saliendo;
            col.enabled = false;
            transform.rotation = rotacionBase;
        }

        switch (estado)
        {
            case Estado.Subiendo:
                transform.Translate(Vector3.up * velocidadVertical * Time.deltaTime, Space.World);
                if (cam.WorldToViewportPoint(transform.position).y >= inicio.y)
                {
                    Mover(inicio);
                    posicion = inicio;
                    indicePaso = 0;
                    pasoIniciado = false;
                    tiempoActivo = 0f;
                    estado = Estado.Activo;
                }
                break;

            case Estado.Activo:
                tiempoActivo += Time.deltaTime;
                ActualizarMovimiento();
                break;

            case Estado.Derrotado:
                ActualizarDerrota();
                break;

            case Estado.Saliendo:
                transform.Translate(Vector3.down * velocidadVertical * Time.deltaTime, Space.World);
                if (FueraDePantalla()) Destroy(gameObject);
                break;
        }
    }

    public void RecibirDisparo()
    {
        // Solo recibe disparos mientras está en juego, hay ronda y le quedan vidas.
        if (estado != Estado.Subiendo && estado != Estado.Activo) return;
        if (TiempoRonda.Instancia == null || !TiempoRonda.Instancia.Activa) return;

        vidas--;
        AlCambiarVidas?.Invoke();

        if (vidas > 0) AlRecibirImpacto();
        else Derrotar();
    }

    private void Derrotar()
    {
        Vector3 encima = PosicionSuperior(); // Se calcula antes de desactivar el collider

        estado = Estado.Derrotado;
        Derrotado = true;
        col.enabled = false;
        transform.rotation = rotacionBase; // Si estaba a mitad de voltereta, se endereza

        if (TiempoRonda.Instancia != null) TiempoRonda.Instancia.Pausar(); // El tiempo se detiene
        Mejoras.Instancia.MarcarBossDerrotado(datos);

        int puntos = Mathf.Max(0, datos.puntos);
        Puntuacion.Instancia.Sumar(puntos);
        if (puntos > 0 && FeedbackDisparo.Instancia != null)
            FeedbackDisparo.Instancia.MostrarNumero(puntos, encima);

        AlDerrotado();
    }

    private Vector3 PosicionSuperior()
    {
        Bounds b = col.bounds;
        return new Vector3(b.center.x, b.max.y, transform.position.z);
    }

    // True cuando el borde superior del boss ya ha pasado por debajo de la pantalla.
    protected bool FueraDePantalla()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return cam.WorldToViewportPoint(transform.position).y < -0.2f;

        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        return cam.WorldToViewportPoint(new Vector3(b.center.x, b.max.y, transform.position.z)).y < 0f;
    }
}