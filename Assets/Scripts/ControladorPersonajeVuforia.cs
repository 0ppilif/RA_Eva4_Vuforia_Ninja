using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Las acciones que el usuario puede pedirle al personaje.
/// La usan tanto los botones UI como las cartas de comando.
/// </summary>
public enum AccionPersonaje
{
    Correr,
    Saltar,
    Saludar
}

/// <summary>
/// Controla el modelo 3D que aparece sobre la carta NINJA DOG.
///
/// Flujo:
///  1. Vuforia (DefaultObserverEventHandler del ImageTarget_Ninja) llama a
///     AlDetectarNinja() / AlPerderNinja() cuando la carta aparece o se pierde.
///  2. Los botones BtnAccion1 / 2 / 3 llaman a EjecutarAccion1() / 2() / 3().
///  3. Las cartas de comando (CartaComandoVuforia) llaman a EjecutarAccion(...).
///  4. Cada acción dispara un Trigger del Animator ("Correr", "Saltar" o "Saludar");
///     el Animator vuelve solo al estado "Idle", así que las acciones se pueden
///     repetir sin bloquear la escena.
///
/// Va en el GameObject raíz del modelo 3D (hijo del ImageTarget_Ninja).
/// </summary>
[DisallowMultipleComponent]
public class ControladorPersonajeVuforia : MonoBehaviour
{
    // Nombres EXACTOS que deben existir en el Animator Controller (AC_Ninja).
    private const string EstadoIdle = "Idle";
    private const string ParamCorrer = "Correr";
    private const string ParamSaltar = "Saltar";
    private const string ParamSaludar = "Saludar";

    private static readonly int HashIdle = Animator.StringToHash(EstadoIdle);
    private static readonly int HashCorrer = Animator.StringToHash(ParamCorrer);
    private static readonly int HashSaltar = Animator.StringToHash(ParamSaltar);
    private static readonly int HashSaludar = Animator.StringToHash(ParamSaludar);

    [Header("Obligatorio")]
    [Tooltip("Animator del modelo 3D, con el Animator Controller AC_Ninja asignado.")]
    [SerializeField] private Animator animator;

    [Header("Interfaz (Canvas)")]
    [Tooltip("Botón de la acción 1 (Correr). Solo se usa para activarlo/desactivarlo.")]
    [SerializeField] private Button btnAccion1;
    [Tooltip("Botón de la acción 2 (Saltar). Solo se usa para activarlo/desactivarlo.")]
    [SerializeField] private Button btnAccion2;
    [Tooltip("Botón de la acción 3 (Saludar). Solo se usa para activarlo/desactivarlo.")]
    [SerializeField] private Button btnAccion3;
    [Tooltip("Texto de estado en pantalla (TextMeshPro).")]
    [SerializeField] private TMP_Text txtEstado;

    [Header("Efectos (opcional: pueden quedar vacíos)")]
    [SerializeField] private ParticleSystem efectoAparicion;
    [SerializeField] private AudioSource fuenteAudio;
    [SerializeField] private AudioClip sonidoAparicion;
    [SerializeField] private AudioClip sonidoCorrer;
    [SerializeField] private AudioClip sonidoSaltar;
    [SerializeField] private AudioClip sonidoSaludar;

    [Header("Ajustes")]
    [Tooltip("Segundos mínimos entre dos acciones (evita dobles toques accidentales).")]
    [SerializeField, Min(0f)] private float tiempoMinimoEntreAcciones = 0.25f;
    [Tooltip("Si está activo, las acciones solo funcionan mientras la carta NINJA DOG está detectada.")]
    [SerializeField] private bool exigirNinjaVisible = true;

    /// <summary>True mientras Vuforia está siguiendo la carta principal.</summary>
    public bool NinjaVisible { get; private set; }

    private float tiempoUltimaAccion = float.NegativeInfinity;

    // Se ejecuta al añadir el componente en el Editor: autocompleta el Animator.
    private void Reset()
    {
        animator = GetComponentInChildren<Animator>();
    }

    private void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (animator == null)
        {
            Debug.LogError($"[{name}] ControladorPersonajeVuforia: falta asignar el Animator del modelo.", this);
            return;
        }

        // El personaje debe quedarse sobre la carta: el movimiento lo dan las animaciones "In Place".
        animator.applyRootMotion = false;
    }

    private void Start()
    {
        ValidarAnimator();
        NinjaVisible = false;
        ActualizarBotones();
        MostrarEstado("Apunta la cámara a la carta NINJA DOG");
    }

#if ENABLE_INPUT_SYSTEM && UNITY_EDITOR
    // Atajos SOLO para probar en el Editor sin celular: 1 = Correr, 2 = Saltar, 3 = Saludar.
    private void Update()
    {
        Keyboard teclado = Keyboard.current;
        if (teclado == null) return;
        if (teclado.digit1Key.wasPressedThisFrame) EjecutarAccion(AccionPersonaje.Correr, "teclado");
        if (teclado.digit2Key.wasPressedThisFrame) EjecutarAccion(AccionPersonaje.Saltar, "teclado");
        if (teclado.digit3Key.wasPressedThisFrame) EjecutarAccion(AccionPersonaje.Saludar, "teclado");
    }
