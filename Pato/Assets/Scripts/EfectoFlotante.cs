using TMPro;
using UnityEngine;

// Mueve un objeto y baja su opacidad poco a poco hasta que desaparece; entonces lo destruye.
// Funciona con SpriteRenderers y con textos TextMeshPro (en el propio objeto o en sus hijos).
public class EfectoFlotante : MonoBehaviour
{
    private Vector3 velocidad;   // Unidades por segundo (en el mundo)
    private float retraso;       // Segundos antes de empezar a desvanecerse
    private float duracion;      // Segundos que tarda en desvanecerse del todo
    private float t;

    private SpriteRenderer[] sprites;
    private float[] alfaSprites;
    private TMP_Text[] textos;
    private float[] alfaTextos;

    public void Configurar(Vector3 velocidad, float retraso, float duracion)
    {
        this.velocidad = velocidad;
        this.retraso = Mathf.Max(0f, retraso);
        this.duracion = Mathf.Max(0.01f, duracion);

        sprites = GetComponentsInChildren<SpriteRenderer>();
        alfaSprites = new float[sprites.Length];
        for (int i = 0; i < sprites.Length; i++) alfaSprites[i] = sprites[i].color.a;

        textos = GetComponentsInChildren<TMP_Text>();
        alfaTextos = new float[textos.Length];
        for (int i = 0; i < textos.Length; i++) alfaTextos[i] = textos[i].alpha;
    }

    private void Update()
    {
        if (sprites == null) return; // Todavía sin configurar

        t += Time.deltaTime;
        transform.position += velocidad * Time.deltaTime;

        float fundido = Mathf.Clamp01((t - retraso) / duracion); // 0 = opaco, 1 = invisible
        float opacidad = 1f - fundido;

        for (int i = 0; i < sprites.Length; i++)
        {
            if (sprites[i] == null) continue;
            Color c = sprites[i].color;
            c.a = alfaSprites[i] * opacidad;
            sprites[i].color = c;
        }
        for (int i = 0; i < textos.Length; i++)
        {
            if (textos[i] != null) textos[i].alpha = alfaTextos[i] * opacidad;
        }

        if (fundido >= 1f) Destroy(gameObject);
    }
}