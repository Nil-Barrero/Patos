// Ponlo en el objeto que contiene Dinero y Puntuacion para no perderlos al cambiar de escena.
using UnityEngine;

public class PersistenteEntreEscenas : MonoBehaviour
{
    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
    }
}
