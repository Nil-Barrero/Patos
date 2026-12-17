using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Ventana: Herramientas > Editor de Niveles
//   Pestaña 1: Creador de patos
//   Pestaña 2: Creador de niveles
// Todo está en este único archivo.
public class EditorNiveles : EditorWindow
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

    private PatoData patoSel;
    private float tPreviewPato;
    private Vector2 scrollPato;
    private Vector2 scrollListaPatos;

    private void DibujarPestanaPatos()
    {
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Nuevo pato")) CrearPato();
        EditorGUI.BeginDisabledGroup(patoSel == null);
        if (GUILayout.Button("Duplicar")) DuplicarPato();
        EditorGUI.EndDisabledGroup();
        if (GUILayout.Button("Actualizar lista")) RefrescarPatos();
        EditorGUILayout.EndHorizontal();

        // Lista de patos creados
        EditorGUILayout.LabelField("Patos creados (" + patos.Count + ")", EditorStyles.boldLabel);
        scrollListaPatos = EditorGUILayout.BeginScrollView(scrollListaPatos, GUILayout.Height(90f));
        Color fondo = GUI.backgroundColor;
        foreach (PatoData p in patos)
        {
            GUI.backgroundColor = p == patoSel ? new Color(0.5f, 0.8f, 1f) : fondo;
            if (GUILayout.Button(NombreDe(p), EditorStyles.miniButtonLeft))
            {
                patoSel = p;
                GUI.FocusControl(null);
            }
        }
        GUI.backgroundColor = fondo;
        EditorGUILayout.EndScrollView();

        if (patoSel == null)
        {
            EditorGUILayout.HelpBox("Selecciona un pato de la lista o crea uno nuevo.", MessageType.Info);
            return;
        }

        PatoData p2 = patoSel;
        Undo.RecordObject(p2, "Editar pato");
        EditorGUI.BeginChangeCheck();
        scrollPato = EditorGUILayout.BeginScrollView(scrollPato);

        DibujarVistaPato(p2);

        EditorGUILayout.Space();

        // Nombre: se aplica al pulsar Enter o al salir del campo, y también renombra el archivo.
        string nombreNuevo = EditorGUILayout.DelayedTextField("Nombre", p2.nombre);
        if (nombreNuevo != p2.nombre)
        {
            p2.nombre = nombreNuevo;
            RenombrarArchivo(p2);
        }

        p2.prefab = (Pato)EditorGUILayout.ObjectField("Prefab de pato", p2.prefab, typeof(Pato), false);
        p2.flipSprite = EditorGUILayout.Toggle("Girar sprite (flip)", p2.flipSprite);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Movimiento", EditorStyles.boldLabel);
        p2.patron = (PatronMovimiento)EditorGUILayout.EnumPopup("Tipo de movimiento", p2.patron);
        if (p2.patron == PatronMovimiento.Horizontal)
            p2.direccion = (DireccionHorizontal)EditorGUILayout.EnumPopup("Dirección", p2.direccion);

        p2.desapareceAlFinal = EditorGUILayout.Toggle(
            new GUIContent("Desaparece al final del recorrido",
                "Marcado: al llegar al final baja y desaparece.\nDesmarcado: regresa por el mismo camino en bucle hasta que acaba su tiempo en pantalla."),
            p2.desapareceAlFinal);

        p2.amplitud = EditorGUILayout.Slider("Recorrido (amplitud)", p2.amplitud, 0.05f, 1f);
        p2.velocidad = EditorGUILayout.Slider("Velocidad", p2.velocidad, 0.05f, 2f);
        p2.tiempoEnPantalla = EditorGUILayout.Slider("Tiempo en pantalla (s)", p2.tiempoEnPantalla, 0.5f, 30f);

        float tFin = p2.velocidad > 0f ? p2.amplitud / p2.velocidad : float.PositiveInfinity;
        if (p2.desapareceAlFinal)
        {
            string aviso = tFin > p2.tiempoEnPantalla ? " Su tiempo en pantalla acaba antes de llegar al final." : "";
            EditorGUILayout.HelpBox("Llega al final del recorrido a los " + tFin.ToString("0.0") + " s y desaparece." + aviso, MessageType.None);
        }
        else
        {
            EditorGUILayout.HelpBox("Va y vuelve por el mismo camino (una ida y vuelta cada " + (2f * tFin).ToString("0.0") +
                " s) hasta que acaba su tiempo en pantalla.", MessageType.None);
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Capa de dibujado", EditorStyles.boldLabel);
        p2.capaSorting = PopupCapa(p2.capaSorting);
        p2.ordenEnCapa = EditorGUILayout.IntField("Orden extra en la capa", p2.ordenEnCapa);

        EditorGUILayout.EndScrollView();
        if (EditorGUI.EndChangeCheck())
        {
            EditorUtility.SetDirty(p2);
            Repaint();
        }
    }

    // Recorrido del pato: punto verde = donde empieza a moverse, línea = su camino.
    private void DibujarVistaPato(PatoData p)
    {
        Rect r = ReservarVista(0f);
        EditorGUI.DrawRect(r, new Color(0.12f, 0.15f, 0.22f));

        // Punto de partida de la vista previa (solo para que quepa el recorrido)
        Vector2 inicio = p.patron == PatronMovimiento.Horizontal
            ? new Vector2(p.direccion == DireccionHorizontal.Derecha ? 0.15f : 0.85f, 0.5f)
            : new Vector2(0.5f, 0.25f);

        List<Vector3> puntos = new List<Vector3>();
        for (float t = 0f; t <= p.tiempoEnPantalla; t += 0.02f)
        {
            Vector2 pos = Patrones.Evaluar(p, inicio, t, AspectoVista, out bool terminado);
            puntos.Add(AGui(r, Limitar(pos)));
            if (terminado) break;
        }
        Handles.color = Color.white;
        if (puntos.Count > 1) Handles.DrawAAPolyLine(2f, puntos.ToArray());

        Vector2 a = AGui(r, inicio);
        EditorGUI.DrawRect(new Rect(a.x - 5f, a.y - 5f, 10f, 10f), new Color(0.3f, 1f, 0.4f));

        Vector2 actual = AGui(r, Limitar(Patrones.Evaluar(p, inicio, tPreviewPato, AspectoVista, out bool finActual)));
        EditorGUI.DrawRect(new Rect(actual.x - 6f, actual.y - 6f, 12f, 12f), finActual ? new Color(1f, 0.4f, 0.3f) : Color.white);

        tPreviewPato = EditorGUILayout.Slider("Vista previa (s)", tPreviewPato, 0f, Mathf.Max(0.1f, p.tiempoEnPantalla));
    }

    private void RenombrarArchivo(PatoData p)
    {
        string nombre = p.nombre;
        EditorApplication.delayCall += () =>
        {
            if (p == null || string.IsNullOrWhiteSpace(nombre)) return;

            foreach (char c in System.IO.Path.GetInvalidFileNameChars())
                nombre = nombre.Replace(c.ToString(), "");

            string ruta = AssetDatabase.GetAssetPath(p);
            if (string.IsNullOrEmpty(ruta) || nombre == p.name) return;

            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssets();
            AssetDatabase.RenameAsset(ruta, nombre); // Si ya existe un archivo con ese nombre, no hace nada
            RefrescarPatos();
            Repaint();
        };
    }

    private void CrearPato()
    {
        string ruta = EditorUtility.SaveFilePanelInProject("Nuevo pato", "Pato", "asset", "Dónde guardar el pato");
        if (string.IsNullOrEmpty(ruta)) return;

        PatoData nuevo = CreateInstance<PatoData>();
        nuevo.nombre = System.IO.Path.GetFileNameWithoutExtension(ruta);
        AssetDatabase.CreateAsset(nuevo, ruta);
        AssetDatabase.SaveAssets();
        RefrescarPatos();
        patoSel = nuevo;
        GUI.FocusControl(null);
    }

    private void DuplicarPato()
    {
        string ruta = AssetDatabase.GetAssetPath(patoSel);
        string nueva = AssetDatabase.GenerateUniqueAssetPath(ruta);
        if (!AssetDatabase.CopyAsset(ruta, nueva)) return;

        AssetDatabase.SaveAssets();
        RefrescarPatos();
        PatoData copia = AssetDatabase.LoadAssetAtPath<PatoData>(nueva);
        if (copia != null)
        {
            copia.nombre = copia.name;
            EditorUtility.SetDirty(copia);
            patoSel = copia;
            GUI.FocusControl(null);
        }
    }

    private NivelData nivel;
    private int seleccionado = -1;
    private PatoData patoColocar;
    private float tiempoColocar;
    private int modo; // 0 = colocar, 1 = seleccionar
    private Vector2 scrollNivel;
    private Vector2 scrollEventos;
    private GUIStyle estiloCasilla;
    private bool mostrarOrdenFilas = true;

    private void DibujarPestanaNiveles()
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
        nivel.AsegurarOrdenFilas();
        EditorGUI.BeginChangeCheck();
        scrollNivel = EditorGUILayout.BeginScrollView(scrollNivel);

        EditorGUILayout.Space();
        nivel.duracion = Mathf.Max(1f, EditorGUILayout.FloatField("Duración máxima (s)", nivel.duracion));
        EditorGUILayout.HelpBox("Todos los niveles empiezan con " + NivelData.DuracionInicial.ToString("0.#") +
            " s. Esta es la duración máxima a la que se puede llegar con mejoras.", MessageType.None);
        nivel.patosIniciales = Mathf.Max(1, EditorGUILayout.IntField("Patos al inicio", nivel.patosIniciales));
        nivel.repetir = EditorGUILayout.Toggle("Repetir patos en bucle (sin personaje final)", nivel.repetir);

        EditorGUILayout.Space();
        DibujarMapa();
        DibujarOrdenFilas();
        DibujarLineaTiempo();
        DibujarBotonesNivel();
        DibujarListaEventos();
        DibujarPropiedadesEvento();
        DibujarAvisos();

        EditorGUILayout.EndScrollView();
        if (EditorGUI.EndChangeCheck())
        {
            OrdenarManteniendoSeleccion();
            EditorUtility.SetDirty(nivel);
            Repaint();
        }
    }

    // ---------- Mapa con las casillas ----------
    private void DibujarMapa()
    {
        if (estiloCasilla == null)
        {
            estiloCasilla = new GUIStyle(EditorStyles.miniLabel);
            estiloCasilla.alignment = TextAnchor.MiddleCenter;
            estiloCasilla.clipping = TextClipping.Clip;
            estiloCasilla.normal.textColor = Color.white;
        }

        EditorGUILayout.LabelField("Mapa", EditorStyles.boldLabel);

        // Paleta: qué pato se coloca y en qué segundo
        if (patos.Count == 0)
        {
            EditorGUILayout.HelpBox("Todavía no hay patos. Créalos en la pestaña 'Creador de patos'.", MessageType.Warning);
        }
        else
        {
            int idx = patos.IndexOf(patoColocar);
            if (idx < 0) { idx = 0; patoColocar = patos[0]; }
            idx = EditorGUILayout.Popup("Pato a colocar", idx, patos.Select(p => NombreDe(p)).ToArray());
            patoColocar = patos[idx];

            tiempoColocar = Mathf.Clamp(EditorGUILayout.FloatField("Sale en el segundo", tiempoColocar), 0f, nivel.duracion);
            modo = GUILayout.Toolbar(modo, new[] { "Colocar (click en una casilla)", "Seleccionar (click en una casilla)" });
        }

        const float margen = 150f;
        Rect r = ReservarVista(margen);
        EditorGUI.DrawRect(r, new Color(0.12f, 0.15f, 0.22f));

        int filas = RejillaNivel.Filas;
        int cols = RejillaNivel.Columnas;
        float cw = Mathf.Min(r.width / cols * 0.8f, 90f);
        float ch = Mathf.Min(r.height / filas * 0.75f, 32f);
        EventoSpawn sel = seleccionado >= 0 ? nivel.eventos[seleccionado] : null;

        // Líneas y etiquetas de fila (la altura de cada fila se cambia en RejillaNivel.cs)
        for (int f = 0; f < filas; f++)
        {
            Vector2 centroFila = AGui(r, RejillaNivel.Posicion(f, 0));
            Handles.color = new Color(1f, 1f, 1f, 0.07f);
            Handles.DrawLine(new Vector3(r.x, centroFila.y), new Vector3(r.xMax, centroFila.y));
            GUI.Label(new Rect(r.x - margen, centroFila.y - 9f, margen - 4f, 18f),
                RejillaNivel.NombreFila(f) + "  y " + RejillaNivel.Posicion(f, 0).y.ToString("0.00") +
                "  ord " + nivel.OrdenFila(f), EditorStyles.miniLabel);
        }

        // Etiquetas de columna
        for (int c = 0; c < cols; c++)
        {
            Vector2 centroCol = AGui(r, RejillaNivel.Posicion(0, c));
            GUI.Label(new Rect(centroCol.x - 40f, r.yMax - 15f, 80f, 14f),
                "C" + c + "  x " + RejillaNivel.Posicion(0, c).x.ToString("0.00"), estiloCasilla);
        }

        // Casillas
        Rect[,] casillas = new Rect[filas, cols];
        for (int f = 0; f < filas; f++)
        {
            for (int c = 0; c < cols; c++)
            {
                Vector2 centro = AGui(r, RejillaNivel.Posicion(f, c));
                Rect cas = new Rect(centro.x - cw / 2f, centro.y - ch / 2f, cw, ch);
                casillas[f, c] = cas;

                int n = 0;
                EventoSpawn primero = null;
                foreach (EventoSpawn e in nivel.eventos)
                {
                    if (e.fila != f || e.columna != c) continue;
                    n++;
                    if (primero == null) primero = e;
                }

                bool esSel = sel != null && sel.fila == f && sel.columna == c;
                Color relleno = n > 0 ? ColorDe(primero.pato) * new Color(1f, 1f, 1f, 0.6f) : new Color(1f, 1f, 1f, 0.08f);
                Color borde = esSel ? Color.white : new Color(1f, 1f, 1f, 0.25f);
                Handles.DrawSolidRectangleWithOutline(cas, relleno, borde);

                if (n == 1) GUI.Label(cas, NombreDe(primero.pato) + "\n" + primero.tiempo.ToString("0.#") + "s", estiloCasilla);
                else if (n > 1) GUI.Label(cas, n + " patos", estiloCasilla);
            }
        }

        // Recorrido del pato seleccionado
        if (sel != null && sel.pato != null)
        {
            Vector2 inicio = RejillaNivel.Posicion(sel.fila, sel.columna);
            List<Vector3> puntos = new List<Vector3>();
            for (float t = 0f; t <= sel.pato.tiempoEnPantalla; t += 0.03f)
            {
                Vector2 pos = Patrones.Evaluar(sel.pato, inicio, t, AspectoVista, out bool terminado);
                puntos.Add(AGui(r, Limitar(pos)));
                if (terminado) break;
            }
            Handles.color = Color.white;
            if (puntos.Count > 1) Handles.DrawAAPolyLine(2f, puntos.ToArray());
            Handles.DrawDottedLine(AGui(r, new Vector2(inicio.x, 0f)), AGui(r, inicio), 4f); // Por dónde sube
        }

        // Click en una casilla
        Event ev = Event.current;
        if (ev.type == EventType.MouseDown && ev.button == 0 && r.Contains(ev.mousePosition))
        {
            for (int f = 0; f < filas; f++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (!casillas[f, c].Contains(ev.mousePosition)) continue;
                    ClickCasilla(f, c);
                    GUI.changed = true;
                    ev.Use();
                    Repaint();
                    return;
                }
            }
        }
    }

    private void ClickCasilla(int fila, int columna)
    {
        if (modo == 0) // Colocar
        {
            if (patoColocar == null) return;
            nivel.eventos.Add(new EventoSpawn { tiempo = tiempoColocar, pato = patoColocar, fila = fila, columna = columna });
            seleccionado = nivel.eventos.Count - 1;
            return;
        }

        // Seleccionar: si hay varios en la casilla, cada click pasa al siguiente
        List<int> enCasilla = new List<int>();
        for (int i = 0; i < nivel.eventos.Count; i++)
            if (nivel.eventos[i].fila == fila && nivel.eventos[i].columna == columna) enCasilla.Add(i);

        if (enCasilla.Count == 0) { seleccionado = -1; return; }

        int pos = enCasilla.IndexOf(seleccionado);
        seleccionado = enCasilla[(pos + 1) % enCasilla.Count];
    }

    // ---------- Orden en la capa por fila ----------
    private void DibujarOrdenFilas()
    {
        mostrarOrdenFilas = EditorGUILayout.Foldout(mostrarOrdenFilas, "Orden en la capa por fila (mayor = más delante)", true);
        if (!mostrarOrdenFilas) return;

        EditorGUI.indentLevel++;
        for (int f = RejillaNivel.Filas - 1; f >= 0; f--) // De arriba (fondo) a abajo (frente), como en el mapa
            nivel.ordenPorFila[f] = EditorGUILayout.IntField(RejillaNivel.NombreFila(f), nivel.ordenPorFila[f]);
        EditorGUI.indentLevel--;

        EditorGUILayout.HelpBox("El pato usa: orden del prefab + 'Orden extra' del pato + el orden de su fila.", MessageType.None);
        if (GUILayout.Button("Restaurar valores por defecto (el frente delante)"))
        {
            for (int f = 0; f < RejillaNivel.Filas; f++) nivel.ordenPorFila[f] = NivelData.OrdenPorDefecto(f);
        }
    }

    // ---------- Línea de tiempo ----------
    private void DibujarLineaTiempo()
    {
        Rect tl = ReservarAncho(34f);
        EditorGUI.DrawRect(tl, new Color(0.18f, 0.18f, 0.18f));

        // Marca de los segundos con los que empieza el nivel
        float x5 = tl.x + Mathf.Clamp01(NivelData.DuracionInicial / nivel.duracion) * tl.width;
        EditorGUI.DrawRect(new Rect(x5, tl.y, 1f, tl.height), new Color(1f, 1f, 1f, 0.35f));

        for (int i = 0; i < nivel.eventos.Count; i++)
        {
            float x = tl.x + Mathf.Clamp01(nivel.eventos[i].tiempo / nivel.duracion) * tl.width;
            Color c = i == seleccionado ? Color.white : ColorDe(nivel.eventos[i].pato);
            EditorGUI.DrawRect(new Rect(x - 2f, tl.y + 3f, 4f, tl.height - 16f), c);
        }
        GUI.Label(new Rect(tl.x + 2f, tl.yMax - 14f, 60f, 14f), "0s", EditorStyles.miniLabel);
        GUI.Label(new Rect(x5 + 2f, tl.yMax - 14f, 80f, 14f), NivelData.DuracionInicial.ToString("0.#") + "s inicio", EditorStyles.miniLabel);
        GUI.Label(new Rect(tl.xMax - 50f, tl.yMax - 14f, 50f, 14f), nivel.duracion.ToString("0") + "s", EditorStyles.miniLabel);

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
    private void DibujarBotonesNivel()
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUI.BeginDisabledGroup(seleccionado < 0);
        if (GUILayout.Button("Duplicar"))
        {
            EventoSpawn copia = nivel.eventos[seleccionado].Clonar();
            copia.tiempo = Mathf.Min(nivel.duracion, copia.tiempo + 1f);
            nivel.eventos.Add(copia);
            seleccionado = nivel.eventos.Count - 1;
        }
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
    private void DibujarListaEventos()
    {
        EditorGUILayout.LabelField("Patos del nivel (" + nivel.eventos.Count + ") - en orden de aparición", EditorStyles.boldLabel);
        scrollEventos = EditorGUILayout.BeginScrollView(scrollEventos, GUILayout.Height(110f));
        Color fondo = GUI.backgroundColor;
        for (int i = 0; i < nivel.eventos.Count; i++)
        {
            EventoSpawn e = nivel.eventos[i];
            string estado = i < nivel.patosIniciales ? "" : "   [se desbloquea con mejora]";
            GUI.backgroundColor = i == seleccionado ? new Color(0.5f, 0.8f, 1f) : fondo;
            if (GUILayout.Button((i + 1) + ".  " + e.tiempo.ToString("0.0") + "s   " + NombreDe(e.pato) +
                    "   F" + e.fila + " C" + e.columna + estado, EditorStyles.miniButtonLeft))
                seleccionado = i;
        }
        GUI.backgroundColor = fondo;
        EditorGUILayout.EndScrollView();
    }

    // ---------- Propiedades del pato seleccionado ----------
    private void DibujarPropiedadesEvento()
    {
        if (seleccionado < 0) return;
        EventoSpawn e = nivel.eventos[seleccionado];

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Pato " + (seleccionado + 1), EditorStyles.boldLabel);
        e.pato = (PatoData)EditorGUILayout.ObjectField("Pato", e.pato, typeof(PatoData), false);
        e.tiempo = EditorGUILayout.Slider("Sale en el segundo", e.tiempo, 0f, nivel.duracion);

        string[] nombresFilas = new string[RejillaNivel.Filas];
        for (int f = 0; f < nombresFilas.Length; f++)
            nombresFilas[f] = RejillaNivel.NombreFila(f) + "  (y " + RejillaNivel.Posicion(f, 0).y.ToString("0.00") + ")";
        string[] nombresCols = new string[RejillaNivel.Columnas];
        for (int c = 0; c < nombresCols.Length; c++)
            nombresCols[c] = RejillaNivel.NombreColumna(c) + "  (x " + RejillaNivel.Posicion(0, c).x.ToString("0.00") + ")";

        e.fila = EditorGUILayout.Popup("Fila", Mathf.Clamp(e.fila, 0, nombresFilas.Length - 1), nombresFilas);
        e.columna = EditorGUILayout.Popup("Columna", Mathf.Clamp(e.columna, 0, nombresCols.Length - 1), nombresCols);
        EditorGUILayout.HelpBox("Orden en la capa: fila " + nivel.OrdenFila(e.fila) +
            (e.pato != null ? " + extra del pato " + e.pato.ordenEnCapa : "") + " (se suma al orden del prefab)", MessageType.None);
    }

    private void DibujarAvisos()
    {
        EditorGUILayout.Space();

        if (nivel.eventos.Any(x => x.pato == null || x.pato.prefab == null))
            EditorGUILayout.HelpBox("Hay patos sin pato asignado o cuyo pato no tiene prefab: no saldrán.", MessageType.Warning);

        if (nivel.eventos.Any(x => x.tiempo >= nivel.duracion))
            EditorGUILayout.HelpBox("Hay patos que aparecen a partir de la duración máxima (" + nivel.duracion.ToString("0.#") +
                " s): nunca se verán.", MessageType.Warning);
        else if (nivel.eventos.Any(x => x.tiempo >= NivelData.DuracionInicial))
            EditorGUILayout.HelpBox("Hay patos que solo se verán tras comprar tiempo extra (el nivel empieza con " +
                NivelData.DuracionInicial.ToString("0.#") + " s).", MessageType.Info);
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
}