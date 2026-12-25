using System.Globalization;
using TMPro;
using UnityEngine;

// Muestra en texto los datos persistentes: Ducks, Time y Cuaks (dinero).
// Ponlo en un objeto de cada escena donde quieras ver esos datos (no hace falta que sea persistente).
public class UIManager : MonoBehaviour
{
    [Header("Textos")]
    [SerializeField] private TMP_Text textoDucks;
    [SerializeField] private TMP_Text textoTime;
    [SerializeField] private TMP_Text textoCuaks;
    [Tooltip("Cuaks que da cada punto (mejora de dinero por punto).")]
    [SerializeField] private TMP_Text textoConversion;

    [Header("Formatos ({0} = valor)")]
    [SerializeField] private string formatoDucks = "Ducks: {0}";
    [SerializeField] private string formatoTime = "Time: {0}";
    [SerializeField] private string formatoCuaks = "Cuaks: {0}";
    [SerializeField] private string formatoConversion = "1p = {0} Cuaks";
    [SerializeField] private bool segundosConDosDigitos = false; // false: 0:5   true: 0:05

    private void Start()
    {
        if (Dinero.Instancia != null) Dinero.Instancia.AlCambiar += ActualizarCuaks;
        Mejoras.Instancia.AlCambiar += ActualizarMejoras;
        if (Puntuacion.Instancia != null) Puntuacion.Instancia.AlCambiarConversion += ActualizarConversion;

        ActualizarCuaks();
        ActualizarMejoras();
        ActualizarConversion();
    }

    // Las instancias persistentes sobreviven a la escena, así que hay que desuscribirse
    // o intentarán escribir en textos que ya no existen.
    private void OnDestroy()
    {
        if (Dinero.Instancia != null) Dinero.Instancia.AlCambiar -= ActualizarCuaks;
        if (Mejoras.Existe) Mejoras.Instancia.AlCambiar -= ActualizarMejoras;
        if (Puntuacion.Instancia != null) Puntuacion.Instancia.AlCambiarConversion -= ActualizarConversion;
    }

    private void ActualizarCuaks(int _ = 0)
    {
        if (textoCuaks == null) return;
        int cantidad = Dinero.Instancia != null ? Dinero.Instancia.Cantidad : 0;
        textoCuaks.text = string.Format(formatoCuaks, cantidad);
    }

    private void ActualizarConversion()
    {
        if (textoConversion == null) return;
        float valor = Puntuacion.Instancia != null ? Puntuacion.Instancia.DineroPorPunto : 1f;
        textoConversion.text = string.Format(formatoConversion, valor.ToString("0.##"));
    }

    private void ActualizarMejoras()
    {
        if (textoDucks != null)
            textoDucks.text = string.Format(formatoDucks, Mejoras.Instancia.PatosTotales);

        if (textoTime != null)
            textoTime.text = string.Format(formatoTime, FormatoTiempo(Mejoras.Instancia.DuracionTotal, segundosConDosDigitos));
    }

    // 5 s -> "0:5"   65.5 s -> "1:5.5"   (con dosDigitos: "0:05", "1:05.5")
    public static string FormatoTiempo(float segundos, bool dosDigitos = false)
    {
        segundos = Mathf.Round(Mathf.Max(0f, segundos) * 10f) / 10f; // Evita que salga "0:60"
        int minutos = Mathf.FloorToInt(segundos / 60f);
        float resto = segundos - minutos * 60f;
        string s = resto.ToString(dosDigitos ? "00.#" : "0.#", CultureInfo.InvariantCulture);
        return minutos + ":" + s;
    }
}