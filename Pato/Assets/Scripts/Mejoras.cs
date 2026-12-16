using System;
using System.Collections.Generic;
using UnityEngine;

// Guarda las mejoras compradas que afectan al nivel. Es persistente entre escenas
// (se crea sola la primera vez que se usa), así no se pierden al cambiar de escena.
public class Mejoras : MonoBehaviour
{
    private static Mejoras instancia;

    public static bool Existe => instancia != null;

    public static Mejoras Instancia
    {
        get
        {
            if (instancia == null)
            {
                GameObject go = new GameObject("Mejoras");
                instancia = go.AddComponent<Mejoras>();
            }
            return instancia;
        }
    }

    // Se dispara cuando cambia cualquier dato de mejoras (para refrescar la UI).
    public event Action AlCambiar;

    public int PatosExtra { get; private set; }
    public float SegundosExtra { get; private set; }

    // Último nivel cargado (lo registra TiempoRonda). Permite mostrar los datos también en la tienda.
    public NivelData NivelActual { get; private set; }

    private readonly Dictionary<string, int> compras = new Dictionary<string, int>();

    // Patos que aparecerán en el nivel (sin pasarse de los que tiene el nivel).
    public int PatosTotales
    {
        get
        {
            if (NivelActual == null) return 1 + PatosExtra;
            return Mathf.Min(NivelActual.patosIniciales + PatosExtra, NivelActual.eventos.Count);
        }
    }

    // Duración del nivel en segundos, contando las mejoras de tiempo.
    public float DuracionTotal
    {
        get
        {
            float d = NivelData.DuracionInicial + SegundosExtra;
            if (NivelActual != null) d = Mathf.Min(d, NivelActual.duracion); // Tope: duración máxima del nivel
            return d;
        }
    }

    // True si ya no se puede subir más el tiempo de este nivel.
    public bool TiempoAlMaximo => NivelActual != null && DuracionTotal >= NivelActual.duracion;

    private void Awake()
    {
        if (instancia != null && instancia != this) { Destroy(gameObject); return; }
        instancia = this;
        DontDestroyOnLoad(gameObject);
    }

    public void RegistrarNivel(NivelData nivel)
    {
        NivelActual = nivel;
        AlCambiar?.Invoke();
    }

    public void SumarPatos(int cantidad)
    {
        PatosExtra += cantidad;
        AlCambiar?.Invoke();
    }

    public void SumarSegundos(float segundos)
    {
        SegundosExtra += segundos;
        AlCambiar?.Invoke();
    }

    // Cuántas veces se ha comprado una mejora (para que su coste no se reinicie al cambiar de escena).
    public int ObtenerCompras(string id) => compras.TryGetValue(id, out int n) ? n : 0;

    public void RegistrarCompra(string id)
    {
        compras[id] = ObtenerCompras(id) + 1;
        AlCambiar?.Invoke();
    }
}