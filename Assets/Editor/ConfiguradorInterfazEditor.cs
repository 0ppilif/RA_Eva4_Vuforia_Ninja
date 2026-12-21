// Herramienta de editor (no se incluye en el APK).
// Corrige y completa la Fase 4 (interfaz y eventos) de la escena:
//   1) Un solo EventSystem, con InputSystemUIInputModule (New Input System).
//   2) BtnAccion1/2/3 directamente bajo el Canvas, anclados abajo al centro,
//      320 x 120, con el texto "Correr", "Saltar" y "Saludar".
//      Se elimina el botón suelto "Button" que se creó de más.
//   3) On Click () de cada botón → ControladorPersonajeVuforia.EjecutarAccion1/2/3.
//   4) TxtEstado anclado arriba al centro.
//   5) ImageTarget_Ninja: un solo DefaultObserverEventHandler, filtro
//      "Tracked or Extended Tracked", found → AlDetectarNinja, lost → AlPerderNinja.
//   6) Cartas de comando: un solo handler con filtro "Tracked",
//      CartaComandoVuforia con su acción, found → AlDetectarCarta, lost → AlPerderCarta.
// Se ejecuta automáticamente una sola vez y queda en el menú
// "Herramientas RA/Configurar interfaz y eventos" para repetirla.
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Filtro = DefaultObserverEventHandler.TrackingStatusFilter;

[InitializeOnLoad]
public static class ConfiguradorInterfazEditor
{
    const string RutaEscena = "Assets/Scenes/Escena_Vuforia_Ninja.unity";
    const string ClaveEjecutado = "RA_Eva4.ConfiguradorInterfaz.v1";
    const string Prefijo = "[ConfiguradorInterfaz] ";

    static readonly (string nombre, string texto, float x)[] Botones =
    {
        ("BtnAccion1", "Correr", -380f),
        ("BtnAccion2", "Saltar", 0f),
        ("BtnAccion3", "Saludar", 380f),
    };

    static readonly (string target, AccionPersonaje accion)[] Cartas =
    {
        ("ImageTarget_Correr", AccionPersonaje.Correr),
        ("ImageTarget_Saltar", AccionPersonaje.Saltar),
        ("ImageTarget_Saludar", AccionPersonaje.Saludar),
    };

    static ConfiguradorInterfazEditor()
    {
        if (Application.isBatchMode || EditorPrefs.GetBool(Clave(), false))
            return;
        EditorApplication.delayCall += EjecutarAutomaticamente;
    }

    static string Clave() => ClaveEjecutado + "|" + Application.dataPath;

