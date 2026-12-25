using System;
using UnityEngine;
using UnityEngine.Rendering;

// Boss: un pato especial con vidas (cada disparo le quita una). Esta clase tiene lo común a todos los bosses:
//   - Sube desde abajo hasta su casilla y se queda activo mientras tenga vidas y siga el tiempo de la ronda.
//   - Al perder la última vida: el tiempo se pausa, da sus puntos, se va lentamente y entonces acaba la ronda.
//   - Si se acaba el tiempo antes, se retira como los patos y no da nada.
//
// El MOVIMIENTO es propio de cada boss: se crea un script que hereda de Boss (Boss_1, Boss_2...) y sobrescribe
// ActualizarMovimiento(). También se pueden sobrescribir AlActivarse, AlRecibirImpacto, AlDerrotado y ActualizarDerrota.
// Este Boss base se queda quieto en su casilla.
[RequireComponent(typeof(Collider2D))]
public class Boss : MonoBehaviour, IDisparable
{
    protected enum Estado { Subiendo, Activo, Derrotado, Saliendo }

    [SerializeField] protected float velocidadVertical = 4f; // Subida, retirada y descenso (unidades/segundo)

    [Header("Efecto de daño")]
    [Tooltip("Sprite que se pone rojo al perder una vida. Vacío = el sprite principal del boss " +
             "(en Boss_1, el que esté en 'Sprite Giro').")]
    public SpriteRenderer spriteDano;
    public Color colorDano = new Color(1f, 0.2f, 0.2f);
    [Tooltip("Segundos que se queda rojo tras perder una vida.")]
    public float duracionDano = 1f;

    protected BossData datos;
    protected Vector2 inicio;           // Casilla de salida (coordenadas de pantalla 0-1)
    protected Camera cam;
    protected Estado estado = Estado.Subiendo;
    protected float tiempoActivo;       // Segundos desde que el boss está activo
    protected Quaternion rotacionBase;  // Rotación con la que nace (a la que vuelve tras girar)

    private Collider2D col;
    private SpriteRenderer[] spritesDano;
    private Color[] coloresOriginales;
    private float restoDano;
    private NivelData nivel;
    private int ordenFila;      // Orden en la capa que le da la fila en la que está ahora
    private int vidas;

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
    public void Inicializar(BossData datos, Vector2 inicio, NivelData nivel, int fila)
    {
        this.datos = datos;
        this.inicio = inicio;
        this.nivel = nivel;
        ordenFila = OrdenDeFila(fila);
        vidas = Mathf.Max(1, datos.vidas);
        cam = Camera.main;
        rotacionBase = transform.rotation;
        AplicarFlip();
        AplicarCapa();
        ColocarJustoDebajoDePantalla();
        AudioManager.MusicaBossAparece(); // Empieza la música del boss
    }

