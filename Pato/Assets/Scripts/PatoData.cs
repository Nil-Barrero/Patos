using UnityEngine;

// Por ahora solo hay estos dos movimientos. Para añadir más, agrégalos AL FINAL de la lista
// y añade su caso en Patrones.Evaluar.
public enum PatronMovimiento { Horizontal, Vertical }

public enum DireccionHorizontal { Derecha, Izquierda }

// Un tipo de pato creado en el editor (Herramientas > Editor de Niveles > Creador de patos).
// El nivel solo dice qué pato sale, en qué casilla y en qué segundo.
[CreateAssetMenu(fileName = "Pato", menuName = "Feria/Pato")]
public class PatoData : ScriptableObject
{
    public string nombre = "Pato";
    public Pato prefab;
    public bool flipSprite = false; // Gira el pato en horizontal

    [Header("Movimiento")]
    public PatronMovimiento patron = PatronMovimiento.Horizontal;
    public DireccionHorizontal direccion = DireccionHorizontal.Derecha; // Solo para el movimiento horizontal
    [Tooltip("true: al llegar al final del recorrido el pato desaparece (baja).\nfalse: regresa por el mismo camino en bucle hasta que acaba su tiempo en pantalla.")]
    public bool desapareceAlFinal = true;
    public float amplitud = 0.3f;          // Recorrido: distancia hasta el final (fracción del ancho de pantalla)
    public float velocidad = 0.3f;         // Fracción de pantalla que recorre por segundo
    public float tiempoEnPantalla = 4f;    // Cuánto se mueve antes de bajar

    [Header("Capa de dibujado")]
    public string capaSorting = "";        // Sorting Layer. Vacío = la que tenga el prefab
    public int ordenEnCapa = 0;            // Extra que se suma al orden del prefab y al orden de la fila del nivel
}