using UnityEngine;

// Personaje que sale al final cuando han desaparecido todos los patos:
// sube como un pato, dice su diálogo (CharacterDialog), baja y entonces termina la ronda.
// Solo hace todo esto si "activo" es true. El spawner lo activa al crearlo; un personaje
// colocado a mano (por ejemplo el de la tienda) lo deja en false y se comporta como uno normal.
// El prefab necesita este script, CharacterDialog y, si quieres poder dispararle, un Collider2D.
[RequireComponent(typeof(CharacterDialog))]
public class PersonajeFinRonda : MonoBehaviour
{
    private enum Estado { Subiendo, Hablando, Bajando }

    [Tooltip("Solo si es true hace de personaje final. Déjalo en false en el prefab y en la tienda.")]
    public bool activo = false;

    [SerializeField] private float velocidadVertical = 4f;
    [SerializeField, Range(0f, 1f)] private float posX = 0.5f;          // Posición horizontal (0-1 de pantalla)
    [SerializeField, Range(0.05f, 0.95f)] private float altura = 0.5f;  // Altura a la que se queda hablando
    [Tooltip("Seguridad: si el diálogo no termina en este tiempo, el personaje se va igualmente " +
             "para que la ronda no se quede bloqueada con el reloj parado.")]
    [SerializeField] private float tiempoMaximoHablando = 60f;

    private CharacterDialog dialogo;
    private Camera cam;
    private Estado estado = Estado.Subiendo;
    private float tiempoHablando;

    private void Awake()
    {
        dialogo = GetComponent<CharacterDialog>();
        cam = Camera.main;
        dialogo.AlTerminarDialogo += AlTerminarDialogo;
    }

    private void OnDestroy()
    {
        if (dialogo != null) dialogo.AlTerminarDialogo -= AlTerminarDialogo;
    }

    public void Activar()
    {
        activo = true;

        // Este personaje controla su propio movimiento y su diálogo. El PanelDeslizante (el de la tienda,
        // por si el prefab lo lleva) lo sacaría de la pantalla y apagaría su diálogo durante la ronda.
        PanelDeslizante panel = GetComponent<PanelDeslizante>();
        if (panel != null) panel.enabled = false;

        dialogo.enabled = true;
    }

    // Lo llama el spawner: coloca el personaje fuera de pantalla, por debajo.
    public void Inicializar(float alturaAparicion)
    {
        Vector3 pos = cam.ViewportToWorldPoint(new Vector3(posX, alturaAparicion, 0f));
        pos.z = transform.position.z;
        transform.position = pos;
    }

    private void Update()
    {
        if (!activo) return;

        switch (estado)
        {
            case Estado.Subiendo:
                transform.Translate(Vector3.up * velocidadVertical * Time.deltaTime, Space.World);
                if (cam.WorldToViewportPoint(transform.position).y >= altura)
                {
                    estado = Estado.Hablando;
                    tiempoHablando = 0f;

                    if (!dialogo.Comenzar())
                    {
                        Debug.LogWarning("PersonajeFinRonda: el diálogo no ha podido empezar (¿el CharacterDialog está " +
                                         "desactivado o no tiene diálogos?). El personaje se va para no bloquear la ronda.", this);
                        estado = Estado.Bajando;
                    }
                }
                break;

            case Estado.Hablando:
                tiempoHablando += Time.deltaTime;
                if (tiempoHablando >= tiempoMaximoHablando) estado = Estado.Bajando; // Seguridad
                break;

            case Estado.Bajando:
                transform.Translate(Vector3.down * velocidadVertical * Time.deltaTime, Space.World);
                if (cam.WorldToViewportPoint(transform.position).y < -0.2f)
                {
                    if (TiempoRonda.Instancia != null) TiempoRonda.Instancia.FinalizarRonda();
                    Destroy(gameObject);
                }
                break;
        }
    }

    private void AlTerminarDialogo()
    {
        if (activo) estado = Estado.Bajando;
    }
}