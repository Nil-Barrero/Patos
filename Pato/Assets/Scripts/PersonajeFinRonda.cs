using UnityEngine;

// Personaje que sale al final cuando han desaparecido todos los patos:
// sube como un pato, dice su diálogo (CharacterDialog), baja y entonces termina la ronda.
// Solo hace todo esto si "activo" es true. El spawner lo activa al crearlo; un personaje
// colocado a mano (por ejemplo en la tienda) lo deja en false y se comporta como uno normal.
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

    private CharacterDialog dialogo;
    private Camera cam;
    private Estado estado = Estado.Subiendo;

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

    public void Activar() => activo = true;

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
                    dialogo.Comenzar();
                }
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