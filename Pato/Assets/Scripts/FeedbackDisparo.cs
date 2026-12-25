using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Efectos visuales de los disparos: agujeros de bala, números de puntos y textos de mejoras.
// Ponlo en un objeto de la escena (en cada escena donde se dispare) y asigna los sprites en el Inspector.
public class FeedbackDisparo : MonoBehaviour
{
    public static FeedbackDisparo Instancia { get; private set; }

    [Header("Agujeros de bala")]
    [Tooltip("Sprites de los disparos. Se elige uno al azar en cada impacto.")]
    [SerializeField] private Sprite[] agujeros;
    [SerializeField] private float escalaAgujero = 1f;
    [SerializeField] private bool rotacionAleatoria = true;
    [Tooltip("Segundos que dura un agujero en un objeto que NO es un pato.")]
    [SerializeField] private float vidaAgujero = 5f;
    [Tooltip("Segundos (contados desde el final de su vida) que tarda en desvanecerse.\nSi es igual a la vida, se desvanece poco a poco durante todo el tiempo.")]
    [SerializeField] private float duracionFundido = 5f;

    [Header("Números de puntos (patos)")]
    [Tooltip("10 sprites: posición 0 = el 0, posición 1 = el 1... posición 9 = el 9.")]
    [SerializeField] private Sprite[] digitos = new Sprite[10];
    [Tooltip("Opcional: sprite del signo + que va delante del número.")]
    [SerializeField] private Sprite signoMas;
    [SerializeField] private float escalaNumeros = 1f;
    [SerializeField] private float separacionDigitos = 0.02f;

    [Header("Texto de mejoras")]
    [Tooltip("Tamaño de la letra. En texto 3D, 4 equivale a unos 0,5 unidades de alto.")]
    [SerializeField] private float tamanoTexto = 4f;
    [SerializeField] private Color colorTexto = Color.white;
    [Tooltip("Opcional. Vacío = la fuente por defecto de TextMeshPro.")]
    [SerializeField] private TMP_FontAsset fuente;

    [Header("Movimiento de números y textos")]
    [SerializeField] private float velocidadSubida = 1f;   // Unidades por segundo
    [SerializeField] private float duracionFlotante = 1.2f; // Segundos hasta desaparecer
    [SerializeField] private float margenEncima = 0.1f;    // Separación sobre el objeto

    [Header("Orden de dibujado de números y textos")]
    [SerializeField] private string capaSorting = "";
    [SerializeField] private int ordenSorting = 1000;

    private void Awake()
    {
        if (Instancia != null && Instancia != this) { Destroy(this); return; }
        Instancia = this;
    }

    // ---------- Agujero de bala ----------
    // Si el objetivo es un pato, el agujero se queda pegado a él. Si no, desaparece poco a poco.
    public void AgujeroDeBala(Vector3 punto, Transform objetivo, bool esPato)
    {
        if (agujeros == null || agujeros.Length == 0) return;
        Sprite sprite = agujeros[Random.Range(0, agujeros.Length)];
        if (sprite == null) return;

        GameObject go = new GameObject("Agujero de bala");
        go.transform.position = new Vector3(punto.x, punto.y, objetivo != null ? objetivo.position.z : 0f);
        go.transform.localScale = Vector3.one * escalaAgujero;
        if (rotacionAleatoria) go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        OrdenarSobre(sr, objetivo);

        if (objetivo != null) go.transform.SetParent(objetivo, true); // Se mueve con el objeto

        if (!esPato)
        {
            float fundido = Mathf.Min(duracionFundido, vidaAgujero);
            go.AddComponent<EfectoFlotante>().Configurar(Vector3.zero, vidaAgujero - fundido, fundido);
        }
    }

