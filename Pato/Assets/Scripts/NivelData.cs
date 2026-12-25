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

    // Boss del nivel (opcional). Sale cuando han desaparecido todos los patos, si el jugador ha comprado su mejora.
    public BossData boss;
    public int bossFila = 3;
    public int bossColumna = 2;

    // Orden en la capa (Sorting Order) de los patos según la fila donde salen.
    // Posición 0 = fila 0 (frente). Mayor número = se dibuja más delante. Se edita en el editor de niveles.
    public int[] ordenPorFila = new int[0];

    // Por defecto las filas del frente se dibujan encima de las del fondo.
    public static int OrdenPorDefecto(int fila) => RejillaNivel.Filas - 1 - fila;

    public int OrdenFila(int fila)
    {
        if (ordenPorFila != null && fila >= 0 && fila < ordenPorFila.Length) return ordenPorFila[fila];
        return OrdenPorDefecto(fila);
    }

    // Ajusta la lista al número de filas actual, conservando lo ya guardado.
    public void AsegurarOrdenFilas()
    {
        int n = RejillaNivel.Filas;
        if (ordenPorFila != null && ordenPorFila.Length == n) return;

        int[] nuevo = new int[n];
        for (int i = 0; i < n; i++)
            nuevo[i] = (ordenPorFila != null && i < ordenPorFila.Length) ? ordenPorFila[i] : OrdenPorDefecto(i);
        ordenPorFila = nuevo;
    }
}