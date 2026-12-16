using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Ventana: Herramientas > Editor de Niveles
public class EditorNiveles : EditorWindow
{
    private const float AspectoVista = 16f / 9f;

    private NivelData nivel;
    private int seleccionado = -1;
    private Vector2 scrollGeneral;
    private Vector2 scrollLista;
    private float tPreview;

    [MenuItem("Herramientas/Editor de Niveles")]
    public static void Abrir() => GetWindow<EditorNiveles>("Editor de Niveles");

    private void OnDisable()
    {
        if (nivel != null)
        {
            EditorUtility.SetDirty(nivel);
            AssetDatabase.SaveAssets();
        }
    }

    private void OnGUI()
    {
        nivel = (NivelData)EditorGUILayout.ObjectField("Nivel", nivel, typeof(NivelData), false);
        if (GUILayout.Button("Crear nivel nuevo")) CrearNivel();

        if (nivel == null)
        {
            EditorGUILayout.HelpBox("Selecciona un nivel o crea uno nuevo.", MessageType.Info);
            return;
        }

        if (nivel.eventos == null) nivel.eventos = new List<EventoSpawn>();
        if (seleccionado >= nivel.eventos.Count) seleccionado = -1;

        Undo.RecordObject(nivel, "Editar nivel");
        EditorGUI.BeginChangeCheck();
        scrollGeneral = EditorGUILayout.BeginScrollView(scrollGeneral);

        EditorGUILayout.Space();
        nivel.duracion = Mathf.Max(1f, EditorGUILayout.FloatField("Duración máxima (s)", nivel.duracion));
        EditorGUILayout.HelpBox("Todos los niveles empiezan con " + NivelData.DuracionInicial.ToString("0.#") +
            " s. Esta es la duración máxima a la que se puede llegar con mejoras.", MessageType.None);
        nivel.patosIniciales = Mathf.Max(1, EditorGUILayout.IntField("Patos al inicio", nivel.patosIniciales));
        nivel.repetir = EditorGUILayout.Toggle("Repetir patos en bucle (sin personaje final)", nivel.repetir);

        EditorGUILayout.Space();
        DibujarVistaPrevia();
        DibujarLineaTiempo();
        DibujarBotones();
        DibujarLista();
        DibujarPropiedades();

        EditorGUILayout.EndScrollView();
        if (EditorGUI.EndChangeCheck())
        {
            OrdenarManteniendoSeleccion();
            EditorUtility.SetDirty(nivel);
            Repaint();
        }
    }

    // ---------- Vista previa de la pantalla ----------
    private void DibujarVistaPrevia()
    {
        float w = Mathf.Min(position.width - 30f, 560f);
        float h = w / AspectoVista;
        Rect r = GUILayoutUtility.GetRect(w, h);
        r.width = w; r.height = h;

        EditorGUI.DrawRect(r, new Color(0.12f, 0.15f, 0.22f));
        Handles.color = new Color(1f, 1f, 1f, 0.08f);
        for (int i = 1; i < 10; i++)
        {
            Handles.DrawLine(new Vector3(r.x + r.width * i / 10f, r.y), new Vector3(r.x + r.width * i / 10f, r.yMax));
            Handles.DrawLine(new Vector3(r.x, r.y + r.height * i / 10f), new Vector3(r.xMax, r.y + r.height * i / 10f));
        }

        // Trayectoria del pato seleccionado
        if (seleccionado >= 0)
        {
            EventoSpawn s = nivel.eventos[seleccionado];
            Handles.color = Color.white;
            Handles.DrawDottedLine(AGui(r, new Vector2(s.posX, -0.05f)), AGui(r, new Vector2(s.posX, s.altura)), 4f);

            var pts = new List<Vector3>();
            for (float t = 0f; t <= s.tiempoEnPantalla; t += 0.03f)
                pts.Add(AGui(r, Patrones.Evaluar(s, t, AspectoVista)));
            if (pts.Count > 1) Handles.DrawAAPolyLine(2f, pts.ToArray());

            Vector3 actual = AGui(r, Patrones.Evaluar(s, tPreview, AspectoVista));
            EditorGUI.DrawRect(new Rect(actual.x - 4, actual.y - 4, 8, 8), Color.white);
        }

        // Puntos de aparición
        for (int i = 0; i < nivel.eventos.Count; i++)
        {
            EventoSpawn e = nivel.eventos[i];
            Vector2 p = AGui(r, new Vector2(e.posX, e.altura));
            if (i == seleccionado) EditorGUI.DrawRect(new Rect(p.x - 8, p.y - 8, 16, 16), Color.white);
            EditorGUI.DrawRect(new Rect(p.x - 6, p.y - 6, 12, 12), ColorPatron(e.patron));
            GUI.Label(new Rect(p.x + 8, p.y - 9, 60, 18), e.tiempo.ToString("0.0") + "s", EditorStyles.miniLabel);
        }

        // Click: seleccionar / arrastrar para mover el pato seleccionado
        Event ev = Event.current;
        if (ev.button == 0 && r.Contains(ev.mousePosition) &&
            (ev.type == EventType.MouseDown || ev.type == EventType.MouseDrag))
        {
            bool soloSeleccion = false;
            if (ev.type == EventType.MouseDown)
            {
                int cercano = -1;
                float mejor = 14f;
                for (int i = 0; i < nivel.eventos.Count; i++)
                {
                    float d = Vector2.Distance(ev.mousePosition,
                        AGui(r, new Vector2(nivel.eventos[i].posX, nivel.eventos[i].altura)));
                    if (d < mejor) { mejor = d; cercano = i; }
                }
                if (cercano >= 0) { seleccionado = cercano; soloSeleccion = true; }
            }

            if (!soloSeleccion && seleccionado >= 0)
            {
                Vector2 vp = DeGui(r, ev.mousePosition);
                nivel.eventos[seleccionado].posX = Mathf.Clamp01(vp.x);
                nivel.eventos[seleccionado].altura = Mathf.Clamp(vp.y, 0.05f, 0.95f);
                GUI.changed = true;
            }
            ev.Use();
            Repaint();
        }

        if (seleccionado >= 0)
        {
            EventoSpawn s = nivel.eventos[seleccionado];
            tPreview = EditorGUILayout.Slider("Vista previa del patrón (s)", tPreview, 0f, Mathf.Max(0.1f, s.tiempoEnPantalla));
        }
        else
        {
            EditorGUILayout.HelpBox("Selecciona un pato (click en un punto o en la lista) y arrástralo para colocarlo.", MessageType.None);
        }
    }

