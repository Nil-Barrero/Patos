using System;
using UnityEngine;

// 4t: Tiempo. Cuenta atrás de la ronda. La duración sale del nivel asignado.
public class TiempoRonda : MonoBehaviour
{
    public static TiempoRonda Instancia { get; private set; }

    [SerializeField] private NivelData nivel;
    [SerializeField] private float duracionPorDefecto = 30f; // Si no hay nivel asignado
    [SerializeField] private bool iniciarAlComenzar = false;

    private float duracionExtra; // Tiempo comprado con los incrementales

    public NivelData Nivel => nivel;
    public float Restante { get; private set; }
    public bool Activa { get; private set; }

    public event Action AlIniciar;
    public event Action AlAcabar;

    private void Awake()
    {
        if (Instancia != null && Instancia != this) { Destroy(gameObject); return; }
        Instancia = this;
    }

    private void Start()
    {
        if (iniciarAlComenzar) IniciarRonda();
    }

    private void Update()
    {
        if (!Activa) return;

        Restante -= Time.deltaTime;
        if (Restante <= 0f)
        {
            Restante = 0f;
            Terminar();
        }
    }

    public void IniciarRonda()
    {
        float baseNivel = nivel != null ? nivel.duracion : duracionPorDefecto;
        Restante = baseNivel + duracionExtra;
        Activa = true;
        Puntuacion.Instancia.Reiniciar();
        AlIniciar?.Invoke();
    }

    private void Terminar()
    {
        Activa = false;
        Puntuacion.Instancia.ConvertirADinero();
        AlAcabar?.Invoke();
    }

    public void CambiarNivel(NivelData nuevo) => nivel = nuevo;

    public void AumentarDuracion(float segundos) => duracionExtra += segundos;
}