using System;
using System.Collections.Generic;
using UnityEngine;

public enum PatronMovimiento { Estatico, Horizontal, Vertical, Circular, Ocho, Zigzag, Diagonal }

// Un pato que aparece en el nivel. Posiciones en coordenadas de pantalla (0 a 1),
// así el nivel se ve igual en cualquier resolución.
[Serializable]
public class EventoSpawn
{
    public float tiempo = 0f;            // Segundos desde el inicio de la ronda
    public Pato prefab;                  // Qué pato aparece
    [Range(0f, 1f)] public float posX = 0.5f;      // Dónde aparece (horizontal)
    [Range(0.05f, 0.95f)] public float altura = 0.6f; // Altura a la que se queda moviéndose
    public PatronMovimiento patron = PatronMovimiento.Horizontal;
    public float amplitud = 0.2f;        // Tamaño del movimiento (fracción del ancho de pantalla)
    public float velocidad = 1.5f;       // Velocidad del patrón
    public float tiempoEnPantalla = 4f;  // Cuánto se mueve antes de bajar

    [Header("Capa de dibujado")]
    public string capaSorting = "";      // Sorting Layer. Vacío = la que tenga el prefab
    public int ordenEnCapa = 0;          // Se suma al orden del prefab (mayor = más delante)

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

// Calcula la posición (en coordenadas de pantalla 0-1) del pato según su patrón.
// Lo usan tanto el juego como el editor, así la vista previa es exacta.
public static class Patrones
{
    public static Vector2 Evaluar(EventoSpawn e, float t, float aspect)
    {
        float w = e.velocidad * t;
        float ax = e.amplitud;
        float ay = e.amplitud / Mathf.Max(0.1f, aspect); // Corrige para que los círculos no salgan ovalados
        float x = e.posX;
        float y = e.altura;

        switch (e.patron)
        {
            case PatronMovimiento.Horizontal: x += ax * Mathf.Sin(w); break;
            case PatronMovimiento.Vertical: y += ay * Mathf.Sin(w); break;
            case PatronMovimiento.Circular:
                x += ax * Mathf.Sin(w);
                y += ay * (Mathf.Cos(w) - 1f);
                break;
            case PatronMovimiento.Ocho:
                x += ax * Mathf.Sin(w);
                y += ay * 0.5f * Mathf.Sin(2f * w);
                break;
            case PatronMovimiento.Zigzag:
                x += ax * Triangulo(w);
                y += ay * 0.5f * Triangulo(2f * w);
                break;
            case PatronMovimiento.Diagonal:
                x += ax * Mathf.Sin(w);
                y += ay * Mathf.Sin(w);
                break;
        }
        return new Vector2(x, y);
    }

    private static float Triangulo(float w) => (2f / Mathf.PI) * Mathf.Asin(Mathf.Sin(w));
}