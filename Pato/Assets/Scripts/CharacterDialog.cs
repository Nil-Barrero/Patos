using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

// Una frase del diálogo: texto + sprite del personaje mientras la dice.
[Serializable]
public class FraseDialogo
{
    [TextArea(2, 5)] public string texto;
    [Tooltip("Si se deja vacío se mantiene el sprite anterior.")]
    public Sprite sprite;
    [Tooltip("Segundos en pantalla. 0 = usar la duración por defecto del personaje.")]
    public float duracion = 0f;
}

// Un diálogo = varias frases seguidas.
[Serializable]
public class Dialogo
{
    public string nombre;
    public List<FraseDialogo> frases = new List<FraseDialogo>();
}

// Personaje que habla con diálogos aleatorios.
//  - Dialogo 0: solo se dice al volver a la escena si un diálogo se quedó interrumpido.
//  - Dialogo 1..X: se eligen al azar, sin repetir hasta haber dicho todos. Luego se vuelve a barajar.
//  - Al cambiar de escena se guarda el diálogo y la frase. Si había uno a medias, al volver:
//    Dialogo 0 y después continúa donde estaba. Si no, sigue con un diálogo aleatorio sin más.
public class CharacterDialog : MonoBehaviour, IDisparable
{
    // Progreso guardado por personaje. Es estático para sobrevivir al cambio de escena.
    private class Estado
    {
        public int dialogoActual = -1;               // -1 = no estaba en mitad de ningún diálogo
        public int frase;                            // Frase en la que estaba
        public List<int> pendientes = new List<int>(); // Diálogos que aún no se han dicho en esta vuelta
        public int ultimo = -1;                      // Último diálogo elegido (evita repetirlo al rebarajar)
    }

    private static readonly Dictionary<string, Estado> estados = new Dictionary<string, Estado>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ReiniciarEstados() => estados.Clear();

    // Borra el progreso de todos los personajes (por ejemplo al empezar una partida nueva).
    public static void ReiniciarTodosLosPersonajes() => estados.Clear();

    [Header("Identificación")]
    [Tooltip("Nombre único para guardar el progreso. Si está vacío se usa el nombre del objeto.")]
    [SerializeField] private string idPersonaje = "Personaje";

