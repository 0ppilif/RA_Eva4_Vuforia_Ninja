using UnityEngine;

/// <summary>
/// Convierte una carta física (ImageTarget de Vuforia) en un "botón" del mundo real.
///
/// Va en cada ImageTarget de comando (ImageTarget_Correr, ImageTarget_Saltar, ImageTarget_Saludar).
/// Su DefaultObserverEventHandler (con Status Filter = "Tracked") debe llamar:
///   On Target Found () → CartaComandoVuforia.AlDetectarCarta
///   On Target Lost  () → CartaComandoVuforia.AlPerderCarta
///
/// Cada vez que la carta ENTRA en cámara, se ejecuta su acción una vez.
/// Para repetirla: retirar la carta (al menos "tiempoParaRearmar" segundos) y volver a mostrarla.
///
/// Filtros contra detecciones falsas:
///  • Confirmación: la carta debe verse de forma estable durante "tiempoConfirmacion"
///    segundos antes de actuar. Así no se disparan las cartas que aparecen un instante
///    al deslizar las imágenes en un celular o al cruzar la cámara por otra carta.
///  • Rearme: si la carta parpadea (TRACKED → EXTENDED_TRACKED → TRACKED por reflejos o
///    movimiento), no vuelve a disparar hasta que haya estado fuera de cámara un rato.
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
    [Tooltip("Segundos que la carta debe verse sin interrupción antes de ejecutar su acción.")]
    [SerializeField, Min(0f)] private float tiempoConfirmacion = 0.4f;
    [Tooltip("Segundos que la carta debe estar fuera de cámara para poder dispararse otra vez.")]
    [SerializeField, Min(0f)] private float tiempoParaRearmar = 1f;
    [Tooltip("Segundos mínimos entre dos activaciones de esta carta.")]
    [SerializeField, Min(0f)] private float enfriamiento = 2f;

    /// <summary>True mientras Vuforia ve esta carta.</summary>
    public bool CartaVisible { get; private set; }

    private float tiempoUltimaActivacion = float.NegativeInfinity;
    private float tiempoDeteccion;
    private float tiempoPerdida = float.NegativeInfinity;
    private bool pendiente;
    private bool armada = true;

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
        float ahora = Time.unscaledTime;

        // Solo se rearma si estuvo fuera de cámara el tiempo suficiente (no por un parpadeo).
        if (!armada && ahora - tiempoPerdida >= tiempoParaRearmar)
            armada = true;

        CartaVisible = true;
        tiempoDeteccion = ahora;
        pendiente = armada;
    }

    /// <summary>Conectar en DefaultObserverEventHandler → On Target Lost ().</summary>
    public void AlPerderCarta()
    {
        CartaVisible = false;
        pendiente = false;
        tiempoPerdida = Time.unscaledTime;
    }

    private void Update()
    {
        if (!pendiente || !CartaVisible || controlador == null) return;

        float ahora = Time.unscaledTime;
        if (ahora - tiempoDeteccion < tiempoConfirmacion) return;
        if (ahora - tiempoUltimaActivacion < enfriamiento) return;

        // Si la acción no se pudo ejecutar (por ejemplo, la carta NINJA aún no se ve),
        // queda pendiente y se ejecuta en cuanto sea posible mientras esta carta siga a la vista.
        if (controlador.EjecutarAccion(accion, "carta"))
        {
            tiempoUltimaActivacion = ahora;
            pendiente = false;
            armada = false;
        }
    }

    private void OnDisable()
    {
        CartaVisible = false;
        pendiente = false;
    }
}
