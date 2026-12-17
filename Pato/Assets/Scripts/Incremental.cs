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
        MasDineroPorPunto = 4,  // +cuaksPorPuntoPorMejora Cuaks por cada punto
        MasPatosNivel = 5       // +patosPorMejora patos más en el nivel
    }

    [SerializeField] private Accion accion = Accion.MasTiempo;
    [SerializeField] private int costeBase = 10;
    [SerializeField] private float multiplicadorCoste = 1.5f; // Lo que sube el coste con cada compra (coste = base + multiplicador * compras)
    [SerializeField] private float segundosPorMejora = 5f;
    [SerializeField] private int patosPorMejora = 1;
    [SerializeField] private float cuaksPorPuntoPorMejora = 0.1f;

    [Header("Texto del coste")]
    [SerializeField] private TMP_Text textoCoste;
    [SerializeField] private string formatoCoste = "{0} Cuaks";
    [SerializeField] private string textoMaximo = "MAX";

    [Header("Feedback al disparar")]
    [Tooltip("Texto que sale al comprar. Vacío = uno automático según la acción (por ejemplo \"+5 segundos\").")]
    [SerializeField] private string textoFeedback = "";
    [Tooltip("Opcional: texto que sale si no hay Cuaks suficientes. Vacío = no sale nada.")]
    [SerializeField] private string textoSinDinero = "";

    private string Id => accion.ToString(); // Las compras se guardan por acción en Mejoras (persisten entre escenas)

    public int CosteActual =>
        Mathf.RoundToInt(costeBase + (multiplicadorCoste * Mejoras.Instancia.ObtenerCompras(Id)));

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
        }

        Mejoras.Instancia.RegistrarCompra(Id); // Sube el coste y refresca los textos
        MostrarFeedback(string.IsNullOrEmpty(textoFeedback) ? TextoPorDefecto() : textoFeedback);
    }

    // No deja comprar (ni cobra) si ya se ha llegado al límite del nivel.
    private bool PuedeComprar()
    {
        NivelData n = Mejoras.Instancia.NivelActual;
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
            default: return "";
        }
    }

    private void ActualizarTexto()
    {
        if (textoCoste == null) return;
        textoCoste.text = PuedeComprar() ? string.Format(formatoCoste, CosteActual) : textoMaximo;
    }
}