    [Header("Salida")]
    [SerializeField] private TMP_Text textoDialogo;
    [Tooltip("Opcional: globo/panel que se muestra solo mientras habla.")]
    [SerializeField] private GameObject globo;
    [Tooltip("Usa SpriteRenderer, Image (UI) o ambos, según cómo sea tu personaje.")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Image imagen;
    [SerializeField] private Sprite spriteInicial;

    [Header("Diálogos (el 0 es el de retomar; del 1 en adelante, aleatorios)")]
    [SerializeField] private List<Dialogo> dialogos = new List<Dialogo>();

    [Header("Ritmo")]
    [SerializeField] private float duracionPorDefecto = 3f;
    [SerializeField] private float pausaEntreDialogos = 3f;
    [Tooltip("Dice el Dialogo 0 al volver a la escena solo si había un diálogo interrumpido.")]
    [FormerlySerializedAs("saludarAlEntrar")]
    [SerializeField] private bool decirDialogo0AlRetomar = true;
    [SerializeField] private bool avanzarAutomaticamente = true;
    [Tooltip("Disparar al personaje salta a la siguiente frase. Necesita un Collider2D.")]
    [SerializeField] private bool avanzarAlDisparar = true;

    [Header("Personaje de final de ronda")]
    [Tooltip("Dice un único diálogo y avisa con AlTerminarDialogo. No empieza solo: hay que llamar a Comenzar().")]
    [SerializeField] private bool terminarTrasUnDialogo = false;

    // Se dispara cuando acaba el diálogo (solo en modo terminarTrasUnDialogo).
    public event Action AlTerminarDialogo;

    private Estado estado;
    private Coroutine rutina;
    private bool avanzar;

    private PersonajeFinRonda personajeFinal;

    // Modo final: un solo diálogo y avisa al acabar. Se activa con la casilla de abajo o cuando
    // el PersonajeFinRonda del mismo objeto tiene "activo" en true (así el de la tienda sigue normal).
    private bool ModoFinal => terminarTrasUnDialogo || (personajeFinal != null && personajeFinal.activo);

    // El personaje final usa su propio progreso para no mezclarse con el personaje normal.
    private string Clave =>
        (string.IsNullOrEmpty(idPersonaje) ? gameObject.name : idPersonaje) + (ModoFinal ? "_final" : "");

    private void Awake()
    {
        personajeFinal = GetComponent<PersonajeFinRonda>();
    }

    private void AsegurarEstado()
    {
        if (!estados.TryGetValue(Clave, out estado))
        {
            estado = new Estado();
            estados[Clave] = estado;
        }
    }

    private void OnValidate()
    {
        // Evita que el diálogo se quede bloqueado sin forma de avanzar.
        if (!avanzarAutomaticamente && !avanzarAlDisparar) avanzarAutomaticamente = true;

        for (int i = 0; i < dialogos.Count; i++)
            if (dialogos[i] != null && string.IsNullOrEmpty(dialogos[i].nombre))
                dialogos[i].nombre = "Dialogo " + i;
    }

    private void OnEnable()
    {
        if (spriteInicial != null) AplicarSprite(spriteInicial);
        MostrarGlobo(false);
        StartCoroutine(ArrancarTrasUnFrame());
    }

    private void OnDisable()
    {
        // El progreso ya está guardado en 'estado' (se actualiza en cada frase).
        StopAllCoroutines();
        rutina = null;

        // Al irse el personaje (o cambiar de escena) se ocultan la caja del diálogo y su texto del Canvas.
        if (gameObject.scene.isLoaded) MostrarGlobo(false);
    }

    // Espera un frame para que quien instancia al personaje pueda configurarlo
    // (por ejemplo activar PersonajeFinRonda) antes de decidir en qué modo funciona.
    private IEnumerator ArrancarTrasUnFrame()
    {
        yield return null;
        AsegurarEstado();
        if (!ModoFinal) Comenzar();
    }

    // ---------- Flujo principal ----------
    private IEnumerator Rutina()
    {
        if (ModoFinal) estado.dialogoActual = -1; // Este modo no retoma diálogos

        bool habiaInterrumpido = estado.dialogoActual >= 1 && TieneFrases(estado.dialogoActual);

        // 1. Dialogo 0: solo si se interrumpió un diálogo (no guarda progreso)
        if (habiaInterrumpido && decirDialogo0AlRetomar && TieneFrases(0))
        {
            yield return Reproducir(0, 0, false);
            yield return Pausa();
        }

        // 2. Retomar el diálogo que estaba a medias
        if (habiaInterrumpido)
        {
            yield return Reproducir(estado.dialogoActual, estado.frase, true);
            estado.dialogoActual = -1;
            yield return Pausa();
        }
        else
        {
            estado.dialogoActual = -1;
        }

        // 3. Diálogos aleatorios sin repetir
        while (true)
        {
            int d = SiguienteDialogo();
            if (d < 0) break; // No hay diálogos del 1 en adelante

            estado.dialogoActual = d;
            estado.frase = 0;
            yield return Reproducir(d, 0, true);
            estado.dialogoActual = -1;
            if (ModoFinal) break;
            yield return Pausa();
        }

        MostrarGlobo(false);
        if (ModoFinal)
        {
            rutina = null;
            AlTerminarDialogo?.Invoke();
        }
    }

    private IEnumerator Reproducir(int indiceDialogo, int desdeFrase, bool guardar)
    {
        List<FraseDialogo> frases = dialogos[indiceDialogo].frases;
        desdeFrase = Mathf.Clamp(desdeFrase, 0, frases.Count - 1);
        MostrarGlobo(true);

        for (int i = desdeFrase; i < frases.Count; i++)
        {
            if (guardar)
            {
                estado.dialogoActual = indiceDialogo;
                estado.frase = i;
            }

            Sprite sprite = BuscarSprite(frases, i);
            if (sprite != null) AplicarSprite(sprite);
            if (textoDialogo != null) textoDialogo.text = frases[i].texto;

            avanzar = false;
            float duracion = frases[i].duracion > 0f ? frases[i].duracion : duracionPorDefecto;
            float t = 0f;
            while (!avanzar && (!avanzarAutomaticamente || t < duracion))
            {
                t += Time.deltaTime;
                yield return null;
            }
        }
        avanzar = false;
    }

    private IEnumerator Pausa()
    {
        MostrarGlobo(false);
        avanzar = false;
        float t = 0f;
        while (t < pausaEntreDialogos && !avanzar)
        {
            t += Time.deltaTime;
            yield return null;
        }
        avanzar = false;
    }

    // ---------- Elección aleatoria sin repetir ----------
    private int SiguienteDialogo()
    {
        // El personaje final puede usar cualquier diálogo de la lista (incluido el 0).
        int primero = ModoFinal ? 0 : 1;
        estado.pendientes.RemoveAll(i => !TieneFrases(i) || i < primero);

        if (estado.pendientes.Count == 0)
        {
            for (int i = primero; i < dialogos.Count; i++)
                if (TieneFrases(i)) estado.pendientes.Add(i);

            if (estado.pendientes.Count == 0) return -1;

            Barajar(estado.pendientes);

            // Al rebarajar, que el primero no sea el último que se dijo.
            if (estado.pendientes.Count > 1 && estado.pendientes[0] == estado.ultimo)
            {
                int j = UnityEngine.Random.Range(1, estado.pendientes.Count);
                int tmp = estado.pendientes[0];
                estado.pendientes[0] = estado.pendientes[j];
                estado.pendientes[j] = tmp;
            }
        }

        int elegido = estado.pendientes[0];
        estado.pendientes.RemoveAt(0);
        estado.ultimo = elegido;
        return elegido;
    }

    private static void Barajar(List<int> lista)
    {
        for (int i = lista.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            int tmp = lista[i];
            lista[i] = lista[j];
            lista[j] = tmp;
        }
    }

    // ---------- Utilidades ----------
    private bool TieneFrases(int i) =>
        i >= 0 && i < dialogos.Count && dialogos[i] != null &&
        dialogos[i].frases != null && dialogos[i].frases.Count > 0;

    // Sprite de esta frase o, si no tiene, el de la frase anterior más cercana del mismo diálogo.
    private static Sprite BuscarSprite(List<FraseDialogo> frases, int indice)
    {
        for (int j = indice; j >= 0; j--)
            if (frases[j].sprite != null) return frases[j].sprite;
        return null; // Ninguna: se mantiene el sprite que ya se estaba mostrando
    }

    private void AplicarSprite(Sprite s)
    {
        if (spriteRenderer != null) spriteRenderer.sprite = s;
        if (imagen != null) imagen.sprite = s;
    }

    private void MostrarGlobo(bool visible)
    {
        if (globo == null) return;
        globo.SetActive(visible);

        // Si el texto está en otro sitio (p. ej. en un Canvas), también se oculta con el globo.
        if (textoDialogo != null && !textoDialogo.transform.IsChildOf(globo.transform))
            textoDialogo.gameObject.SetActive(visible);
    }

    // ---------- API pública ----------
    // Devuelve false si no ha podido empezar (por ejemplo, porque el componente está desactivado).
    public bool Comenzar()
    {
        AsegurarEstado();
        if (rutina == null && isActiveAndEnabled) rutina = StartCoroutine(Rutina());
        return rutina != null;
    }

    public void SaltarFrase() => avanzar = true;

    public void RecibirDisparo()
    {
        if (avanzarAlDisparar) avanzar = true;
    }

    // Olvida el progreso de este personaje.
    public void ReiniciarProgreso()
    {
        if (estado == null) return;
        estado.dialogoActual = -1;
        estado.frase = 0;
        estado.pendientes.Clear();
        estado.ultimo = -1;
    }
}