#endif

    // ───────────── Eventos de Vuforia (ImageTarget_Ninja → On Target Found / Lost) ─────────────

    /// <summary>Conectar en DefaultObserverEventHandler → On Target Found () del ImageTarget_Ninja.</summary>
    public void AlDetectarNinja()
    {
        // Si ya estaba visible (aviso repetido de Vuforia), no se corta la animación en curso.
        if (NinjaVisible) return;

        NinjaVisible = true;
        VolverAIdle();
        ActualizarBotones();

        if (efectoAparicion != null) efectoAparicion.Play();
        ReproducirSonido(sonidoAparicion);
        MostrarEstado("¡Ninja Dog listo! Usa los botones o las cartas de acción");
    }

    /// <summary>Conectar en DefaultObserverEventHandler → On Target Lost () del ImageTarget_Ninja.</summary>
    public void AlPerderNinja()
    {
        if (!NinjaVisible) return;

        NinjaVisible = false;
        VolverAIdle();
        ActualizarBotones();
        MostrarEstado("Carta perdida. Vuelve a enfocar la carta NINJA DOG");
    }

    // ───────────── Botones UI (On Click ()) ─────────────

    /// <summary>Conectar en BtnAccion1 → On Click ().</summary>
    public void EjecutarAccion1() => EjecutarAccion(AccionPersonaje.Correr, "botón");

    /// <summary>Conectar en BtnAccion2 → On Click ().</summary>
    public void EjecutarAccion2() => EjecutarAccion(AccionPersonaje.Saltar, "botón");

    /// <summary>Conectar en BtnAccion3 → On Click ().</summary>
    public void EjecutarAccion3() => EjecutarAccion(AccionPersonaje.Saludar, "botón");

    // ───────────── Lógica común (botones, cartas y teclado pasan por aquí) ─────────────

    /// <summary>
    /// Ejecuta una acción si el personaje está disponible.
    /// Devuelve true si la acción se lanzó.
    /// </summary>
    public bool EjecutarAccion(AccionPersonaje accion, string origen)
    {
        if (animator == null) return false;

        if (exigirNinjaVisible && !NinjaVisible)
        {
            MostrarEstado("Primero muestra la carta NINJA DOG");
            return false;
        }

        if (Time.unscaledTime - tiempoUltimaAccion < tiempoMinimoEntreAcciones)
            return false;

        tiempoUltimaAccion = Time.unscaledTime;

        // Se limpian los triggers anteriores para que ninguno quede "pendiente" y se dispare después solo.
        LimpiarTriggers();

        switch (accion)
        {
            case AccionPersonaje.Correr:
                animator.SetTrigger(HashCorrer);
                ReproducirSonido(sonidoCorrer);
                break;
            case AccionPersonaje.Saltar:
                animator.SetTrigger(HashSaltar);
                ReproducirSonido(sonidoSaltar);
                break;
            case AccionPersonaje.Saludar:
                animator.SetTrigger(HashSaludar);
                ReproducirSonido(sonidoSaludar);
                break;
        }

        MostrarEstado($"{NombreAccion(accion)} (desde {origen})");
        return true;
    }

    /// <summary>Escribe un mensaje en el texto de estado (si existe).</summary>
    public void MostrarEstado(string mensaje)
    {
        if (txtEstado != null) txtEstado.text = mensaje;
    }

    private static string NombreAccion(AccionPersonaje accion) => accion switch
    {
        AccionPersonaje.Correr => "¡CORRER!",
        AccionPersonaje.Saltar => "¡SALTAR!",
        AccionPersonaje.Saludar => "¡SALUDAR!",
        _ => accion.ToString()
    };

    // ───────────── Auxiliares ─────────────

    private void VolverAIdle()
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;
        LimpiarTriggers();
        animator.Play(HashIdle, 0, 0f);
    }

    private void LimpiarTriggers()
    {
        animator.ResetTrigger(HashCorrer);
        animator.ResetTrigger(HashSaltar);
        animator.ResetTrigger(HashSaludar);
    }

    private void ActualizarBotones()
    {
        bool activos = NinjaVisible || !exigirNinjaVisible;
        if (btnAccion1 != null) btnAccion1.interactable = activos;
        if (btnAccion2 != null) btnAccion2.interactable = activos;
        if (btnAccion3 != null) btnAccion3.interactable = activos;
    }

    private void ReproducirSonido(AudioClip clip)
    {
        if (fuenteAudio != null && clip != null) fuenteAudio.PlayOneShot(clip);
    }

    /// <summary>Avisa en consola si el Animator Controller no tiene los nombres esperados.</summary>
    private void ValidarAnimator()
    {
        if (animator == null) return;

        if (animator.runtimeAnimatorController == null)
        {
            Debug.LogError($"[{name}] El Animator no tiene Animator Controller asignado (debe ser AC_Ninja).", this);
            return;
        }

        bool tieneCorrer = false, tieneSaltar = false, tieneSaludar = false;
        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            if (p.type != AnimatorControllerParameterType.Trigger) continue;
            if (p.nameHash == HashCorrer) tieneCorrer = true;
            if (p.nameHash == HashSaltar) tieneSaltar = true;
            if (p.nameHash == HashSaludar) tieneSaludar = true;
        }

        if (!tieneCorrer)
            Debug.LogError($"[{name}] Falta el parámetro Trigger \"{ParamCorrer}\" en el Animator Controller.", this);
        if (!tieneSaltar)
            Debug.LogError($"[{name}] Falta el parámetro Trigger \"{ParamSaltar}\" en el Animator Controller.", this);
        if (!tieneSaludar)
            Debug.LogError($"[{name}] Falta el parámetro Trigger \"{ParamSaludar}\" en el Animator Controller.", this);
    }
}
