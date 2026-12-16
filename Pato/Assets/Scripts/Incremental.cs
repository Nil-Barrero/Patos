using TMPro;
using UnityEngine;

// 3r: Incremental. Objeto al que se dispara, paga y según la acción hace una cosa u otra.
// Muestra su coste en un texto y lo actualiza al comprar.
[RequireComponent(typeof(Collider2D))]
public class Incremental : MonoBehaviour, IDisparable
{
    public enum Accion
    {
        MejorarPatoNormal,
        MejorarPatoDorado,
        MejorarPatoRapido,
        MasTiempo,          // +segundosPorMejora a la duración del nivel
        MasDineroPorPunto,
        MasPatosNivel       // +patosPorMejora patos más en el nivel
    }

    [SerializeField] private Accion accion;
    [SerializeField] private int costeBase = 10;
    [SerializeField] private float multiplicadorCoste = 1.5f; // El coste sube con cada compra
    [SerializeField] private float segundosPorMejora = 5f;
    [SerializeField] private int patosPorMejora = 1;

    [Header("Texto del coste")]
    [SerializeField] private TMP_Text textoCoste;
    [SerializeField] private string formatoCoste = "{0} Cuaks";
    [SerializeField] private string textoMaximo = "MAX";

    private string Id => accion.ToString(); // Las compras se guardan por acción en Mejoras (persisten entre escenas)

    public int CosteActual =>
        Mathf.RoundToInt(costeBase + Mathf.Pow(multiplicadorCoste, Mejoras.Instancia.ObtenerCompras(Id)));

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
        if (!Dinero.Instancia.Gastar(CosteActual)) return; // No hay dinero suficiente

        switch (accion)
        {
            case Accion.MejorarPatoNormal:
                Puntuacion.Instancia.MejorarValor(TipoPato.Normal, 1);
                break;
            case Accion.MejorarPatoDorado:
                Puntuacion.Instancia.MejorarValor(TipoPato.Dorado, 1);
                break;
            case Accion.MejorarPatoRapido:
                Puntuacion.Instancia.MejorarValor(TipoPato.Rapido, 1);
                break;
            case Accion.MasTiempo:
                Mejoras.Instancia.SumarSegundos(segundosPorMejora);
                break;
            case Accion.MasDineroPorPunto:
                Puntuacion.Instancia.MejorarConversion(0.1f);
                break;
            case Accion.MasPatosNivel:
                Mejoras.Instancia.SumarPatos(patosPorMejora);
                break;
        }

        Mejoras.Instancia.RegistrarCompra(Id); // Sube el coste y refresca los textos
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

    private void ActualizarTexto()
    {
        if (textoCoste == null) return;
        textoCoste.text = PuedeComprar() ? string.Format(formatoCoste, CosteActual) : textoMaximo;
    }
}