    // ---------- Línea de tiempo ----------
    private void DibujarLineaTiempo()
    {
        float w = Mathf.Min(position.width - 30f, 560f);
        Rect tl = GUILayoutUtility.GetRect(w, 34f);
        tl.width = w; tl.height = 34f;

        EditorGUI.DrawRect(tl, new Color(0.18f, 0.18f, 0.18f));
        for (int i = 0; i < nivel.eventos.Count; i++)
        {
            float x = tl.x + Mathf.Clamp01(nivel.eventos[i].tiempo / nivel.duracion) * tl.width;
            Color c = i == seleccionado ? Color.white : ColorPatron(nivel.eventos[i].patron);
            EditorGUI.DrawRect(new Rect(x - 2, tl.y + 3, 4, tl.height - 16), c);
        }
        GUI.Label(new Rect(tl.x + 2, tl.yMax - 14, 60, 14), "0s", EditorStyles.miniLabel);
        GUI.Label(new Rect(tl.xMax - 50, tl.yMax - 14, 50, 14), nivel.duracion.ToString("0") + "s", EditorStyles.miniLabel);

        Event ev = Event.current;
        if (ev.button == 0 && tl.Contains(ev.mousePosition) &&
            (ev.type == EventType.MouseDown || ev.type == EventType.MouseDrag))
        {
            float tiempoClick = Mathf.Clamp01((ev.mousePosition.x - tl.x) / tl.width) * nivel.duracion;
            bool soloSeleccion = false;
            if (ev.type == EventType.MouseDown)
            {
                int cercano = -1;
                float mejor = 8f;
                for (int i = 0; i < nivel.eventos.Count; i++)
                {
                    float x = tl.x + Mathf.Clamp01(nivel.eventos[i].tiempo / nivel.duracion) * tl.width;
                    float d = Mathf.Abs(ev.mousePosition.x - x);
                    if (d < mejor) { mejor = d; cercano = i; }
                }
                if (cercano >= 0) { seleccionado = cercano; soloSeleccion = true; }
            }
            if (!soloSeleccion && seleccionado >= 0)
            {
                nivel.eventos[seleccionado].tiempo = Mathf.Round(tiempoClick * 10f) / 10f;
                GUI.changed = true;
            }
            ev.Use();
            Repaint();
        }
    }

    // ---------- Botones ----------
    private void DibujarBotones()
    {
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Añadir pato"))
        {
            EventoSpawn nuevo = seleccionado >= 0 ? nivel.eventos[seleccionado].Clonar() : new EventoSpawn();
            if (seleccionado >= 0) nuevo.tiempo = Mathf.Min(nivel.duracion, nuevo.tiempo + 1f);
            nivel.eventos.Add(nuevo);
            seleccionado = nivel.eventos.Count - 1;
        }
        EditorGUI.BeginDisabledGroup(seleccionado < 0);
        if (GUILayout.Button("Eliminar"))
        {
            nivel.eventos.RemoveAt(seleccionado);
            seleccionado = -1;
        }
        EditorGUI.EndDisabledGroup();
        if (GUILayout.Button("Guardar nivel"))
        {
            EditorUtility.SetDirty(nivel);
            AssetDatabase.SaveAssets();
        }
        EditorGUILayout.EndHorizontal();
    }

