using System;
using UnityEngine;

public enum TipoPato { Normal, Dorado, Rapido }

// 5t: Puntuación. Guarda los puntos de la ronda y al acabar el tiempo los convierte en dinero.
// También guarda cuántos puntos vale cada tipo de pato (lo mejoran los Incrementales).
public class Puntuacion : MonoBehaviour
{
    public static Puntuacion Instancia { get; private set; }

    [Header("Puntos base por tipo de pato (orden del enum TipoPato)")]
    [SerializeField] private int[] puntosPorTipo = { 1, 5, 3 };

    [Header("Conversión")]
    [SerializeField] private float dineroPorPunto = 1f;

    public int Puntos { get; private set; }
    public event Action<int> AlCambiar;

    private void Awake()
    {
        if (Instancia != null && Instancia != this) { Destroy(gameObject); return; }
        Instancia = this;
    }

    public int ObtenerValor(TipoPato tipo) => puntosPorTipo[(int)tipo];

    // Cuaks que se reciben por cada punto al acabar la ronda.
    public float DineroPorPunto => dineroPorPunto;
    public event Action AlCambiarConversion;

    public void MejorarConversion(float cantidad)
    {
        dineroPorPunto += cantidad;
        AlCambiarConversion?.Invoke();
    }

    public void Sumar(int cantidad)
    {
        Puntos += cantidad;
        AlCambiar?.Invoke(Puntos);
    }

    public void Reiniciar()
    {
        Puntos = 0;
        AlCambiar?.Invoke(Puntos);
    }

    // Se llama cuando termina el tiempo.
    public int ConvertirADinero()
    {
        int ganado = Mathf.FloorToInt(Puntos * dineroPorPunto);
        Dinero.Instancia.Ganar(ganado);
        Reiniciar();
        return ganado;
    }
}