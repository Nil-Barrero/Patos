using System.Collections.Generic;
using UnityEngine;

// Elemento de la tienda (una mejora, el personaje...) que sale de la pantalla deslizándose cuando empieza
// la ronda, y vuelve a su sitio deslizándose cuando acaba. Su sitio es donde lo hayas colocado en la escena.
//
//   - Las mejoras salen por ARRIBA y el personaje por ABAJO.
//   - Mientras no está en su sitio no se le puede disparar.
//   - Los textos del Canvas que se mueven con él se mueven a la vez, sincronizados.
//   - Si tiene un CharacterDialog, deja de hablar al irse y retoma al volver (con el diálogo 0 si dejó uno a medias).
//
// El Canvas tiene que ser de tipo Screen Space (Overlay o Camera).
public class PanelDeslizante : MonoBehaviour
{
    public enum Lado { Arriba, Abajo }

    [Tooltip("Por dónde sale de la pantalla (y por dónde vuelve a entrar).")]
    [SerializeField] private Lado salirPor = Lado.Arriba;
    [Tooltip("Segundos que tarda en salir o en volver.")]
    [SerializeField] private float duracion = 0.6f;
    [Tooltip("Marcado: sale al empezar la ronda y vuelve al acabar.")]
    [SerializeField] private bool seguirLaRonda = true;

    [Header("Se mueven junto a este objeto")]
    [Tooltip("Textos e imágenes del Canvas. Los textos de una mejora (coste y nombre) se añaden solos.\n" +
             "El texto de un diálogo que usa TextoSobreCaja NO hace falta: ya sigue a su caja.")]
    [SerializeField] private RectTransform[] elementosUI;
    [Tooltip("Otros scripts que se desactivan mientras el objeto no está en su sitio. " +
             "El CharacterDialog del propio objeto no hace falta ponerlo: se añade solo.")]
    [SerializeField] private Behaviour[] desactivarMientrasSeVa;

    // Otros scripts pueden impedir que se muestre (por ejemplo, la mejora del boss hasta que se desbloquea).
    // Cuando pasa a true, el objeto entra deslizándose desde fuera de la pantalla.
    public bool Permitido { get; set; } = true;

    private const float MargenSalida = 0.03f; // Fracción de pantalla de más para que salga del todo

    private Camera cam;
    private Collider2D col;
    private Vector3 posicionOriginal;
    private readonly List<RectTransform> uis = new List<RectTransform>();
    private readonly List<Vector2> anchoradasOriginales = new List<Vector2>();
    private readonly List<Canvas> canvases = new List<Canvas>();
    private readonly List<Behaviour> pausables = new List<Behaviour>();

    private float distanciaViewport; // Cuánto hay que desplazarse (fracción de pantalla) para salir del todo
    private float progreso;          // 0 = en su sitio, 1 = fuera de la pantalla
    private float progresoAplicado = -1f;
    private int alturaAplicada = -1;
    private bool? asentadoAplicado;
    private bool inicializado;
    private PersonajeFinRonda personajeFinal;

    private void Awake()
    {
        col = GetComponent<Collider2D>();
        personajeFinal = GetComponent<PersonajeFinRonda>();
        posicionOriginal = transform.position;

        if (elementosUI != null)
            foreach (RectTransform r in elementosUI) AnadirUI(r);

        Incremental mejora = GetComponent<Incremental>();
        if (mejora != null)
            foreach (RectTransform r in mejora.ElementosUI) AnadirUI(r);

        if (desactivarMientrasSeVa != null)
            foreach (Behaviour b in desactivarMientrasSeVa) AnadirPausable(b);

        // El personaje deja de hablar mientras no está en su sitio
        AnadirPausable(GetComponentInChildren<CharacterDialog>());
    }

    private void AnadirUI(RectTransform r)
    {
        if (r == null || uis.Contains(r)) return;

        Canvas canvas = r.GetComponentInParent<Canvas>();
        if (canvas == null) return;

        uis.Add(r);
        anchoradasOriginales.Add(r.anchoredPosition);
        canvases.Add(canvas.rootCanvas);
    }

    private void AnadirPausable(Behaviour b)
    {
        if (b != null && !pausables.Contains(b)) pausables.Add(b);
    }

