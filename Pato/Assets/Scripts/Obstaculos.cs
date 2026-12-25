using UnityEngine;

// Obstáculo (arbusto, valla, roca...). Si está más delante que un pato (según su Sorting Layer y su orden
// en la capa), el disparo lo recibe el obstáculo y el pato de detrás no se entera.
// Necesita un Collider2D con la forma del obstáculo (PolygonCollider2D se ajusta bien al sprite) y un SpriteRenderer.
[RequireComponent(typeof(Collider2D))]
public class Obstaculo : MonoBehaviour, IDisparable
{
    public void RecibirDisparo()
    {
        // No hace nada: solo absorbe el disparo. El agujero de bala lo pone Disparo.
    }
}