using UnityEngine;

// Un boss creado en el editor (Herramientas > Editor de Niveles > Creador de bosses).
// Aquí solo está lo que tienen TODOS los bosses. El movimiento de cada boss vive en su propio script
// (Boss_1, Boss_2...), que hereda de Boss y va en el prefab.
//
// Un nivel puede tener un boss: aparece cuando han desaparecido todos los patos, si el jugador
// ha comprado antes la mejora que lo desbloquea.
[CreateAssetMenu(fileName = "Boss", menuName = "Feria/Boss")]
public class BossData : ScriptableObject
{
    public string nombre = "Boss";
    [Tooltip("Nombre especial que se muestra en la mejora que desbloquea a este boss.")]
    public string nombreMejora = "Boss";
    [Tooltip("Cuaks que cuesta la mejora que desbloquea a este boss.")]
    public int precioMejora = 100;
    public Boss prefab;
    public bool flipSprite = false;

    [Header("Combate")]
    [Tooltip("Disparos necesarios para derrotarlo.")]
    public int vidas = 5;
    [Tooltip("Puntos que da al derrotarlo.")]
    public int puntos = 100;
    [Tooltip("Velocidad (unidades por segundo) a la que se va al ser derrotado. Cuanto menor, más lento.")]
    public float velocidadDerrota = 0.5f;

    [Header("Sonido")]
    [Tooltip("Efecto de sonido que hace el boss durante su animación de derrota.")]
    public AudioClip sonidoDerrota;
    [Range(0f, 1f)] public float volumenSonidoDerrota = 1f;

    [Header("Salida")]
    // Casilla de salida por defecto: al asignar este boss a un nivel se propone esta casilla
    // (la real se elige en el nivel) y el editor del movimiento la usa como referencia para dibujar.
    public int inicioFila = 3;
    public int inicioColumna = 2;

    [Header("Capa de dibujado")]
    public string capaSorting = "";        // Sorting Layer. Vacío = la que tenga el prefab
    public int ordenEnCapa = 0;            // Extra que se suma al orden del prefab y al orden de la fila del nivel
}