    // El boss nace con el borde superior de su sprite justo por debajo del borde inferior de la pantalla,
    // sea del tamaño que sea. Así empieza a verse nada más aparecer en lugar de tardar en subir desde muy abajo.
    private void ColocarJustoDebajoDePantalla()
    {
        const float margen = 0.1f; // Unidades de mundo por debajo del borde de la pantalla
        float bordeInferior = cam.ViewportToWorldPoint(new Vector3(0f, 0f, 0f)).y;
        float arribaDelBoss = LimitesVisuales().max.y;
        transform.position += new Vector3(0f, bordeInferior - margen - arribaDelBoss, 0f);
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
        // Afecta a todo el prefab (sprite, palo, lo que lleve), sea del tipo de renderer que sea.
        int orden = datos.ordenEnCapa + ordenFila; // Prefab + extra del boss + orden de la fila
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            if (!string.IsNullOrEmpty(datos.capaSorting)) r.sortingLayerName = datos.capaSorting;
            r.sortingOrder += orden;
        }
        foreach (SortingGroup g in GetComponentsInChildren<SortingGroup>(true))
        {
            if (!string.IsNullOrEmpty(datos.capaSorting)) g.sortingLayerName = datos.capaSorting;
            g.sortingOrder += orden;
        }
    }

    // ---------- Para los bosses concretos ----------

    // Sprites que se ponen rojos al perder una vida. Se puede sobrescribir en cada boss.
    protected virtual SpriteRenderer[] SpritesDeDano()
    {
        if (spriteDano != null) return new[] { spriteDano };
        return GetComponentsInChildren<SpriteRenderer>();
    }

    // Se llama una vez, cuando el boss termina de subir y pasa a estar activo.
    protected virtual void AlActivarse() { }

    // Se llama cada frame mientras el boss está activo. El Boss base se queda quieto.
    protected virtual void ActualizarMovimiento() { }

    // Deja al boss derecho (por si estaba a mitad de un giro). Se llama al retirarse y al ser derrotado.
    protected virtual void Enderezar()
    {
        transform.rotation = rotacionBase;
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

    // ---------- Utilidades para los bosses concretos ----------

    // Orden en la capa que le corresponde a una fila en este nivel.
    protected int OrdenDeFila(int fila) => nivel != null ? nivel.OrdenFila(fila) : 0;

    // Cambia el orden de dibujado del boss al de otra fila, para que se vea delante o detrás de lo que toque.
    // Afecta a todos sus sprites, incluidos los agujeros de bala pegados a él.
    protected void CambiarFila(int fila)
    {
        int nuevo = OrdenDeFila(fila);
        int diferencia = nuevo - ordenFila;
        if (diferencia == 0) return;

        // Todo el prefab cambia de plano: sprites, palo, agujeros de bala y los SortingGroup que haya.
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            r.sortingOrder += diferencia;
        foreach (SortingGroup g in GetComponentsInChildren<SortingGroup>(true))
            g.sortingOrder += diferencia;
        ordenFila = nuevo;
    }

    // El sprite se pone rojo y, pasado el tiempo, vuelve a su color. Si le dan otra vez estando rojo, el tiempo se reinicia.
    private void IniciarDano()
    {
        if (restoDano <= 0f) // No estaba en rojo: se guardan los colores normales
        {
            spritesDano = SpritesDeDano();
            coloresOriginales = new Color[spritesDano.Length];
            for (int i = 0; i < spritesDano.Length; i++) coloresOriginales[i] = spritesDano[i].color;
        }

        for (int i = 0; i < spritesDano.Length; i++)
        {
            if (spritesDano[i] == null) continue;
            Color rojo = colorDano;
            rojo.a = coloresOriginales[i].a; // Se respeta la transparencia
            spritesDano[i].color = rojo;
        }
        restoDano = duracionDano;
    }

    private void ActualizarDano()
    {
        if (restoDano <= 0f) return;

        restoDano -= Time.deltaTime;
        if (restoDano > 0f) return;

        for (int i = 0; i < spritesDano.Length; i++)
            if (spritesDano[i] != null) spritesDano[i].color = coloresOriginales[i];
    }

    // Coloca el boss en una posición de pantalla (coordenadas 0-1, el 0 abajo a la izquierda).
    protected void Mover(Vector2 pantalla)
    {
        Vector3 mundo = cam.ViewportToWorldPoint(new Vector3(pantalla.x, pantalla.y, 0f));
        transform.position = new Vector3(mundo.x, mundo.y, transform.position.z);
    }

    // Caja que envuelve todos los sprites del boss, en el mundo.
    protected Bounds LimitesVisuales()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(transform.position, Vector3.zero);

        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        return b;
    }

    // True cuando el borde superior del boss ya ha pasado por debajo de la pantalla.
    protected bool FueraDePantalla()
    {
        Bounds b = LimitesVisuales();
        return cam.WorldToViewportPoint(new Vector3(b.center.x, b.max.y, transform.position.z)).y < 0f;
    }

    // ---------- Comportamiento común ----------

    protected virtual void Update()
    {
        if (datos == null) return;

        ActualizarDano();

        // Se acabó el tiempo de la ronda con el boss vivo: se retira.
        if ((estado == Estado.Subiendo || estado == Estado.Activo) &&
            TiempoRonda.Instancia != null && !TiempoRonda.Instancia.Activa)
        {
            estado = Estado.Saliendo;
            col.enabled = false;
            Enderezar();
        }

        switch (estado)
        {
            case Estado.Subiendo:
                transform.Translate(Vector3.up * velocidadVertical * Time.deltaTime, Space.World);
                if (cam.WorldToViewportPoint(transform.position).y >= inicio.y)
                {
                    Mover(inicio);
                    tiempoActivo = 0f;
                    estado = Estado.Activo;
                    AlActivarse();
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
        IniciarDano(); // El sprite se pone rojo

        if (vidas > 0)
        {
            AudioManager.SonarGolpeBoss();
            AlRecibirImpacto();
        }
        else
        {
            Derrotar();
        }
    }

    private void Derrotar()
    {
        Vector3 encima = PosicionSuperior(); // Se calcula antes de desactivar el collider

        estado = Estado.Derrotado;
        Derrotado = true;
        col.enabled = false;
        Enderezar(); // Si estaba a mitad de un giro, se endereza

        if (TiempoRonda.Instancia != null) TiempoRonda.Instancia.Pausar(); // El tiempo se detiene
        Mejoras.Instancia.MarcarBossDerrotado(datos);

        AudioManager.MusicaBossDerrotado(); // La música se apaga con fundido
        AudioManager.SonarEfecto(datos.sonidoDerrota, datos.volumenSonidoDerrota); // Sonido durante la animación de derrota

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
}