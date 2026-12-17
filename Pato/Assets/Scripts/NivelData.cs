using System;
using System.Collections.Generic;
using UnityEngine;

// Un pato que aparece en el nivel: qué pato, en qué casilla del mapa y en qué segundo.
[Serializable]
public class EventoSpawn
{
    public float tiempo = 0f;   // Segundo en el que sale
    public PatoData pato;       // Qué pato sale
    public int fila = 2;        // 0 = frente (abajo) ... última = fondo (arriba)
    public int columna = 2;     // 0 = izquierda ... última = derecha

    public EventoSpawn Clonar() => (EventoSpawn)MemberwiseClone();
}

// Asset de nivel: se crea desde Herramientas > Editor de Niveles.
[CreateAssetMenu(fileName = "Nivel", menuName = "Feria/Nivel")]
public class NivelData : ScriptableObject
{
    // Duración MÁXIMA del nivel. Todos los niveles empiezan con DuracionInicial y las mejoras
    // de tiempo la van subiendo hasta este límite.
    public const float DuracionInicial = 5f;
    public float duracion = 60f;
    public int patosIniciales = 1;       // Cuántos patos de la lista aparecen al inicio (los primeros por orden)
    public bool repetir = false;         // Repite los patos en bucle (en ese caso no sale el personaje final)
    public List<EventoSpawn> eventos = new List<EventoSpawn>();
}