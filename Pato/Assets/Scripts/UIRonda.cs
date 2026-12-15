using TMPro;
using UnityEngine;

// UI que solo se ve durante la ronda: puntuación y cuenta atrás.
// IMPORTANTE: ponlo en un objeto que esté siempre activo (por ejemplo el Canvas)
// y arrastra al campo "Panel" un hijo con los textos, que es el que se muestra y se oculta.
public class UIRonda : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text textoPuntuacion;
    [SerializeField] private TMP_Text textoCuentaAtras;
    [SerializeField] private string formatoPuntuacion = "Puntos: {0}";
    [SerializeField] private string formatoCuentaAtras = "{0}";
    [SerializeField] private bool segundosConDosDigitos = false;

    private TiempoRonda ronda;

    private void Start()
    {
        ronda = TiempoRonda.Instancia;
        if (ronda == null) // Escena sin ronda (p. ej. la tienda)
        {
            MostrarPanel(false);
            enabled = false;
            return;
        }

        ronda.AlIniciar += AlEmpezar;
        ronda.AlAcabar += AlTerminar;
        if (Puntuacion.Instancia != null) Puntuacion.Instancia.AlCambiar += ActualizarPuntos;

        MostrarPanel(ronda.Activa);
        ActualizarPuntos(0);
    }

    private void OnDestroy()
    {
        if (ronda != null)
        {
            ronda.AlIniciar -= AlEmpezar;
            ronda.AlAcabar -= AlTerminar;
        }
        if (Puntuacion.Instancia != null) Puntuacion.Instancia.AlCambiar -= ActualizarPuntos;
    }

    private void Update()
    {
        if (!ronda.Activa || textoCuentaAtras == null) return;
        textoCuentaAtras.text = string.Format(formatoCuentaAtras,
            UIManager.FormatoTiempo(ronda.Restante, segundosConDosDigitos));
    }

    private void AlEmpezar()
    {
        MostrarPanel(true);
        ActualizarPuntos(0);
    }

    private void AlTerminar() => MostrarPanel(false);

    private void ActualizarPuntos(int puntos)
    {
        if (textoPuntuacion != null)
            textoPuntuacion.text = string.Format(formatoPuntuacion, puntos);
    }

    private void MostrarPanel(bool visible)
    {
        if (panel != null) panel.SetActive(visible);
    }
}