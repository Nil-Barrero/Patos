using System.Collections.Generic;
using UnityEngine;

// Mirillas automáticas (mejora "Mirilla Automatica" de Incremental).
//   - Durante la ronda, las mirillas disponibles se ven pequeñas en círculo alrededor del cursor.
//   - Click derecho: coloca una, que se queda ahí hasta que acaba la ronda.
//   - Dispara sola cuando lo que hay delante en ese punto es un Pato o un Boss.
// Ponlo en un objeto vacío PROPIO (por ejemplo "MirillasAutomaticas") en la raíz de la primera escena:
// se mantiene al cambiar de escena.
public class MirillasAutomaticas : MonoBehaviour
{
    private class Colocada
    {
        public SpriteRenderer sr;
        public float ultimoDisparo;
        public float finVerde;
        public bool recargando;
    }

    private static MirillasAutomaticas instancia;

    [Header("Imagen (mejor en blanco, para que se pueda teñir de verde)")]
    [SerializeField] private Sprite mirilla;
    [SerializeField] private float escala = 1f;
    [Tooltip("Vacío = Default.")]
    [SerializeField] private string capaSorting = "";
    [SerializeField] private int ordenSorting = 31000;

    [Header("Disparo automático")]
    [SerializeField] private LayerMask capasDisparables = ~0;
    [SerializeField] private float tiempoRecarga = 5f;
    [Tooltip("Opacidad justo al disparar. Durante la recarga sube hasta 1.")]
    [Range(0f, 1f)][SerializeField] private float opacidadMinima = 0.25f;
    [Tooltip("Color mientras recarga.")]
    [SerializeField] private Color colorRecarga = Color.red;
    [SerializeField] private Color colorListo = Color.green;
    [SerializeField] private float duracionVerde = 1f;

    [Header("Mirillas pequeñas alrededor del cursor")]
    [SerializeField] private float escalaPequena = 0.35f;
    [SerializeField] private float radio = 0.7f; // Unidades de mundo
    [Tooltip("Grados entre una y la siguiente, desde arriba y en sentido horario. 0 = repartidas por todo el círculo.")]
    [SerializeField] private float separacionAngular = 35f;
    [Tooltip("Grados por segundo que gira el círculo. 0 = quieto.")]
    [SerializeField] private float velocidadGiro = 0f;

    private readonly List<Colocada> colocadas = new List<Colocada>();
    private readonly List<SpriteRenderer> pequenas = new List<SpriteRenderer>();
    private Camera cam;

    private void Awake()
    {
        if (instancia != null && instancia != this) { Destroy(gameObject); return; }
        instancia = this;
        DontDestroyOnLoad(gameObject);

        for (int i = 0; i < Mejoras.MaximoMirillas; i++)
        {
            SpriteRenderer sr = CrearSprite("Mirilla disponible", escalaPequena, ordenSorting + 1);
            sr.enabled = false;
            pequenas.Add(sr);
        }
    }

    private void Update()
    {
        TiempoRonda tr = TiempoRonda.Instancia;
        if (tr == null || !tr.Activa) // Fuera de ronda desaparece todo
        {
            Limpiar();
            return;
        }

        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        Vector3 pantalla = Input.mousePosition;
        bool dentro = pantalla.x >= 0f && pantalla.y >= 0f && pantalla.x <= Screen.width && pantalla.y <= Screen.height;
        Vector3 raton = cam.ScreenToWorldPoint(pantalla);
        raton.z = 0f;

        int disponibles = Mejoras.Instancia.MirillasAutomaticas - colocadas.Count;

        if (dentro && disponibles > 0 && mirilla != null && Input.GetMouseButtonDown(1))
        {
            Colocar(raton);
            disponibles--;
        }

        DibujarPequenas(raton, dentro ? disponibles : 0);

        foreach (Colocada c in colocadas) Actualizar(c);
    }

    private void Colocar(Vector3 posicion)
    {
        SpriteRenderer sr = CrearSprite("Mirilla colocada", escala, ordenSorting);
        sr.transform.position = posicion;
        colocadas.Add(new Colocada { sr = sr }); // Recién colocada ya está lista para disparar
    }

    private void Actualizar(Colocada c)
    {
        if (c.recargando && Time.time - c.ultimoDisparo >= tiempoRecarga)
        {
            c.recargando = false;
            c.finVerde = Time.time + duracionVerde;
            AudioManager.SonarMirillaLista();
        }

        if (!c.recargando) IntentarDisparar(c);

        Color color = Color.white;
        if (c.recargando)
        {
            color = colorRecarga;
            color.a = Mathf.Lerp(opacidadMinima, 1f, (Time.time - c.ultimoDisparo) / Mathf.Max(0.01f, tiempoRecarga));
        }
        else if (Time.time < c.finVerde)
            color = colorListo;
        c.sr.color = color;
    }

    private void IntentarDisparar(Colocada c)
    {
        Vector2 posicion = c.sr.transform.position;
        IDisparable objetivo = Disparo.BuscarObjetivo(posicion, capasDisparables, out Collider2D colision);

        // Solo patos y bosses: con un obstáculo delante (o un botón, una mejora...) espera.
        if (objetivo == null || !(objetivo is Pato || objetivo is Boss)) return;

        c.recargando = true;
        c.ultimoDisparo = Time.time;
        AudioManager.SonarDisparo();
        objetivo.RecibirDisparo();

        if (FeedbackDisparo.Instancia != null)
            FeedbackDisparo.Instancia.AgujeroDeBala(posicion, colision.transform, true);
    }

    private void DibujarPequenas(Vector3 centro, int cantidad)
    {
        float paso = separacionAngular > 0f
            ? separacionAngular
            : 360f / Mathf.Max(1, Mejoras.Instancia.MirillasAutomaticas);

        for (int i = 0; i < pequenas.Count; i++)
        {
            // Se ocultan empezando por la última
            pequenas[i].enabled = i < cantidad && mirilla != null;
            if (!pequenas[i].enabled) continue;

            float angulo = i * paso + Time.time * velocidadGiro;
            float rad = angulo * Mathf.Deg2Rad;
            pequenas[i].transform.position = centro + new Vector3(Mathf.Sin(rad), Mathf.Cos(rad), 0f) * radio;
            pequenas[i].transform.rotation = Quaternion.Euler(0f, 0f, 180f - angulo); // Miran hacia el cursor
        }
    }

    private SpriteRenderer CrearSprite(string nombre, float tamano, int orden)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(transform, false);
        go.transform.localScale = Vector3.one * tamano;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = mirilla;
        if (!string.IsNullOrEmpty(capaSorting)) sr.sortingLayerName = capaSorting;
        sr.sortingOrder = orden;
        return sr;
    }

    private void Limpiar()
    {
        foreach (Colocada c in colocadas)
            if (c.sr != null) Destroy(c.sr.gameObject);
        colocadas.Clear();

        foreach (SpriteRenderer sr in pequenas) sr.enabled = false;
    }
}