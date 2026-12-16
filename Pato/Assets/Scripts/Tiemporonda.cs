using System;
using UnityEngine;

// 4t: Tiempo. Cuenta atrás de la ronda.
// Todas las rondas empiezan con 5 s y las mejoras la alargan hasta la duración máxima del nivel.
public class TiempoRonda : MonoBehaviour
{
    public static TiempoRonda Instancia { get; private set; }

    [SerializeField] private NivelData nivel;
    [SerializeField] private bool iniciarAlComenzar = false;

    public NivelData Nivel => nivel;
    public float Restante { get; private set; }
    public bool Activa { get; private set; }
    public bool Pausada { get; private set; } // Cuenta atrás congelada (ronda activa, pero el reloj no corre)

    public event Action AlIniciar;
    public event Action AlAcabar;

    private void Awake()
    {
        if (Instancia != null && Instancia != this) { Destroy(gameObject); return; }
        Instancia = this;
        Mejoras.Instancia.RegistrarNivel(nivel);
    }

    private void Start()
    {
        if (iniciarAlComenzar) IniciarRonda();
    }

    private void Update()
    {
        if (!Activa || Pausada) return;

        Restante -= Time.deltaTime;
        if (Restante <= 0f)
        {
            Restante = 0f;
            FinalizarRonda();
        }
    }

    public void IniciarRonda()
    {
        Restante = Mejoras.Instancia.DuracionTotal; // 5 s + mejoras, con tope en la duración máxima del nivel
        Activa = true;
        Pausada = false;
        Puntuacion.Instancia.Reiniciar();
        AlIniciar?.Invoke();
    }

    // Congela la cuenta atrás (la ronda sigue activa).
    public void Pausar()
    {
        if (Activa) Pausada = true;
    }

    // Termina la ronda: convierte los puntos en dinero y avisa.
    public void FinalizarRonda()
    {
        if (!Activa) return;

        Activa = false;
        Pausada = false;
        Puntuacion.Instancia.ConvertirADinero();
        AlAcabar?.Invoke();
    }

    public void CambiarNivel(NivelData nuevo)
    {
        nivel = nuevo;
        Mejoras.Instancia.RegistrarNivel(nivel);
    }
}