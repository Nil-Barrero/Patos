using UnityEngine;

// 1r: Disparo. Click izquierdo -> impacta en lo que haya bajo el ratón.
// Si hay varios objetos disparables solapados, impacta en el que se ve más delante
// (por Sorting Layer y orden en la capa). Un Obstaculo que esté delante de un pato recibe el disparo en su lugar.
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

        AudioManager.SonarDisparo();

        Vector2 posicion = camara.ScreenToWorldPoint(Input.mousePosition);
        Collider2D[] impactos = Physics2D.OverlapPointAll(posicion, capasDisparables);

        IDisparable elegido = null;
        Collider2D colisionElegida = null;
        int mejorCapa = int.MinValue, mejorOrden = int.MinValue;
        bool mejorEsObstaculo = false;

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

            bool esObstaculo = c.GetComponent<Obstaculo>() != null;
            bool delante = capa > mejorCapa || (capa == mejorCapa && orden > mejorOrden);
            bool empate = capa == mejorCapa && orden == mejorOrden;

            // En un empate gana lo que no es obstáculo: el obstáculo tiene que estar estrictamente delante.
            if (elegido == null || delante || (empate && mejorEsObstaculo && !esObstaculo))
            {
                elegido = d;
                colisionElegida = c;
                mejorCapa = capa;
                mejorOrden = orden;
                mejorEsObstaculo = esObstaculo;
            }
        }

        if (elegido == null) return;

        elegido.RecibirDisparo();

        // Agujero de bala en el punto del impacto (los patos se lo llevan consigo)
        if (FeedbackDisparo.Instancia != null && colisionElegida != null)
        {
            bool esPato = colisionElegida.GetComponent<Pato>() != null || colisionElegida.GetComponent<Boss>() != null;
            FeedbackDisparo.Instancia.AgujeroDeBala(posicion, colisionElegida.transform, esPato);
        }
    }
}