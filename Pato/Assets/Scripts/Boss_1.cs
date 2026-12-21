using System;
using System.Collections.Generic;
using UnityEngine;

public enum MovimientoBoss1
{
    Horizontal, // Se mueve en horizontal hasta la casilla de destino y frena
    Voltereta,  // Salta dando una vuelta (gira en el eje Z) hasta la casilla de destino, normalmente de otra fila
    Descenso    // Baja hasta salir de la pantalla, cambia de casilla escondido y vuelve a subir en la de destino
}

// Un paso del circuito del Boss_1: cómo se mueve y a qué casilla llega.
[Serializable]
public class PasoBoss1
{
    public MovimientoBoss1 tipo;
    public int fila;
    public int columna;
}

// Boss_1. Todo lo general (vidas, derrota, puntos...) está en Boss; aquí solo está su movimiento:
// recorre un circuito de pasos (se dibuja en Herramientas > Editor de Niveles > Creador de bosses)
// y al acabar el último vuelve a empezar por el primero.
public class Boss_1 : Boss
{
    private enum FasePaso { Movimiento, Pausa, Bajando, Oculto, Subiendo }

    [Header("Movimiento")]
    [Tooltip("Fracción del ancho de pantalla que recorre por segundo en el movimiento horizontal.")]
    public float velocidadMovimiento = 0.4f;
    [Tooltip("Segundos que se queda quieto al acabar cada movimiento.")]
    public float pausaEntrePasos = 0.3f;
    public float duracionVoltereta = 0.8f;
    [Tooltip("Altura del salto de la voltereta (fracción del alto de pantalla).")]
    public float alturaVoltereta = 0.12f;
    public int vueltasVoltereta = 1;
    [Tooltip("Segundos que se queda escondido fuera de pantalla en el descenso.")]
    public float pausaOculto = 0.5f;
    [Tooltip("Arrastra aquí el sprite del boss (hijo del prefab): la voltereta lo hará girar solo a él, " +
             "sin girar el collider. Si se deja vacío, gira todo el boss.")]
    public Transform spriteGiro;

    [Header("Circuito (se edita en el Creador de bosses)")]
    public List<PasoBoss1> circuito = new List<PasoBoss1>();

    private int indicePaso;
    private bool pasoIniciado;
    private PasoBoss1 paso;
    private FasePaso fase;
    private float tFase;
    private float duracionFase;
    private Vector2 desde;
    private Vector2 hasta;
    private Vector2 posicion; // Posición actual en coordenadas de pantalla (0-1)

    private bool filaCambiada;           // En la voltereta, el orden de capa cambia una sola vez, a mitad del salto
    private Quaternion rotacionLocalBase; // Rotación del sprite (o del boss) antes de girar

    private Transform ObjetivoGiro => spriteGiro != null ? spriteGiro : transform;

    protected override void Awake()
    {
        base.Awake();
        rotacionLocalBase = ObjetivoGiro.localRotation;
    }

    // Se pone rojo el sprite que da la voltereta (el palo no).
    protected override SpriteRenderer[] SpritesDeDano()
    {
        if (spriteDano == null && spriteGiro != null) return spriteGiro.GetComponentsInChildren<SpriteRenderer>();
        return base.SpritesDeDano();
    }

    protected override void Enderezar()
    {
        base.Enderezar();
        ObjetivoGiro.localRotation = rotacionLocalBase;
    }

    protected override void AlActivarse()
    {
        posicion = inicio;
        indicePaso = 0;
        pasoIniciado = false;
    }

    protected override void ActualizarMovimiento()
    {
        if (circuito == null || circuito.Count == 0) return; // Sin circuito: se queda quieto

        if (!pasoIniciado) IniciarPaso();
        tFase += Time.deltaTime;

        if (fase == FasePaso.Pausa)
        {
            if (tFase >= duracionFase) SiguientePaso();
            return;
        }

        if (paso.tipo == MovimientoBoss1.Descenso) ActualizarDescenso();
        else ActualizarSalto();
    }

