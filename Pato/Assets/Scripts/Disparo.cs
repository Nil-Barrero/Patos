using UnityEngine;

// 1r: Disparo. Click izquierdo -> impacta en lo que haya bajo el ratón.
// Si hay varios objetos disparables solapados, impacta en el que se ve más delante.
public class Disparo : MonoBehaviour
{
    [SerializeField] private Camera camara;
    [SerializeField] private LayerMask capasDisparables = ~0;
    [SerializeField] private float tiempoEntreDisparos = 0.15f;

    private float proximoDisparo;

    private void Update()
    {
        if (Input.GetMouseButtonDown(0) && Time.time >= proximoDisparo)
        {
            proximoDisparo = Time.time + tiempoEntreDisparos;
            Disparar();
        }
    }

    private void Disparar()
    {
        // La cámara se vuelve a buscar si no existe (p. ej. tras cambiar de escena, la anterior se destruye).
        if (camara == null) camara = Camera.main;
        if (camara == null) return;

        Vector2 posicion = camara.ScreenToWorldPoint(Input.mousePosition);
        Collider2D[] impactos = Physics2D.OverlapPointAll(posicion, capasDisparables);

        IDisparable elegido = null;
        int mejorCapa = int.MinValue, mejorOrden = int.MinValue;

        foreach (Collider2D c in impactos)
        {
            IDisparable d = c.GetComponent<IDisparable>();
            if (d == null) continue;

            int capa = int.MinValue, orden = int.MinValue;
            SpriteRenderer sr = c.GetComponentInChildren<SpriteRenderer>();
            if (sr != null)
            {
                capa = SortingLayer.GetLayerValueFromID(sr.sortingLayerID);
                orden = sr.sortingOrder;
            }

            if (elegido == null || capa > mejorCapa || (capa == mejorCapa && orden > mejorOrden))
            {
                elegido = d;
                mejorCapa = capa;
                mejorOrden = orden;
            }
        }

        if (elegido != null) elegido.RecibirDisparo();
    }
}