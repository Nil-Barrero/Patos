using System;
using UnityEngine;

// 1r: Disparo. Click izquierdo -> impacta en lo que haya bajo el ratón.
public class Disparo : MonoBehaviour
{
    [SerializeField] private Camera camara;
    [SerializeField] private LayerMask capasDisparables = ~0;
    [SerializeField] private float tiempoEntreDisparos = 0.15f;

    private float proximoDisparo;

    private void Awake()
    {
        if (camara == null) camara = Camera.main;
    }

    private void Update()
    {
        if (Input.GetMouseButtonDown(0) && Time.time >= proximoDisparo)
        {
            proximoDisparo = Time.time + tiempoEntreDisparos;
            Disparar();
        }
    }

    private void Disparar()
    {
        Vector2 posicion = camara.ScreenToWorldPoint(Input.mousePosition);
        Collider2D impacto = Physics2D.OverlapPoint(posicion, capasDisparables);

        if (impacto == null) return; // Fallo

        IDisparable objetivo = impacto.GetComponent<IDisparable>();
        if (objetivo != null) objetivo.RecibirDisparo();
    }
}