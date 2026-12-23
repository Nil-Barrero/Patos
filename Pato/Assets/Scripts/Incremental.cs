using System.Collections.Generic;
using TMPro;
using UnityEngine;

// 3r: Incremental. Objeto al que se dispara, paga y según la acción hace una cosa u otra.
// Muestra su coste en un texto y lo actualiza al comprar.
[RequireComponent(typeof(Collider2D))]
public class Incremental : MonoBehaviour, IDisparable
{
    // Los números se mantienen fijos para no descolocar las mejoras que ya tengas puestas en las escenas.
    public enum Accion
    {
        MasTiempo = 3,          // +segundosPorMejora a la duración del nivel
        MasDineroPorPunto = 4,  // +cuaksPorPuntoPorMejora Cuaks por cada punto (con un máximo de compras)
        MasPatosNivel = 5,      // +patosPorMejora patos más en el nivel
        Boss = 6,               // Desbloquea el boss del nivel. Solo aparece cuando ya se tienen todos los patos
        MirillaAutomatica = 7   // +1 mirilla que se coloca con click derecho y dispara sola (máximo 3)
    }

    [SerializeField] private Accion accion = Accion.MasTiempo;
    [Tooltip("Precio de la mejora. En la mejora del Boss se usa el precio que tenga el boss en el Creador de bosses.")]
    [SerializeField] private int costeBase = 10;
    [SerializeField] private float multiplicadorCoste = 1.5f; // Lo que sube el coste con cada compra (coste = base + multiplicador * compras)
    [SerializeField] private float segundosPorMejora = 5f;
    [SerializeField] private int patosPorMejora = 1;
    [SerializeField] private float cuaksPorPuntoPorMejora = 0.1f;
    [Tooltip("Solo para 'Mas Dinero Por Punto': veces máximas que se puede comprar.")]
    [SerializeField] private int maximoCompras = 10;

    [Header("Texto del coste")]
    [SerializeField] private TMP_Text textoCoste;
    [SerializeField] private string formatoCoste = "{0} Cuaks";
    [SerializeField] private string textoMaximo = "MAX"; // También se usa cuando el boss ya está desbloqueado

    [Header("Solo para la mejora del Boss")]
    [Tooltip("Muestra el nombre especial del boss del nivel.")]
    [SerializeField] private TMP_Text textoNombre;
    [SerializeField] private string formatoNombre = "{0}";

    [Header("Feedback al disparar")]
    [Tooltip("Texto que sale al comprar. Vacío = uno automático según la acción (por ejemplo \"+5 segundos\").")]
    [SerializeField] private string textoFeedback = "";
    [Tooltip("Opcional: texto que sale si no hay Cuaks suficientes. Vacío = no sale nada.")]
    [SerializeField] private string textoSinDinero = "";

    private Collider2D col;
    private bool? estabaVisible; // Solo se usa en la mejora del boss

    // Las compras se guardan por acción en Mejoras (persisten entre escenas). El boss se guarda por nivel.
    private string Id => accion == Accion.Boss
        ? Mejoras.IdBoss(Mejoras.Instancia.NivelActual)
        : accion.ToString();

    public int CosteActual
    {
        get
        {
            // La mejora del boss cuesta lo que diga el boss (se compra una sola vez)
            if (accion == Accion.Boss)
            {
                NivelData n = Mejoras.Instancia.NivelActual;
                if (n != null && n.boss != null) return Mathf.Max(0, n.boss.precioMejora);
            }
            return Mathf.RoundToInt(costeBase + (multiplicadorCoste * Mejoras.Instancia.ObtenerCompras(Id)));
        }
    }

    // Textos del Canvas de esta mejora (para que PanelDeslizante los mueva junto a ella).
    public RectTransform[] ElementosUI
    {
        get
        {
            List<RectTransform> lista = new List<RectTransform>();
            if (textoCoste != null) lista.Add(textoCoste.rectTransform);
            if (textoNombre != null) lista.Add(textoNombre.rectTransform);
            return lista.ToArray();
        }
    }

    private void Awake()
    {
        col = GetComponent<Collider2D>();
    }

    private void Start()
    {
        Mejoras.Instancia.AlCambiar += ActualizarTexto;
        ActualizarTexto();
    }

    private void OnDestroy()
    {
        if (Mejoras.Existe) Mejoras.Instancia.AlCambiar -= ActualizarTexto;
    }