    static void EjecutarAutomaticamente()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += EjecutarAutomaticamente;
            return;
        }
        if (Configurar())
            EditorPrefs.SetBool(Clave(), true);
    }

    [MenuItem("Herramientas RA/Configurar interfaz y eventos")]
    static void EjecutarDesdeMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning(Prefijo + "Sal del modo Play antes de ejecutar la configuración.");
            return;
        }
        if (Configurar())
            EditorPrefs.SetBool(Clave(), true);
    }

    static bool Configurar()
    {
        var informe = new StringBuilder(Prefijo + "Resultado:\n");

        Scene escena = SceneManager.GetSceneByPath(RutaEscena);
        bool abiertaAqui = false;
        if (!escena.IsValid() || !escena.isLoaded)
        {
            escena = EditorSceneManager.OpenScene(RutaEscena, OpenSceneMode.Additive);
            abiertaAqui = true;
        }
        bool teniaCambiosSinGuardar = escena.isDirty;

        bool ok = true;
        GameObject[] raices = escena.GetRootGameObjects();

        var controlador = Buscar<ControladorPersonajeVuforia>(raices).FirstOrDefault();
        Canvas canvas = Buscar<Canvas>(raices).FirstOrDefault(c => c.isRootCanvas);
        if (controlador == null) { informe.AppendLine("ERROR: falta ControladorPersonajeVuforia en el Ninja."); ok = false; }
        if (canvas == null) { informe.AppendLine("ERROR: no hay Canvas en la escena."); ok = false; }

        if (ok)
        {
            ok &= ConfigurarEventSystem(raices, canvas, informe);
            ok &= ConfigurarBotones(canvas, controlador, informe);
            ok &= ConfigurarTextoEstado(canvas, controlador, informe);
            ok &= ConfigurarTargetNinja(raices, controlador, informe);
            foreach (var (target, accion) in Cartas)
                ok &= ConfigurarCarta(raices, target, accion, controlador, informe);
        }

        if (ok)
        {
            EditorSceneManager.MarkSceneDirty(escena);
            if (teniaCambiosSinGuardar)
            {
                informe.AppendLine("AVISO: la escena ya tenía cambios sin guardar; guárdala tú con Ctrl+S.");
            }
            else
            {
                EditorSceneManager.SaveScene(escena);
                informe.AppendLine("OK Escena guardada");
            }
            Debug.Log(informe.ToString());
        }
        else
        {
            Debug.LogError(informe.ToString());
        }

        if (abiertaAqui) EditorSceneManager.CloseScene(escena, true);
        return ok;
    }

    // ───────────── EventSystem ─────────────

    static bool ConfigurarEventSystem(GameObject[] raices, Canvas canvas, StringBuilder informe)
    {
        List<EventSystem> sistemas = Buscar<EventSystem>(raices).ToList();
        EventSystem principal = sistemas.FirstOrDefault(s => s.gameObject.name == "EventSystem" && s.gameObject != canvas.gameObject)
                                ?? sistemas.FirstOrDefault(s => s.gameObject != canvas.gameObject);

        if (principal == null)
        {
            var go = new GameObject("EventSystem");
            Undo.RegisterCreatedObjectUndo(go, "Crear EventSystem");
            SceneManager.MoveGameObjectToScene(go, canvas.gameObject.scene);
            principal = go.AddComponent<EventSystem>();
        }

        int quitados = 0;
        foreach (EventSystem sobrante in sistemas.Where(s => s != principal))
        {
            // El módulo de entrada exige un EventSystem: se borra primero.
            foreach (BaseInputModule modulo in sobrante.GetComponents<BaseInputModule>())
                Undo.DestroyObjectImmediate(modulo);
            Undo.DestroyObjectImmediate(sobrante);
            quitados++;
        }

        foreach (BaseInputModule modulo in principal.GetComponents<BaseInputModule>())
            if (!(modulo is InputSystemUIInputModule))
                Undo.DestroyObjectImmediate(modulo);
        if (principal.GetComponent<InputSystemUIInputModule>() == null)
            Undo.AddComponent<InputSystemUIInputModule>(principal.gameObject);

        informe.AppendLine("OK EventSystem: uno solo, con InputSystemUIInputModule" +
                           (quitados > 0 ? $" (se quitó el EventSystem duplicado del Canvas)" : ""));
        return true;
    }

    // ───────────── Botones ─────────────

    static bool ConfigurarBotones(Canvas canvas, ControladorPersonajeVuforia controlador, StringBuilder informe)
    {
        var acciones = new UnityAction[] { controlador.EjecutarAccion1, controlador.EjecutarAccion2, controlador.EjecutarAccion3 };
        var botones = new Button[Botones.Length];

        for (int i = 0; i < Botones.Length; i++)
        {
            var (nombre, texto, x) = Botones[i];
            Transform t = BuscarHijo(canvas.transform, nombre);
            Button boton = t != null ? t.GetComponent<Button>() : null;
            if (boton == null)
            {
                informe.AppendLine("ERROR: no encontré el botón " + nombre + " dentro del Canvas.");
                return false;
            }
            botones[i] = boton;

            var rt = (RectTransform)boton.transform;
            if (rt.parent != canvas.transform)
                Undo.SetTransformParent(rt, canvas.transform, false, "Mover botón al Canvas");
            Undo.RecordObject(rt, "Posicionar botón");
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, 120f);
            rt.sizeDelta = new Vector2(320f, 120f);
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;

            TMP_Text etiqueta = boton.GetComponentInChildren<TMP_Text>(true);
            if (etiqueta != null)
            {
                Undo.RecordObject(etiqueta, "Texto del botón");
                etiqueta.text = texto;
                etiqueta.fontSize = 44;
                etiqueta.alignment = TextAlignmentOptions.Center;
                etiqueta.raycastTarget = false;
                Undo.RecordObject(etiqueta.gameObject, "Nombre del texto");
                etiqueta.gameObject.name = "Texto";
            }

            Undo.RecordObject(boton, "On Click del botón");
            while (boton.onClick.GetPersistentEventCount() > 0)
                UnityEventTools.RemovePersistentListener(boton.onClick, 0);
            UnityEventTools.AddPersistentListener(boton.onClick, acciones[i]);
            EditorUtility.SetDirty(boton);
        }

        // Orden en la jerarquía: TxtEstado y luego los 3 botones.
        for (int i = 0; i < botones.Length; i++)
            botones[i].transform.SetAsLastSibling();

        // Botón suelto creado de más (texto "Button", sin acciones): se elimina.
        int eliminados = 0;
        foreach (Button sobrante in canvas.GetComponentsInChildren<Button>(true).Where(b => !botones.Contains(b)).ToList())
        {
            bool sinAcciones = sobrante.onClick.GetPersistentEventCount() == 0;
            bool soloTexto = sobrante.GetComponentsInChildren<Transform>(true).All(h => h == sobrante.transform || h.GetComponent<TMP_Text>() != null || h.GetComponent<Text>() != null);
            if (sinAcciones && soloTexto)
            {
                Undo.DestroyObjectImmediate(sobrante.gameObject);
                eliminados++;
            }
            else
            {
                informe.AppendLine("AVISO: hay otro botón '" + sobrante.name + "' en el Canvas; revísalo.");
            }
        }

        // Los campos del controlador apuntan a estos botones.
        var so = new SerializedObject(controlador);
        so.FindProperty("btnAccion1").objectReferenceValue = botones[0];
        so.FindProperty("btnAccion2").objectReferenceValue = botones[1];
        so.FindProperty("btnAccion3").objectReferenceValue = botones[2];
        so.ApplyModifiedProperties();

        informe.AppendLine("OK Botones: Correr / Saltar / Saludar abajo al centro (320 x 120), On Click → EjecutarAccion1/2/3" +
                           (eliminados > 0 ? $" · se eliminó {eliminados} botón 'Button' sobrante" : ""));
        return true;
    }

    // ───────────── Texto de estado ─────────────

    static bool ConfigurarTextoEstado(Canvas canvas, ControladorPersonajeVuforia controlador, StringBuilder informe)
    {
        Transform t = BuscarHijo(canvas.transform, "TxtEstado");
        TMP_Text texto = t != null ? t.GetComponent<TMP_Text>() : null;
        if (texto == null)
        {
            informe.AppendLine("ERROR: no encontré TxtEstado (Text - TextMeshPro) dentro del Canvas.");
            return false;
        }

        var rt = (RectTransform)texto.transform;
        if (rt.parent != canvas.transform)
            Undo.SetTransformParent(rt, canvas.transform, false, "Mover TxtEstado al Canvas");
        Undo.RecordObject(rt, "Posicionar TxtEstado");
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -40f);
        rt.sizeDelta = new Vector2(1600f, 120f);
        rt.localScale = Vector3.one;
        rt.SetAsFirstSibling();

        Undo.RecordObject(texto, "Formato TxtEstado");
        texto.text = "Apunta la cámara a la carta NINJA DOG";
        texto.fontSize = 48;
        texto.fontStyle = FontStyles.Bold;
        texto.alignment = TextAlignmentOptions.Center;
        texto.color = Color.white;
        texto.raycastTarget = false;

        var so = new SerializedObject(controlador);
        so.FindProperty("txtEstado").objectReferenceValue = texto;
        so.ApplyModifiedProperties();

        informe.AppendLine("OK TxtEstado: arriba al centro, 48 pt, no bloquea toques");
        return true;
    }

    // ───────────── Vuforia ─────────────

    static bool ConfigurarTargetNinja(GameObject[] raices, ControladorPersonajeVuforia controlador, StringBuilder informe)
    {
        GameObject target = raices.FirstOrDefault(g => g.name == "ImageTarget_Ninja");
        if (target == null)
        {
            informe.AppendLine("ERROR: no encontré ImageTarget_Ninja.");
            return false;
        }

        int duplicados;
        DefaultObserverEventHandler manejador = UnManejador(target, out duplicados);
        Undo.RecordObject(manejador, "Eventos ImageTarget_Ninja");
        manejador.StatusFilter = Filtro.Tracked_ExtendedTracked;
        Reemplazar(manejador.OnTargetFound, controlador.AlDetectarNinja);
        Reemplazar(manejador.OnTargetLost, controlador.AlPerderNinja);
        EditorUtility.SetDirty(manejador);

        informe.AppendLine("OK ImageTarget_Ninja: Tracked or Extended Tracked · found → AlDetectarNinja · lost → AlPerderNinja" +
                           (duplicados > 0 ? $" · se quitó {duplicados} Default Observer Event Handler duplicado (disparaba Correr, Saltar y Saludar al detectar la carta)" : ""));
        return true;
    }

    static bool ConfigurarCarta(GameObject[] raices, string nombre, AccionPersonaje accion, ControladorPersonajeVuforia controlador, StringBuilder informe)
    {
        GameObject target = raices.FirstOrDefault(g => g.name == nombre);
        if (target == null)
        {
            informe.AppendLine("ERROR: no encontré " + nombre + ".");
            return false;
        }

        var carta = target.GetComponent<CartaComandoVuforia>();
        if (carta == null)
            carta = Undo.AddComponent<CartaComandoVuforia>(target);
        var so = new SerializedObject(carta);
        so.FindProperty("controlador").objectReferenceValue = controlador;
        so.FindProperty("accion").enumValueIndex = (int)accion;
        so.ApplyModifiedProperties();

        int duplicados;
        DefaultObserverEventHandler manejador = UnManejador(target, out duplicados);
        Undo.RecordObject(manejador, "Eventos " + nombre);
        manejador.StatusFilter = Filtro.Tracked;
        Reemplazar(manejador.OnTargetFound, carta.AlDetectarCarta);
        Reemplazar(manejador.OnTargetLost, carta.AlPerderCarta);
        EditorUtility.SetDirty(manejador);

        informe.AppendLine($"OK {nombre}: Tracked · acción {accion} · found → AlDetectarCarta · lost → AlPerderCarta" +
                           (duplicados > 0 ? $" · se quitó {duplicados} handler duplicado" : ""));
        return true;
    }

    // ───────────── Auxiliares ─────────────

    static DefaultObserverEventHandler UnManejador(GameObject target, out int duplicados)
    {
        DefaultObserverEventHandler[] todos = target.GetComponents<DefaultObserverEventHandler>();
        duplicados = 0;
        if (todos.Length == 0)
            return Undo.AddComponent<DefaultObserverEventHandler>(target);

        // Se conserva el que ya tiene eventos conectados (o el primero).
        DefaultObserverEventHandler elegido = todos.FirstOrDefault(h => h.OnTargetFound.GetPersistentEventCount() > 0) ?? todos[0];
        foreach (DefaultObserverEventHandler sobrante in todos.Where(h => h != elegido))
        {
            Undo.DestroyObjectImmediate(sobrante);
            duplicados++;
        }
        return elegido;
    }

    static void Reemplazar(UnityEvent evento, UnityAction metodo)
    {
        while (evento.GetPersistentEventCount() > 0)
            UnityEventTools.RemovePersistentListener(evento, 0);
        UnityEventTools.AddPersistentListener(evento, metodo);
    }

    static IEnumerable<T> Buscar<T>(GameObject[] raices) where T : Component =>
        raices.SelectMany(r => r.GetComponentsInChildren<T>(true));

    static Transform BuscarHijo(Transform padre, string nombre)
    {
        foreach (Transform hijo in padre.GetComponentsInChildren<Transform>(true))
            if (hijo != padre && hijo.name == nombre)
                return hijo;
        return null;
    }
}