    private bool ObjetivoVisible()
    {
        bool enRonda = TiempoRonda.Instancia != null && TiempoRonda.Instancia.Activa;
        return Permitido && !(seguirLaRonda && enRonda);
    }

    private void Update()
    {
        // El personaje que sale al final de la ronda controla su propio movimiento y su diálogo: aquí no pinta nada.
        if (personajeFinal != null && personajeFinal.activo)
        {
            enabled = false;
            return;
        }

        if (!inicializado)
        {
            // Se hace aquí y no en Awake/Start para que los demás scripts ya hayan dicho si está permitido.
            cam = Camera.main;
            if (cam == null) return;

            distanciaViewport = DistanciaNecesaria();
            progreso = ObjetivoVisible() ? 0f : 1f; // Empieza ya donde toca, sin animación
            inicializado = true;
        }

        float objetivo = ObjetivoVisible() ? 0f : 1f;
        progreso = Mathf.MoveTowards(progreso, objetivo, Time.deltaTime / Mathf.Max(0.01f, duracion));

        // Solo se recoloca si algo ha cambiado (quieto no cuesta nada)
        if (progreso != progresoAplicado || Screen.height != alturaAplicada)
        {
            Aplicar();
            progresoAplicado = progreso;
            alturaAplicada = Screen.height;
        }

        // Solo está activo cuando ya ha llegado a su sitio
        bool asentado = ObjetivoVisible() && progreso <= 0f;
        if (asentado != asentadoAplicado)
        {
            asentadoAplicado = asentado;
            if (col != null) col.enabled = asentado;
            foreach (Behaviour b in pausables)
                if (b != null) b.enabled = asentado;
        }
    }

    private void Aplicar()
    {
        float e = Mathf.SmoothStep(0f, 1f, progreso);
        float signo = salirPor == Lado.Arriba ? 1f : -1f;

        // Objeto del mundo
        float z = cam.WorldToViewportPoint(posicionOriginal).z;
        float alturaMundo = cam.ViewportToWorldPoint(new Vector3(0.5f, 1f, z)).y - cam.ViewportToWorldPoint(new Vector3(0.5f, 0f, z)).y;
        transform.position = posicionOriginal + Vector3.up * (distanciaViewport * alturaMundo * e * signo);

        // Elementos del Canvas: el mismo recorrido, en píxeles de pantalla
        float pixeles = distanciaViewport * Screen.height * e * signo;
        for (int i = 0; i < uis.Count; i++)
        {
            if (uis[i] == null) continue;
            float escala = Mathf.Max(0.0001f, canvases[i].scaleFactor);
            uis[i].anchoredPosition = anchoradasOriginales[i] + Vector2.up * (pixeles / escala);
        }
    }

    // Distancia (fracción de la altura de la pantalla) que hay que mover TODO para que quede fuera de la pantalla.
    private float DistanciaNecesaria()
    {
        bool arriba = salirPor == Lado.Arriba;
        float necesaria = 0f;

        // Objeto del mundo
        Bounds b = LimitesVisuales();
        float yMin = cam.WorldToViewportPoint(b.min).y;
        float yMax = cam.WorldToViewportPoint(b.max).y;
        necesaria = Mathf.Max(necesaria, arriba ? 1f - yMin : yMax);

        // Elementos del Canvas
        Vector3[] esquinas = new Vector3[4];
        for (int i = 0; i < uis.Count; i++)
        {
            uis[i].GetWorldCorners(esquinas);
            Camera camCanvas = canvases[i].renderMode == RenderMode.ScreenSpaceOverlay ? null : canvases[i].worldCamera;

            float uMin = float.MaxValue, uMax = float.MinValue;
            foreach (Vector3 esquina in esquinas)
            {
                float y = RectTransformUtility.WorldToScreenPoint(camCanvas, esquina).y / Screen.height;
                uMin = Mathf.Min(uMin, y);
                uMax = Mathf.Max(uMax, y);
            }
            necesaria = Mathf.Max(necesaria, arriba ? 1f - uMin : uMax);
        }

        return necesaria + MargenSalida;
    }

    private Bounds LimitesVisuales()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return new Bounds(transform.position, Vector3.zero);

        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        return b;
    }
}