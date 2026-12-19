using System;
using System.Collections.Generic;
using UnityEngine;

public enum TipoMovimientoBoss
{
    Horizontal, // Se mueve en horizontal hasta la casilla de destino y frena
    Voltereta,  // Salta dando una vuelta (gira en el eje Z) hasta la casilla de destino, normalmente de otra fila
    Descenso    // Baja hasta salir de la pantalla, cambia de casilla escondido y vuelve a subir en la de destino
}

// Un paso del circuito: cómo se mueve y a qué casilla llega.
[Serializable]
public class PasoBoss
{
    public TipoMovimientoBoss tipo;
    public int fila;
    public int columna;
}

// Un boss creado en el editor (Herramientas > Editor de Niveles > Creador de bosses).
// Un nivel puede tener un boss: aparece cuando han desaparecido todos los patos, si el jugador
// ha comprado antes la mejora que lo desbloquea.
[CreateAssetMenu(fileName = "Boss", menuName = "Feria/Boss")]
public class BossData : ScriptableObject
{
    public string nombre = "Boss";
    [Tooltip("Nombre especial que se muestra en la mejora que desbloquea a este boss.")]
    public string nombreMejora = "Boss";
    public Boss prefab;
    public bool flipSprite = false;

    [Header("Combate")]
    [Tooltip("Disparos necesarios para derrotarlo.")]
    public int vidas = 5;
    [Tooltip("Puntos que da al derrotarlo.")]
    public int puntos = 100;
    [Tooltip("Velocidad (unidades por segundo) a la que se va al ser derrotado. Cuanto menor, más lento.")]
    public float velocidadDerrota = 0.5f;

    [Header("Movimiento")]
    [Tooltip("Fracción del ancho de pantalla que recorre por segundo en el movimiento horizontal.")]
    public float velocidadMovimiento = 0.4f;
    [Tooltip("Segundos que se queda quieto al acabar cada movimiento.")]
    public float pausaEntrePasos = 0.3f;
    public float duracionVoltereta = 0.8f;
    [Tooltip("Altura del salto de la voltereta (fracción del alto de pantalla).")]
    public float alturaVoltereta = 0.12f;
    public int vueltasVoltereta = 1;
    [Tooltip("Segundos que se queda escondido fuera de pantalla en el descenso.")]
    public float pausaOculto = 0.5f;

    [Header("Circuito")]
    // Casilla de partida de REFERENCIA: solo sirve para dibujar y comprobar el circuito en el editor.
    // La casilla real de salida se elige en el nivel.
    public int inicioFila = 3;
    public int inicioColumna = 2;
    // Pasos del circuito, en orden. Al acabar el último vuelve a empezar por el primero.
    public List<PasoBoss> circuito = new List<PasoBoss>();

    [Header("Capa de dibujado")]
    public string capaSorting = "";        // Sorting Layer. Vacío = la que tenga el prefab
    public int ordenEnCapa = 0;            // Extra que se suma al orden del prefab y al orden de la fila del nivel
}