    // El agujero se dibuja justo encima del sprite más delantero del objetivo.
    private void OrdenarSobre(SpriteRenderer sr, Transform objetivo)
    {
        SpriteRenderer delantero = null;
        int mejorCapa = int.MinValue, mejorOrden = int.MinValue;

        if (objetivo != null)
        {
            foreach (SpriteRenderer s in objetivo.GetComponentsInChildren<SpriteRenderer>())
            {
                int capa = SortingLayer.GetLayerValueFromID(s.sortingLayerID);
                if (delantero == null || capa > mejorCapa || (capa == mejorCapa && s.sortingOrder > mejorOrden))
                {
                    delantero = s;
                    mejorCapa = capa;
                    mejorOrden = s.sortingOrder;
                }
            }
        }

        if (delantero != null)
        {
            sr.sortingLayerID = delantero.sortingLayerID;
            sr.sortingOrder = delantero.sortingOrder + 1;
        }
        else
        {
            AplicarOrden(sr);
        }
    }

    // ---------- Números de puntos ----------
    public void MostrarNumero(int valor, Vector3 posicion)
    {
        posicion.y += margenEncima;

        if (!HayDigitos())
        {
            CrearTexto("+" + valor, posicion); // Sin sprites de números, se usa texto
            return;
        }

        List<Sprite> secuencia = new List<Sprite>();
        if (signoMas != null) secuencia.Add(signoMas);
        foreach (char ch in Mathf.Abs(valor).ToString()) secuencia.Add(digitos[ch - '0']);

        float total = 0f, alto = 0f;
        foreach (Sprite s in secuencia)
        {
            if (s == null) continue;
            total += s.bounds.size.x + separacionDigitos;
            alto = Mathf.Max(alto, s.bounds.size.y);
        }
        total -= separacionDigitos;

        GameObject raiz = new GameObject("Puntos " + valor);
        raiz.transform.position = posicion + Vector3.up * (alto * escalaNumeros / 2f);
        raiz.transform.localScale = Vector3.one * escalaNumeros;

        float x = -total / 2f;
        foreach (Sprite s in secuencia)
        {
            if (s == null) continue;
            float ancho = s.bounds.size.x;

            GameObject g = new GameObject("digito");
            g.transform.SetParent(raiz.transform, false);
            g.transform.localPosition = new Vector3(x + ancho / 2f - s.bounds.center.x, 0f, 0f);

            SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            AplicarOrden(sr);

            x += ancho + separacionDigitos;
        }

        raiz.AddComponent<EfectoFlotante>().Configurar(new Vector3(0f, velocidadSubida, 0f), 0f, duracionFlotante);
    }

    private bool HayDigitos()
    {
        if (digitos == null || digitos.Length < 10) return false;
        for (int i = 0; i < 10; i++) if (digitos[i] == null) return false;
        return true;
    }

    // ---------- Texto (mejoras) ----------
    public void MostrarTexto(string texto, Vector3 posicion)
    {
        if (string.IsNullOrEmpty(texto)) return;
        posicion.y += margenEncima;
        CrearTexto(texto, posicion);
    }

    private void CrearTexto(string texto, Vector3 posicion)
    {
        posicion.y += tamanoTexto * 0.06f; // Mitad aproximada de la altura de la línea

        GameObject go = new GameObject("Texto flotante");
        go.transform.position = posicion;

        TextMeshPro tmp = go.AddComponent<TextMeshPro>();
        if (fuente != null) tmp.font = fuente;
        tmp.text = texto;
        tmp.fontSize = tamanoTexto;
        tmp.color = colorTexto;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.rectTransform.sizeDelta = new Vector2(20f, 2f); // Ancho de sobra para que no salte de línea

        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            if (!string.IsNullOrEmpty(capaSorting)) mr.sortingLayerName = capaSorting;
            mr.sortingOrder = ordenSorting;
        }

        go.AddComponent<EfectoFlotante>().Configurar(new Vector3(0f, velocidadSubida, 0f), 0f, duracionFlotante);
    }

    private void AplicarOrden(SpriteRenderer sr)
    {
        if (!string.IsNullOrEmpty(capaSorting)) sr.sortingLayerName = capaSorting;
        sr.sortingOrder = ordenSorting;
    }
}