    public void RecibirDisparo()
    {
        AudioManager.SonarInterfaz();

        if (!PuedeComprar()) return;
        if (!Dinero.Instancia.Gastar(CosteActual)) // No hay dinero suficiente
        {
            MostrarFeedback(textoSinDinero);
            return;
        }

        switch (accion)
        {
            case Accion.MasTiempo:
                Mejoras.Instancia.SumarSegundos(segundosPorMejora);
                break;
            case Accion.MasDineroPorPunto:
                Puntuacion.Instancia.MejorarConversion(cuaksPorPuntoPorMejora);
                break;
            case Accion.MasPatosNivel:
                Mejoras.Instancia.SumarPatos(patosPorMejora);
                break;
            case Accion.Boss:
                break; // Se desbloquea al registrar la compra (Id = boss de este nivel)
            case Accion.MirillaAutomatica:
                break; // Basta con registrar la compra: MirillasAutomaticas la lee de Mejoras
        }

        Mejoras.Instancia.RegistrarCompra(Id); // Sube el coste y refresca los textos
        MostrarFeedback(string.IsNullOrEmpty(textoFeedback) ? TextoPorDefecto() : textoFeedback);
    }

    // No deja comprar (ni cobra) si ya se ha llegado al límite.
    private bool PuedeComprar()
    {
        NivelData n = Mejoras.Instancia.NivelActual;

        if (accion == Accion.Boss)
            return n != null && n.boss != null && Mejoras.Instancia.TodosLosPatos && !Mejoras.Instancia.BossDesbloqueado(n);

        if (accion == Accion.MasDineroPorPunto)
            return Mejoras.Instancia.ObtenerCompras(Id) < maximoCompras;

        if (accion == Accion.MirillaAutomatica)
            return Mejoras.Instancia.ObtenerCompras(Id) < Mejoras.MaximoMirillas;

        if (n == null) return true;

        switch (accion)
        {
            case Accion.MasPatosNivel:
                return n.patosIniciales + Mejoras.Instancia.PatosExtra < n.eventos.Count;
            case Accion.MasTiempo:
                return !Mejoras.Instancia.TiempoAlMaximo;
            default:
                return true;
        }
    }

    // La mejora del boss solo se ve cuando el nivel tiene boss y ya se han conseguido todos sus patos.
    private bool BossVisible()
    {
        NivelData n = Mejoras.Instancia.NivelActual;
        return n != null && n.boss != null && Mejoras.Instancia.TodosLosPatos;
    }

    private void AplicarVisibilidadBoss()
    {
        if (accion != Accion.Boss) return;

        bool visible = BossVisible();

        // Con un PanelDeslizante, la mejora del boss entra bajando desde arriba cuando se desbloquea.
        PanelDeslizante panel = GetComponent<PanelDeslizante>();
        if (panel != null)
        {
            panel.Permitido = visible;
            return;
        }

        // Sin PanelDeslizante: simplemente aparece
        if (estabaVisible == visible) return;
        estabaVisible = visible;

        col.enabled = visible;
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true)) r.enabled = visible;
        if (textoCoste != null) textoCoste.gameObject.SetActive(visible);
        if (textoNombre != null) textoNombre.gameObject.SetActive(visible);
    }

    private string NombreBoss()
    {
        NivelData n = Mejoras.Instancia.NivelActual;
        if (n == null || n.boss == null) return "";
        return string.IsNullOrEmpty(n.boss.nombreMejora) ? n.boss.nombre : n.boss.nombreMejora;
    }

    // Texto flotante encima de la mejora.
    private void MostrarFeedback(string texto)
    {
        if (string.IsNullOrEmpty(texto) || FeedbackDisparo.Instancia == null) return;

        Bounds b = GetComponent<Collider2D>().bounds;
        FeedbackDisparo.Instancia.MostrarTexto(texto, new Vector3(b.center.x, b.max.y, transform.position.z));
    }

    private string TextoPorDefecto()
    {
        switch (accion)
        {
            case Accion.MasTiempo: return "+" + segundosPorMejora.ToString("0.#") + " segundos";
            case Accion.MasDineroPorPunto: return "+" + cuaksPorPuntoPorMejora.ToString("0.##") + " Cuaks por punto";
            case Accion.MasPatosNivel: return "+" + patosPorMejora + (patosPorMejora == 1 ? " pato" : " patos");
            case Accion.Boss: return "¡" + NombreBoss() + " desbloqueado!";
            case Accion.MirillaAutomatica: return "+1 mirilla automática";
            default: return "";
        }
    }

    private void ActualizarTexto()
    {
        AplicarVisibilidadBoss();

        if (textoNombre != null && accion == Accion.Boss)
            textoNombre.text = string.Format(formatoNombre, NombreBoss());

        if (textoCoste != null)
            textoCoste.text = PuedeComprar() ? string.Format(formatoCoste, CosteActual) : textoMaximo;
    }
}