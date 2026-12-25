using System;
using System.Collections;
using UnityEngine;

// Un sonido con su volumen (para los efectos y para cada canción).
[Serializable]
public class Sonido
{
    public AudioClip clip;
    [Range(0f, 1f)] public float volumen = 1f;
}

// Efectos de sonido y música del juego.
// Ponlo en un objeto vacío PROPIO (por ejemplo "Audio") en la raíz de la primera escena:
// se mantiene al cambiar de escena, así la música no se corta ni se reinicia al ir a la tienda.
//
// Música (siempre con fundido al entrar y al salir):
//   - Menú:  cuando no hay ronda en marcha (tienda, antes de empezar...).
//   - Ronda: mientras dura la ronda.
//   - Boss:  desde que aparece el boss.
//   - Al derrotar al boss la música se apaga; al acabar la ronda vuelve la del menú.
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instancia { get; private set; }

    private enum Pista { Silencio, Menu, Ronda, Boss }

    private class Canal
    {
        public AudioSource fuente;
        public float objetivo;   // Volumen al que va
        public float velocidad;  // Cuánto cambia el volumen por segundo
    }

    [Header("Efectos de sonido")]
    [SerializeField] private Sonido disparo;
    [SerializeField] private Sonido golpePato;
    [Tooltip("Al darle a una mejora, al botón de cambio de escena o al de inicio de ronda.")]
    [SerializeField] private Sonido golpeInterfaz;
    [SerializeField] private Sonido golpeBoss;
    [Tooltip("Recarga del disparo: suena al disparar (o al acabar la recarga, según el ajuste de Disparo).")]
    [SerializeField] private Sonido recarga;
    [Tooltip("Cuando una mirilla automática termina de recargar.")]
    [SerializeField] private Sonido mirillaLista;
    [Range(0f, 1f)][SerializeField] private float volumenEfectos = 1f;

    [Header("Música (se repite en bucle)")]
    [Tooltip("Cuando no estás en ronda.")]
    [SerializeField] private Sonido musicaMenu;
    [Tooltip("Mientras dura la ronda.")]
    [SerializeField] private Sonido musicaRonda;
    [Tooltip("Desde que aparece el boss.")]
    [SerializeField] private Sonido musicaBoss;
    [Range(0f, 1f)][SerializeField] private float volumenMusica = 1f;

    [Header("Fundidos (segundos)")]
    [SerializeField] private float fundidoEntrada = 1.5f;
    [SerializeField] private float fundidoSalida = 1.5f;

    private AudioSource efectos;
    private readonly Canal[] canales = new Canal[3]; // Tres canales para poder solapar los fundidos
    private Pista? pistaActual;
    private bool bossEnCurso;
    private bool bossDerrotado;

    private void Awake()
    {
        if (Instancia != null && Instancia != this) { Destroy(gameObject); return; }
        Instancia = this;
        DontDestroyOnLoad(gameObject);

        efectos = gameObject.AddComponent<AudioSource>();
        efectos.playOnAwake = false;

        for (int i = 0; i < canales.Length; i++)
        {
            AudioSource fuente = gameObject.AddComponent<AudioSource>();
            fuente.playOnAwake = false;
            fuente.loop = true;
            fuente.volume = 0f;
            canales[i] = new Canal { fuente = fuente };
        }
    }

    private void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    // ---------- Efectos (se pueden llamar desde cualquier script, aunque no haya AudioManager) ----------
    public static void SonarDisparo() { if (Instancia != null) Instancia.Reproducir(Instancia.disparo); }
    public static void SonarGolpePato() { if (Instancia != null) Instancia.Reproducir(Instancia.golpePato); }
    public static void SonarInterfaz() { if (Instancia != null) Instancia.Reproducir(Instancia.golpeInterfaz); }
    public static void SonarGolpeBoss() { if (Instancia != null) Instancia.Reproducir(Instancia.golpeBoss); }

    public static void SonarMirillaLista() { if (Instancia != null) Instancia.Reproducir(Instancia.mirillaLista); }

    // Con retraso > 0 suena pasado ese tiempo (se hace desde aquí porque este objeto no se destruye al cambiar de escena).
    public static void SonarRecarga(float retraso = 0f)
    {
        if (Instancia == null) return;
        if (retraso <= 0f) Instancia.Reproducir(Instancia.recarga);
        else Instancia.StartCoroutine(Instancia.ReproducirTras(Instancia.recarga, retraso));
    }

    private IEnumerator ReproducirTras(Sonido sonido, float segundos)
    {
        yield return new WaitForSeconds(segundos);
        Reproducir(sonido);
    }

    // Cualquier otro efecto suelto (por ejemplo el sonido de derrota de un boss).
    public static void SonarEfecto(AudioClip clip, float volumen = 1f)
    {
        if (Instancia == null || clip == null) return;
        Instancia.efectos.PlayOneShot(clip, volumen * Instancia.volumenEfectos);
    }

    // ---------- Avisos de los bosses para la música ----------
    public static void MusicaBossAparece() { if (Instancia != null) Instancia.bossEnCurso = true; }
    public static void MusicaBossDerrotado() { if (Instancia != null) Instancia.bossDerrotado = true; }

    private void Reproducir(Sonido sonido)
    {
        if (sonido == null || sonido.clip == null) return;
        efectos.PlayOneShot(sonido.clip, sonido.volumen * volumenEfectos);
    }

    // ---------- Música ----------
    private void Update()
    {
        ElegirPista();
        AplicarFundidos();
    }

    // Decide qué pista toca según el estado del juego.
    private void ElegirPista()
    {
        TiempoRonda tr = TiempoRonda.Instancia;
        bool enRonda = tr != null && tr.Activa;

        if (!enRonda)
        {
            bossEnCurso = false;
            bossDerrotado = false;
        }

        Pista objetivo;
        if (!enRonda) objetivo = Pista.Menu;
        else if (bossDerrotado) objetivo = Pista.Silencio;
        else if (bossEnCurso) objetivo = Pista.Boss;
        else objetivo = Pista.Ronda;

        CambiarPista(objetivo);
    }

    private void CambiarPista(Pista nueva)
    {
        if (pistaActual == nueva) return;
        pistaActual = nueva;

        // Lo que suena ahora se apaga con fundido de salida
        foreach (Canal c in canales)
        {
            if (!c.fuente.isPlaying || c.objetivo <= 0f) continue;
            c.objetivo = 0f;
            c.velocidad = Mathf.Max(0.0001f, c.fuente.volume) / Mathf.Max(0.01f, fundidoSalida);
        }

        // La nueva entra con fundido de entrada
        Sonido cancion = CancionDe(nueva);
        if (cancion == null || cancion.clip == null) return; // Silencio

        Canal libre = CanalLibre();
        libre.fuente.clip = cancion.clip;
        libre.fuente.volume = 0f;
        libre.fuente.Play();
        libre.objetivo = cancion.volumen * volumenMusica;
        libre.velocidad = libre.objetivo / Mathf.Max(0.01f, fundidoEntrada);
    }

    private Sonido CancionDe(Pista pista)
    {
        switch (pista)
        {
            case Pista.Menu: return musicaMenu;
            case Pista.Ronda: return musicaRonda;
            case Pista.Boss: return musicaBoss;
            default: return null;
        }
    }

    // Un canal que no esté sonando; si todos suenan, el que menos volumen tenga.
    private Canal CanalLibre()
    {
        Canal mejor = canales[0];
        foreach (Canal c in canales)
        {
            if (!c.fuente.isPlaying) return c;
            if (c.fuente.volume < mejor.fuente.volume) mejor = c;
        }
        return mejor;
    }

    private void AplicarFundidos()
    {
        foreach (Canal c in canales)
        {
            if (!c.fuente.isPlaying) continue;

            c.fuente.volume = Mathf.MoveTowards(c.fuente.volume, c.objetivo, c.velocidad * Time.unscaledDeltaTime);

            if (c.objetivo <= 0f && c.fuente.volume <= 0.0001f)
            {
                c.fuente.Stop();
                c.fuente.clip = null;
            }
        }
    }
}