    // ---------- Lista ----------
    private void DibujarLista()
    {
        EditorGUILayout.LabelField("Patos del nivel (" + nivel.eventos.Count + ")", EditorStyles.boldLabel);
        scrollLista = EditorGUILayout.BeginScrollView(scrollLista, GUILayout.Height(110f));
        Color fondo = GUI.backgroundColor;
        for (int i = 0; i < nivel.eventos.Count; i++)
        {
            EventoSpawn e = nivel.eventos[i];
            string nombre = e.prefab != null ? e.prefab.name : "(sin prefab)";
            GUI.backgroundColor = i == seleccionado ? new Color(0.5f, 0.8f, 1f) : fondo;
            string estado = i < nivel.patosIniciales ? "" : "   [se desbloquea con mejora]";
            if (GUILayout.Button((i + 1) + ".  " + e.tiempo.ToString("0.0") + "s   " + nombre + "   " + e.patron + estado, EditorStyles.miniButtonLeft))
                seleccionado = i;
        }
        GUI.backgroundColor = fondo;
        EditorGUILayout.EndScrollView();

        if (nivel.eventos.Any(x => x.tiempo >= nivel.duracion))
            EditorGUILayout.HelpBox("Hay patos que aparecen a partir de la duración máxima (" + nivel.duracion.ToString("0.#") +
                " s): nunca se verán.", MessageType.Warning);
        else if (nivel.eventos.Any(x => x.tiempo >= NivelData.DuracionInicial))
            EditorGUILayout.HelpBox("Hay patos que solo se verán tras comprar tiempo extra (el nivel empieza con " +
                NivelData.DuracionInicial.ToString("0.#") + " s).", MessageType.Info);
    }

    // ---------- Propiedades del pato seleccionado ----------
    private void DibujarPropiedades()
    {
        if (seleccionado < 0) return;
        EventoSpawn e = nivel.eventos[seleccionado];

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Pato " + seleccionado, EditorStyles.boldLabel);
        e.prefab = (Pato)EditorGUILayout.ObjectField("Prefab de pato", e.prefab, typeof(Pato), false);
        e.tiempo = EditorGUILayout.Slider("Aparece en (s)", e.tiempo, 0f, nivel.duracion);
        e.posX = EditorGUILayout.Slider("Posición X (0-1)", e.posX, 0f, 1f);
        e.altura = EditorGUILayout.Slider("Altura (0-1)", e.altura, 0.05f, 0.95f);
        e.patron = (PatronMovimiento)EditorGUILayout.EnumPopup("Patrón de movimiento", e.patron);
        e.amplitud = EditorGUILayout.Slider("Amplitud", e.amplitud, 0f, 0.5f);
        e.velocidad = EditorGUILayout.Slider("Velocidad del patrón", e.velocidad, 0.1f, 6f);
        e.tiempoEnPantalla = EditorGUILayout.Slider("Tiempo en pantalla (s)", e.tiempoEnPantalla, 0.5f, 30f);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Capa de dibujado", EditorStyles.boldLabel);
        List<string> capas = new List<string> { "(la del prefab)" };
        foreach (SortingLayer l in SortingLayer.layers) capas.Add(l.name);
        int idx = Mathf.Max(0, capas.IndexOf(e.capaSorting));
        idx = EditorGUILayout.Popup("Sorting Layer", idx, capas.ToArray());
        e.capaSorting = idx == 0 ? "" : capas[idx];
        e.ordenEnCapa = EditorGUILayout.IntField("Orden en la capa", e.ordenEnCapa);
    }

    // ---------- Utilidades ----------
    // La lista siempre queda ordenada por tiempo: el orden de la lista es el orden de aparición.
    private void OrdenarManteniendoSeleccion()
    {
        bool ordenado = true;
        for (int i = 1; i < nivel.eventos.Count; i++)
            if (nivel.eventos[i].tiempo < nivel.eventos[i - 1].tiempo) { ordenado = false; break; }
        if (ordenado) return;

        EventoSpawn sel = seleccionado >= 0 ? nivel.eventos[seleccionado] : null;
        List<EventoSpawn> orden = nivel.eventos.OrderBy(e => e.tiempo).ToList(); // Orden estable
        nivel.eventos.Clear();
        nivel.eventos.AddRange(orden);
        seleccionado = sel != null ? nivel.eventos.IndexOf(sel) : -1;
    }

    private void CrearNivel()
    {
        string ruta = EditorUtility.SaveFilePanelInProject("Nuevo nivel", "Nivel01", "asset", "Dónde guardar el nivel");
        if (string.IsNullOrEmpty(ruta)) return;

        NivelData nuevo = CreateInstance<NivelData>();
        AssetDatabase.CreateAsset(nuevo, ruta);
        AssetDatabase.SaveAssets();
        nivel = nuevo;
        seleccionado = -1;
    }

    private static Vector2 AGui(Rect r, Vector2 vp) => new Vector2(r.x + vp.x * r.width, r.yMax - vp.y * r.height);
    private static Vector2 DeGui(Rect r, Vector2 p) => new Vector2((p.x - r.x) / r.width, (r.yMax - p.y) / r.height);
    private static Color ColorPatron(PatronMovimiento p) => Color.HSVToRGB(((int)p) / 7f, 0.65f, 1f);
}