    private void IniciarPaso()
    {
        paso = circuito[indicePaso % circuito.Count];
        desde = posicion;
        hasta = RejillaNivel.Posicion(paso.fila, paso.columna);
        tFase = 0f;
        pasoIniciado = true;
        filaCambiada = false;

        switch (paso.tipo)
        {
            case MovimientoBoss1.Horizontal:
                fase = FasePaso.Movimiento;
                duracionFase = DuracionPorDistancia();
                break;
            case MovimientoBoss1.Voltereta:
                fase = FasePaso.Movimiento;
                duracionFase = Mathf.Max(0.1f, duracionVoltereta);
                break;
            default: // Descenso
                fase = FasePaso.Bajando;
                break;
        }
    }

    private float DuracionPorDistancia()
    {
        Vector2 d = hasta - desde;
        float distancia = new Vector2(d.x, d.y / Mathf.Max(0.1f, cam.aspect)).magnitude;
        return Mathf.Max(0.1f, distancia / Mathf.Max(0.01f, velocidadMovimiento));
    }

    // Movimiento horizontal (frena al llegar) y voltereta (salto con una vuelta en el eje Z).
    private void ActualizarSalto()
    {
        float u = Mathf.Clamp01(tFase / duracionFase);

        if (paso.tipo == MovimientoBoss1.Horizontal)
        {
            float freno = 1f - (1f - u) * (1f - u); // Empieza rápido y va frenando hasta parar
            Mover(Vector2.Lerp(desde, hasta, freno));
        }
        else
        {
            float suave = Mathf.SmoothStep(0f, 1f, u);
            Vector2 p = Vector2.Lerp(desde, hasta, suave);
            p.y += alturaVoltereta * 4f * u * (1f - u); // Arco del salto
            Mover(p);

            float sentido = hasta.x > desde.x ? -1f : 1f; // Gira hacia el lado al que va
            float giro = 360f * Mathf.Max(1, vueltasVoltereta) * suave * sentido;
            ObjetivoGiro.localRotation = rotacionLocalBase * Quaternion.Euler(0f, 0f, giro);

            // A mitad del salto pasa a dibujarse con el orden de la fila a la que va
            if (u >= 0.5f && !filaCambiada)
            {
                CambiarFila(paso.fila);
                filaCambiada = true;
            }
        }

        if (u >= 1f)
        {
            Mover(hasta);
            Enderezar();
            TerminarPaso();
        }
    }

    // Baja hasta salir de pantalla, cambia de casilla escondido y sube hasta la nueva casilla.
    private void ActualizarDescenso()
    {
        switch (fase)
        {
            case FasePaso.Bajando:
                transform.Translate(Vector3.down * velocidadVertical * Time.deltaTime, Space.World);
                if (FueraDePantalla())
                {
                    fase = FasePaso.Oculto;
                    tFase = 0f;
                    duracionFase = Mathf.Max(0f, pausaOculto);
                }
                break;

            case FasePaso.Oculto:
                if (tFase >= duracionFase)
                {
                    // Cambia de columna sin que se vea y empieza a subir por la columna de destino.
                    Vector3 w = cam.ViewportToWorldPoint(new Vector3(hasta.x, 0f, 0f));
                    transform.position = new Vector3(w.x, transform.position.y, transform.position.z);
                    CambiarFila(paso.fila); // Escondido: ya sube con el orden de la fila de destino
                    fase = FasePaso.Subiendo;
                }
                break;

            case FasePaso.Subiendo:
                transform.Translate(Vector3.up * velocidadVertical * Time.deltaTime, Space.World);
                if (cam.WorldToViewportPoint(transform.position).y >= hasta.y)
                {
                    Mover(hasta);
                    TerminarPaso();
                }
                break;
        }
    }

    private void TerminarPaso()
    {
        CambiarFila(paso.fila);
        posicion = hasta;
        fase = FasePaso.Pausa;
        tFase = 0f;
        duracionFase = Mathf.Max(0f, pausaEntrePasos);
    }

    private void SiguientePaso()
    {
        indicePaso = (indicePaso + 1) % circuito.Count; // Al acabar el circuito, vuelve a empezar
        pasoIniciado = false;
    }
}