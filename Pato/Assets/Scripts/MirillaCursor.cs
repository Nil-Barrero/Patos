using UnityEngine;

// Sustituye el cursor del ratón por una mirilla.
// Ponlo en un objeto vacío PROPIO (por ejemplo "Mirilla") en la raíz de la primera escena:
// se mantiene al cambiar de escena, así que solo hace falta una vez.
//
// El punto donde se dispara es el centro de la mirilla (el pivote del sprite en el modo Sprite).
public class MirillaCursor : MonoBehaviour
{
    public enum Modo { Sprite, CursorDelSistema }

    private static MirillaCursor instancia;

    [SerializeField] private Modo modo = Modo.Sprite;

    [Header("Modo Sprite: la mirilla sigue al ratón dentro del juego")]
    [SerializeField] private Sprite mirilla;
    [SerializeField] private float escala = 1f;
    [Tooltip("Vacío = Default.")]
    [SerializeField] private string capaSorting = "";
    [SerializeField] private int ordenSorting = 32000;
    [Tooltip("Opacidad de la mirilla justo al disparar. Durante la recarga sube hasta 1.")]
    [Range(0f, 1f)][SerializeField] private float opacidadMinima = 0.25f;

    [Header("Modo Cursor del sistema: se dibuja siempre por encima de la UI")]
    [Tooltip("En la importación de la imagen, Texture Type tiene que ser 'Cursor'. Tamaño recomendado: 32x32 hasta 128x128.")]
    [SerializeField] private Texture2D texturaCursor;
    [Tooltip("Marcado: el punto de disparo es el centro de la imagen.")]
    [SerializeField] private bool hotspotEnElCentro = true;
    [SerializeField] private Vector2 hotspot = Vector2.zero; // Solo si no está en el centro (píxeles desde arriba a la izquierda)

    private Camera cam;
    private SpriteRenderer sr;

    private void Awake()
    {
        if (instancia != null && instancia != this) { Destroy(gameObject); return; }
        instancia = this;
        DontDestroyOnLoad(gameObject);
        Aplicar();
    }

    private void OnDestroy()
    {
        if (instancia != this) return;
        instancia = null;
        Cursor.visible = true;
        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
    }

    // Al volver a la ventana del juego, Unity puede volver a mostrar el cursor normal.
    private void OnApplicationFocus(bool tieneFoco)
    {
        if (tieneFoco && instancia == this) Aplicar();
    }

    private void Aplicar()
    {
        if (modo == Modo.Sprite)
        {
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            Cursor.visible = mirilla == null; // Si no hay sprite asignado, se deja el cursor normal

            if (sr == null)
            {
                GameObject go = new GameObject("Mirilla (sprite)");
                go.transform.SetParent(transform, false);
                sr = go.AddComponent<SpriteRenderer>();
            }

            sr.sprite = mirilla;
            sr.transform.localScale = Vector3.one * escala;
            if (!string.IsNullOrEmpty(capaSorting)) sr.sortingLayerName = capaSorting;
            sr.sortingOrder = ordenSorting;
            sr.enabled = mirilla != null;
        }
        else
        {
            if (sr != null) sr.enabled = false;
            Cursor.visible = true;

            if (texturaCursor != null)
            {
                Vector2 punto = hotspotEnElCentro
                    ? new Vector2(texturaCursor.width / 2f, texturaCursor.height / 2f)
                    : hotspot;
                Cursor.SetCursor(texturaCursor, punto, CursorMode.Auto);
            }
        }
    }

    private void LateUpdate()
    {
        if (modo != Modo.Sprite || sr == null || mirilla == null) return;

        if (cam == null) cam = Camera.main; // Cada escena tiene su cámara
        if (cam == null) { sr.enabled = false; return; }

        // La mirilla se vuelve casi transparente al disparar y recupera su opacidad durante la recarga.
        Color color = sr.color;
        color.a = Mathf.Lerp(opacidadMinima, 1f, Disparo.ProgresoRecarga);
        sr.color = color;

        Vector3 pantalla = Input.mousePosition;
        bool dentro = pantalla.x >= 0f && pantalla.y >= 0f && pantalla.x <= Screen.width && pantalla.y <= Screen.height;
        sr.enabled = dentro; // No se dibuja si el ratón está fuera de la ventana
        if (!dentro) return;

        Vector3 mundo = cam.ScreenToWorldPoint(pantalla);
        mundo.z = 0f;
        transform.position = mundo;
    }
}