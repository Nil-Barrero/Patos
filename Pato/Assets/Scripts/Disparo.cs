using UnityEngine;

// 1r: Disparo. Click izquierdo -> impacta en lo que haya bajo el ratón.
// Si hay varios objetos disparables solapados, impacta en el que se ve más delante
// (por Sorting Layer y orden en la capa). Un Obstaculo que esté delante de un pato recibe el disparo en su lugar.
// Después de cada disparo hay que esperar el tiempo de recarga para volver a disparar.
public class Disparo : MonoBehaviour
{
    [SerializeField] private Camera camara;
    [SerializeField] private LayerMask capasDisparables = ~0;
    [Tooltip("Segundos que hay que esperar después de cada disparo para volver a disparar.")]
    [SerializeField] private float tiempoRecarga = 1f;
    [Tooltip("Marcado: el sonido de recarga suena cuando acaba la recarga. Desmarcado: suena al disparar.")]
    [SerializeField] private bool sonidoRecargaAlFinal = false;

    // Estado de la recarga. Es estático para que la mirilla (y cualquier otro script) lo pueda leer
    // desde cualquier escena, y para que la recarga continúe si se cambia de escena a mitad.
    private static float ultimoDisparo = -999f;
    private static float duracionRecarga = 1f;

    // 0 = acabas de disparar, 1 = recarga terminada (listo para disparar).
    public static float ProgresoRecarga =>
        duracionRecarga <= 0f ? 1f : Mathf.Clamp01((Time.time - ultimoDisparo) / duracionRecarga);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        ultimoDisparo = -999f;
        duracionRecarga = 1f;
    }

    private void Update()
    {
        if (Input.GetMouseButtonDown(0) && ProgresoRecarga >= 1f) Disparar();
    }

    private void Disparar()
    {
        // La cámara se vuelve a buscar si no existe (p. ej. tras cambiar de escena, la anterior se destruye).
        if (camara == null) camara = Camera.main;
        if (camara == null) return;

        // Empieza la recarga
        ultimoDisparo = Time.time;
        duracionRecarga = Mathf.Max(0f, tiempoRecarga);

        AudioManager.SonarDisparo();
        AudioManager.SonarRecarga(sonidoRecargaAlFinal ? duracionRecarga : 0f);

        Vector2 posicion = camara.ScreenToWorldPoint(Input.mousePosition);
        IDisparable elegido = BuscarObjetivo(posicion, capasDisparables, out Collider2D colisionElegida);

        if (elegido == null) return;

        elegido.RecibirDisparo();

        // Agujero de bala en el punto del impacto (los patos y el boss se lo llevan consigo)
        if (FeedbackDisparo.Instancia != null && colisionElegida != null)
        {
            bool esPato = colisionElegida.GetComponent<Pato>() != null || colisionElegida.GetComponent<Boss>() != null;
            FeedbackDisparo.Instancia.AgujeroDeBala(posicion, colisionElegida.transform, esPato);
        }
    }

    // Lo que recibiría un disparo en ese punto (lo que se ve más delante). Lo usan también las mirillas automáticas.
    public static IDisparable BuscarObjetivo(Vector2 posicion, LayerMask capas, out Collider2D colisionElegida)
    {
        Collider2D[] impactos = Physics2D.OverlapPointAll(posicion, capas);

        IDisparable elegido = null;
        colisionElegida = null;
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

        return elegido;
    }
}