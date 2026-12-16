using UnityEngine;

// Pone un texto de un Canvas en la esquina superior izquierda de una caja de texto que NO está en el Canvas
// (por ejemplo un sprite del mundo). Se actualiza cada frame, así que sigue a la caja si se mueve.
// Ponlo en el objeto del texto (TMP) y arrastra la caja al campo "Caja".
[RequireComponent(typeof(RectTransform))]
public class TextoSobreCaja : MonoBehaviour
{
    [Tooltip("SpriteRenderer (o cualquier Renderer) de la caja de texto en el mundo. No debe estar rotado.")]
    [SerializeField] private Renderer caja;
    [Tooltip("Cámara que ve la caja. Vacío = Camera.main.")]
    [SerializeField] private Camera camaraMundo;
    [Tooltip("Separación en píxeles desde la esquina: X hacia la derecha, Y hacia abajo. 0,0 = justo en la esquina.")]
    [SerializeField] private Vector2 margen = Vector2.zero;

    private RectTransform rect;
    private Canvas canvasRaiz;

    private void Awake()
    {
        rect = (RectTransform)transform;
        rect.pivot = new Vector2(0f, 1f); // El pivote en la esquina superior izquierda del propio texto
    }

    private void OnEnable() => Actualizar();

    private void LateUpdate() => Actualizar();

    public void Actualizar()
    {
        if (caja == null) return;

        if (canvasRaiz == null)
        {
            Canvas c = GetComponentInParent<Canvas>();
            if (c == null) return;
            canvasRaiz = c.rootCanvas;
        }

        Camera cam = camaraMundo != null ? camaraMundo : Camera.main;
        if (cam == null) return;

        // Esquina superior izquierda de la caja, en el mundo -> píxeles de pantalla
        Bounds b = caja.bounds;
        Vector2 pantalla = cam.WorldToScreenPoint(new Vector3(b.min.x, b.max.y, b.center.z));
        pantalla += new Vector2(margen.x, -margen.y);

        // Píxeles de pantalla -> posición en el Canvas (vale para Overlay, Screen Space Camera y World Space)
        Camera camCanvas = canvasRaiz.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvasRaiz.worldCamera;
        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
                (RectTransform)canvasRaiz.transform, pantalla, camCanvas, out Vector3 posicionMundo))
        {
            rect.position = posicionMundo;
        }
    }
}