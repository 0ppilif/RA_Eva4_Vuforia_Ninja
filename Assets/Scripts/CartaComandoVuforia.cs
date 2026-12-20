using UnityEngine;

/// <summary>
/// Convierte una carta física (ImageTarget de Vuforia) en un "botón" del mundo real.
///
/// Va en cada ImageTarget de comando (ImageTarget_Correr, ImageTarget_Saltar).
/// Su DefaultObserverEventHandler (con Status Filter = "Tracked") debe llamar:
///   On Target Found () → CartaComandoVuforia.AlDetectarCarta
///   On Target Lost  () → CartaComandoVuforia.AlPerderCarta
///
/// Cada vez que la carta ENTRA en cámara, se ejecuta su acción una vez.
/// Para repetirla: tapar/retirar la carta y volver a mostrarla.
/// </summary>
[DisallowMultipleComponent]
public class CartaComandoVuforia : MonoBehaviour
{
    [Header("Obligatorio")]
    [Tooltip("Controlador del personaje (el modelo 3D hijo de ImageTarget_Ninja).")]
    [SerializeField] private ControladorPersonajeVuforia controlador;

    [Tooltip("Acción que dispara esta carta.")]
    [SerializeField] private AccionPersonaje accion = AccionPersonaje.Correr;

    [Header("Ajustes")]
    [Tooltip("Segundos mínimos entre dos activaciones de esta carta (filtra parpadeos del tracking).")]
    [SerializeField, Min(0f)] private float enfriamiento = 2f;

    /// <summary>True mientras Vuforia ve esta carta.</summary>
    public bool CartaVisible { get; private set; }

    private float tiempoUltimaActivacion = float.NegativeInfinity;

    private void Awake()
    {
        if (controlador == null)
        {
            // Respaldo: si se olvidó arrastrarlo, se busca en la escena.
            controlador = FindAnyObjectByType<ControladorPersonajeVuforia>();
            if (controlador == null)
                Debug.LogError($"[{name}] CartaComandoVuforia: falta asignar el ControladorPersonajeVuforia.", this);
            else
                Debug.LogWarning($"[{name}] CartaComandoVuforia: Controlador no asignado en el Inspector; se encontró automáticamente.", this);
        }
    }

    /// <summary>Conectar en DefaultObserverEventHandler → On Target Found ().</summary>
    public void AlDetectarCarta()
    {
        CartaVisible = true;
        if (controlador == null) return;

        if (Time.unscaledTime - tiempoUltimaActivacion < enfriamiento)
            return;

        // El enfriamiento solo corre si la acción realmente se ejecutó
        // (por ejemplo, no corre si la carta NINJA aún no estaba visible).
        if (controlador.EjecutarAccion(accion, "carta"))
            tiempoUltimaActivacion = Time.unscaledTime;
    }

    /// <summary>Conectar en DefaultObserverEventHandler → On Target Lost ().</summary>
    public void AlPerderCarta()
    {
        CartaVisible = false;
    }
}
