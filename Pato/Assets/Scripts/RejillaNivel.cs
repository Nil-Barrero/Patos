using UnityEngine;

// Casillas del mapa donde pueden aparecer los patos: 6 filas x 5 columnas.
// Las posiciones están en coordenadas de pantalla: (0,0) = esquina inferior izquierda, (1,1) = superior derecha.
// Los niveles guardan solo "fila" y "columna", así que si cambias los valores de aquí
// se actualizan TODOS los niveles a la vez.
public static class RejillaNivel
{
    // =====================================================================================
    //  MODIFICA AQUÍ LAS ALTURAS Y LAS POSICIONES
    // =====================================================================================

    // ALTURA de cada fila (0 = borde de abajo de la pantalla, 1 = borde de arriba).
    //   Posición 0 = FILA 0 = FRENTE de la pantalla (abajo)
    //   Posición 5 = FILA 5 = FONDO (arriba)
    // Si añades o quitas valores, el editor y el juego se adaptan solos al nuevo número de filas.
    public static readonly float[] AlturasFilas = { 0.12f, 0.26f, 0.40f, 0.54f, 0.68f, 0.82f };

    // POSICIÓN HORIZONTAL de cada columna (0 = borde izquierdo, 1 = borde derecho).
    //   Columna 0 = izquierda, 1 = entre izquierda y centro, 2 = centro,
    //   3 = entre centro y derecha, 4 = derecha.
    public static readonly float[] PosicionesColumnas = { 0.10f, 0.30f, 0.50f, 0.70f, 0.90f };

    // =====================================================================================

    public static int Filas => AlturasFilas.Length;
    public static int Columnas => PosicionesColumnas.Length;

    // Posición (en coordenadas de pantalla 0-1) del centro de una casilla.
    public static Vector2 Posicion(int fila, int columna)
    {
        fila = Mathf.Clamp(fila, 0, Filas - 1);
        columna = Mathf.Clamp(columna, 0, Columnas - 1);
        return new Vector2(PosicionesColumnas[columna], AlturasFilas[fila]);
    }

    public static string NombreFila(int fila)
    {
        if (fila == 0) return "F0 frente";
        if (fila == Filas - 1) return "F" + fila + " fondo";
        return "F" + fila;
    }

    public static string NombreColumna(int columna)
    {
        if (columna == 0) return "C0 izquierda";
        if (columna == Columnas - 1) return "C" + columna + " derecha";
        if (columna == Columnas / 2 && Columnas % 2 == 1) return "C" + columna + " centro";
        return "C" + columna;
    }
}