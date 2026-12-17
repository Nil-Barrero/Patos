using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Ventana: Herramientas > Editor de Niveles
//   Pestaña 1: Creador de patos  (EditorNiveles.Patos.cs)
//   Pestaña 2: Creador de niveles (EditorNiveles.Niveles.cs)
public partial class EditorNiveles : EditorWindow
{
    private const float AspectoVista = 16f / 9f;
    private static readonly string[] Pestanas = { "Creador de patos", "Creador de niveles" };

    private int pestana;
    private List<PatoData> patos = new List<PatoData>();

    [MenuItem("Herramientas/Editor de Niveles")]
    public static void Abrir() => GetWindow<EditorNiveles>("Editor de Niveles");

    private void OnEnable() => RefrescarPatos();

    private void OnProjectChange()
    {
        RefrescarPatos();
        Repaint();
    }

    private void OnDisable()
    {
        if (nivel != null) EditorUtility.SetDirty(nivel);
        if (patoSel != null) EditorUtility.SetDirty(patoSel);
        AssetDatabase.SaveAssets();
    }

    private void OnGUI()
    {
        pestana = GUILayout.Toolbar(pestana, Pestanas, GUILayout.Height(26f));
        EditorGUILayout.Space();

        if (pestana == 0) DibujarPestanaPatos();
        else DibujarPestanaNiveles();
    }

    // ---------- Utilidades compartidas ----------
    private void RefrescarPatos()
    {
        patos = AssetDatabase.FindAssets("t:PatoData")
            .Select(g => AssetDatabase.LoadAssetAtPath<PatoData>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(p => p != null)
            .OrderBy(p => NombreDe(p))
            .ToList();
    }

    private static string NombreDe(PatoData p)
    {
        if (p == null) return "(sin pato)";
        return string.IsNullOrEmpty(p.nombre) ? p.name : p.nombre;
    }

    private static Color ColorDe(PatoData p)
    {
        if (p == null) return Color.gray;
        return Color.HSVToRGB((Mathf.Abs(p.name.GetHashCode()) % 360) / 360f, 0.6f, 1f);
    }

    private float AnchoTotal() => Mathf.Min(position.width - 30f, 720f);

    // Reserva un rectángulo 16:9 (la pantalla del juego), con un margen a la izquierda para etiquetas.
    private Rect ReservarVista(float margenIzquierdo)
    {
        float total = AnchoTotal();
        float w = total - margenIzquierdo;
        float h = w / AspectoVista;
        Rect fila = GUILayoutUtility.GetRect(total, h);
        return new Rect(fila.x + margenIzquierdo, fila.y, w, h);
    }

    private Rect ReservarAncho(float alto)
    {
        float w = AnchoTotal();
        Rect fila = GUILayoutUtility.GetRect(w, alto);
        return new Rect(fila.x, fila.y, w, alto);
    }

    // Coordenadas de pantalla del juego (0-1, el 0 abajo) <-> píxeles del rectángulo del editor
    private static Vector2 AGui(Rect r, Vector2 vp) => new Vector2(r.x + vp.x * r.width, r.yMax - vp.y * r.height);
    private static Vector2 DeGui(Rect r, Vector2 p) => new Vector2((p.x - r.x) / r.width, (r.yMax - p.y) / r.height);
    private static Vector2 Limitar(Vector2 p) => new Vector2(Mathf.Clamp01(p.x), Mathf.Clamp01(p.y));

    private static string PopupCapa(string actual)
    {
        List<string> capas = new List<string> { "(la del prefab)" };
        foreach (SortingLayer l in SortingLayer.layers) capas.Add(l.name);
        int idx = Mathf.Max(0, capas.IndexOf(actual));
        idx = EditorGUILayout.Popup("Sorting Layer", idx, capas.ToArray());
        return idx == 0 ? "" : capas[idx];
    }
}