using System;
using UnityEngine;

// 6t: Dinero. Guarda el dinero y lo gasta cuando es debido.
public class Dinero : MonoBehaviour
{
    public static Dinero Instancia { get; private set; }

    public int Cantidad { get; private set; }
    public event Action<int> AlCambiar;

    private void Awake()
    {
        if (Instancia != null && Instancia != this) { Destroy(gameObject); return; }
        Instancia = this;
    }

    public void Ganar(int cantidad)
    {
        if (cantidad <= 0) return;
        Cantidad += cantidad;
        AlCambiar?.Invoke(Cantidad);
    }

    public bool PuedePagar(int coste) => Cantidad >= coste;

    // Devuelve true si se pudo pagar.
    public bool Gastar(int coste)
    {
        if (coste < 0 || Cantidad < coste) return false;
        Cantidad -= coste;
        AlCambiar?.Invoke(Cantidad);
        return true;
    }
}
