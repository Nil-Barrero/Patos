using UnityEngine;

// Calcula la posición (coordenadas de pantalla 0-1) de un pato según su movimiento.
// Lo usan tanto el juego como el editor, así la vista previa es exacta.
public static class Patrones
{
    // inicio    = casilla donde se queda el pato (posición al empezar a moverse)
    // t         = segundos desde que empezó a moverse
    // terminado = true cuando llega al final del recorrido y debe desaparecer
    public static Vector2 Evaluar(PatoData d, Vector2 inicio, float t, float aspect, out bool terminado)
    {
        terminado = false;

        float recorrido = Mathf.Max(0.0001f, d.amplitud);
        float distancia = Mathf.Max(0f, d.velocidad) * t;
        float avance;

        if (d.desapareceAlFinal)
        {
            avance = Mathf.Min(distancia, recorrido);
            terminado = distancia >= recorrido;
        }
        else
        {
            avance = Mathf.PingPong(distancia, recorrido); // Va y vuelve por el mismo camino
        }

        Vector2 pos = inicio;
        switch (d.patron)
        {
            case PatronMovimiento.Horizontal:
                pos.x += (d.direccion == DireccionHorizontal.Derecha ? 1f : -1f) * avance;
                break;

            case PatronMovimiento.Vertical:
                // Empieza subiendo. Se divide por el aspecto para que 0.3 mida lo mismo en horizontal y en vertical.
                pos.y += avance / Mathf.Max(0.1f, aspect);
                break;
        }
        return pos;
    }
}