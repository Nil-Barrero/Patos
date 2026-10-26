using System;
using UnityEngine;

// 3r: Incremental. Objeto al que se dispara, paga y según la acción hace una cosa u otra.
[RequireComponent(typeof(Collider2D))]
public class Incremental : MonoBehaviour, IDisparable
{
    public enum Accion
    {
        MejorarPatoNormal,
        MejorarPatoDorado,
        MejorarPatoRapido,
        MasTiempo,
        MasDineroPorPunto
    }

    [SerializeField] private Accion accion;
    [SerializeField] private int costeBase = 10;
    [SerializeField] private float multiplicadorCoste = 1.5f; // El coste sube con cada compra

    private int nivel;

    public int CosteActual => Mathf.RoundToInt(costeBase * Mathf.Pow(multiplicadorCoste, nivel));

    public void RecibirDisparo()
    {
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
                TiempoRonda.Instancia.AumentarDuracion(2f);
                break;
            case Accion.MasDineroPorPunto:
                Puntuacion.Instancia.MejorarConversion(0.1f);
                break;
        }

        nivel++;
    }
}