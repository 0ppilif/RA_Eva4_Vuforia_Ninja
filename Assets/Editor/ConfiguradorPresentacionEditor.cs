// Herramienta de editor (no se incluye en el APK).
// Auditoría C2 y C7: acabado visual con la paleta de la carta NINJA DOG.
//   1) Texturas del ninja: Ch24_1001_Normal como Normal Map; Glossiness y Specular
//      sin sRGB (son datos, no color). Antes el normal map se leía como color.
//   2) Ícono de la app: Assets/Art/IconoApp.png (recorte de la carta NINJA DOG).
//   3) Botones con los colores de la carta: Correr = rojo, Saltar = turquesa,
//      Saludar = verde; texto blanco en negrita.
//   4) Franja azul marino semitransparente detrás de TxtEstado (legible sobre la cámara).
//   5) Efecto "humo ninja" (ParticleSystem) que se reproduce al aparecer el ninja,
//      asignado a ControladorPersonajeVuforia.efectoAparicion.
// Se ejecuta automáticamente una sola vez y queda en el menú
// "Herramientas RA/Configurar presentación (colores, ícono y efecto)".
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class ConfiguradorPresentacionEditor
{
    const string RutaEscena = "Assets/Scenes/Escena_Vuforia_Ninja.unity";
    const string RutaIcono = "Assets/Art/IconoApp.png";
    const string RutaTexturas = "Assets/Materials/Ch24_1001_";
    const string RutaMaterialParticulas = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat";
    const string ClaveEjecutado = "RA_Eva4.ConfiguradorPresentacion.v1";
    const string Prefijo = "[ConfiguradorPresentacion] ";

    // Paleta tomada de la ilustración de la carta NINJA DOG.
    static readonly Color Rojo = new Color32(0xB5, 0x43, 0x2A, 0xFF);
    static readonly Color Turquesa = new Color32(0x1E, 0x8A, 0x8C, 0xFF);
    static readonly Color Verde = new Color32(0x2F, 0x7A, 0x45, 0xFF);
    static readonly Color AzulMarino = new Color32(0x1F, 0x33, 0x40, 0xC0);

    static readonly (string boton, Color color)[] Botones =
    {
        ("BtnAccion1", Rojo),
        ("BtnAccion2", Turquesa),
        ("BtnAccion3", Verde),
    };

    static ConfiguradorPresentacionEditor()
    {
        if (Application.isBatchMode || EditorPrefs.GetBool(Clave(), false))
            return;
        EditorApplication.delayCall += EjecutarAutomaticamente;
    }

    static string Clave() => ClaveEjecutado + "|" + Application.dataPath;

    static void EjecutarAutomaticamente()
    {
        if (EditorPrefs.GetBool(Clave(), false)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += EjecutarAutomaticamente;
            return;
        }
        if (Configurar())
            EditorPrefs.SetBool(Clave(), true);
    }

    [MenuItem("Herramientas RA/Configurar presentación (colores, ícono y efecto)")]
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
        bool ok = ConfigurarTexturas(informe) & ConfigurarIcono(informe);

        Scene escena = SceneManager.GetSceneByPath(RutaEscena);
        bool abiertaAqui = false;
        if (!escena.IsValid() || !escena.isLoaded)
        {
            escena = EditorSceneManager.OpenScene(RutaEscena, OpenSceneMode.Additive);
            abiertaAqui = true;
        }
        bool teniaCambiosSinGuardar = escena.isDirty;
        GameObject[] raices = escena.GetRootGameObjects();

        Canvas canvas = raices.SelectMany(r => r.GetComponentsInChildren<Canvas>(true)).FirstOrDefault(c => c.isRootCanvas);
        var controlador = raices.SelectMany(r => r.GetComponentsInChildren<ControladorPersonajeVuforia>(true)).FirstOrDefault();
        GameObject targetNinja = raices.FirstOrDefault(g => g.name == "ImageTarget_Ninja");

        if (canvas == null || controlador == null || targetNinja == null)
        {
            informe.AppendLine("ERROR: falta el Canvas, el ControladorPersonajeVuforia o ImageTarget_Ninja en la escena.");
            ok = false;
        }
        else
        {
            ok &= ConfigurarBotones(canvas, informe);
            ok &= ConfigurarFranjaEstado(canvas, informe);
            ok &= ConfigurarEfecto(targetNinja, controlador, informe);
        }

        if (ok)
        {
            EditorSceneManager.MarkSceneDirty(escena);
            if (teniaCambiosSinGuardar)
                informe.AppendLine("AVISO: la escena ya tenía cambios sin guardar; guárdala tú con Ctrl+S.");
            else
            {
                EditorSceneManager.SaveScene(escena);
                informe.AppendLine("OK Escena guardada");
            }
            AssetDatabase.SaveAssets();
            Debug.Log(informe.ToString());
        }
        else
        {
            Debug.LogError(informe.ToString());
        }

        if (abiertaAqui) EditorSceneManager.CloseScene(escena, true);
        return ok;
    }

    // ───────────── Texturas del ninja (C2) ─────────────

    static bool ConfigurarTexturas(StringBuilder informe)
    {
        var normal = AssetImporter.GetAtPath(RutaTexturas + "Normal.png") as TextureImporter;
        var brillo = AssetImporter.GetAtPath(RutaTexturas + "Glossiness.png") as TextureImporter;
        var especular = AssetImporter.GetAtPath(RutaTexturas + "Specular.png") as TextureImporter;
        if (normal == null || brillo == null || especular == null)
        {
            informe.AppendLine("ERROR: no encontré las texturas Ch24_1001_* en Assets/Materials.");
            return false;
        }

        if (normal.textureType != TextureImporterType.NormalMap)
        {
            normal.textureType = TextureImporterType.NormalMap;
            normal.SaveAndReimport();
        }
        foreach (TextureImporter datos in new[] { brillo, especular })
        {
            if (datos.sRGBTexture)
            {
                datos.sRGBTexture = false;
                datos.SaveAndReimport();
            }
        }
        informe.AppendLine("OK Texturas del ninja: Normal como Normal Map · Glossiness y Specular sin sRGB");
        return true;
    }

    // ───────────── Ícono de la app (C7) ─────────────

    static bool ConfigurarIcono(StringBuilder informe)
    {
        var importador = AssetImporter.GetAtPath(RutaIcono) as TextureImporter;
        if (importador == null)
        {
            informe.AppendLine("ERROR: no existe " + RutaIcono);
            return false;
        }
        if (importador.textureType != TextureImporterType.Default || importador.mipmapEnabled ||
            importador.textureCompression != TextureImporterCompression.Uncompressed)
        {
            importador.textureType = TextureImporterType.Default;
            importador.mipmapEnabled = false;
            importador.textureCompression = TextureImporterCompression.Uncompressed;
            importador.SaveAndReimport();
        }

        var icono = AssetDatabase.LoadAssetAtPath<Texture2D>(RutaIcono);
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icono }, IconKind.Any);
        informe.AppendLine("OK Ícono de la app: cara del Ninja Dog (Assets/Art/IconoApp.png)");
        return true;
    }

    // ───────────── Botones (C7) ─────────────

    static bool ConfigurarBotones(Canvas canvas, StringBuilder informe)
    {
        foreach (var (nombre, color) in Botones)
        {
            Button boton = canvas.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == nombre);
            if (boton == null)
            {
                informe.AppendLine("ERROR: no encontré " + nombre + ".");
                return false;
            }

            if (boton.targetGraphic is Image fondo)
            {
                Undo.RecordObject(fondo, "Color del botón");
                fondo.color = color;
            }

            Undo.RecordObject(boton, "Estados del botón");
            ColorBlock colores = boton.colors;
            colores.normalColor = Color.white;
            colores.highlightedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            colores.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
            colores.selectedColor = Color.white;
            colores.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.6f);
            colores.fadeDuration = 0.1f;
            boton.colors = colores;

            TMP_Text texto = boton.GetComponentInChildren<TMP_Text>(true);
            if (texto != null)
            {
                Undo.RecordObject(texto, "Texto del botón");
                texto.color = Color.white;
                texto.fontStyle = FontStyles.Bold;
            }
        }
        informe.AppendLine("OK Botones con la paleta de la carta: Correr rojo · Saltar turquesa · Saludar verde, texto blanco en negrita");
        return true;
    }

    // ───────────── Franja detrás del texto de estado (C7) ─────────────

    static bool ConfigurarFranjaEstado(Canvas canvas, StringBuilder informe)
    {
        Transform txt = canvas.transform.Find("TxtEstado");
        if (txt == null)
        {
            informe.AppendLine("ERROR: no encontré TxtEstado como hijo directo del Canvas.");
            return false;
        }

        Transform existente = canvas.transform.Find("FranjaEstado");
        GameObject franja = existente != null ? existente.gameObject : null;
        if (franja == null)
        {
            franja = new GameObject("FranjaEstado", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            Undo.RegisterCreatedObjectUndo(franja, "Crear FranjaEstado");
            franja.layer = canvas.gameObject.layer;
            franja.transform.SetParent(canvas.transform, false);
        }

        var rt = (RectTransform)franja.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -30f);
        rt.sizeDelta = new Vector2(1700f, 140f);
        rt.localScale = Vector3.one;
        rt.SetSiblingIndex(txt.GetSiblingIndex());   // queda justo detrás del texto

        var imagen = franja.GetComponent<Image>();
        imagen.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        imagen.type = Image.Type.Sliced;
        imagen.color = AzulMarino;
        imagen.raycastTarget = false;

        informe.AppendLine("OK Franja azul marino detrás de TxtEstado (texto legible sobre la cámara)");
        return true;
    }

    // ───────────── Efecto de aparición (C7) ─────────────

    static bool ConfigurarEfecto(GameObject targetNinja, ControladorPersonajeVuforia controlador, StringBuilder informe)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(RutaMaterialParticulas);
        if (material == null)
        {
            informe.AppendLine("ERROR: no encontré el material de partículas de URP.");
            return false;
        }

        Transform existente = targetNinja.transform.Find("EfectoHumoNinja");
        GameObject efecto = existente != null ? existente.gameObject : null;
        if (efecto == null)
        {
            efecto = new GameObject("EfectoHumoNinja", typeof(ParticleSystem));
            Undo.RegisterCreatedObjectUndo(efecto, "Crear EfectoHumoNinja");
            efecto.transform.SetParent(targetNinja.transform, false);
        }
        efecto.transform.localPosition = new Vector3(0f, 0.03f, 0f);
        efecto.transform.localRotation = Quaternion.identity;
        efecto.transform.localScale = Vector3.one;

        var ps = efecto.GetComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 1f;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.04f, 0.15f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.04f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.95f, 0.95f, 0.95f, 0.9f), new Color(0.85f, 0.62f, 0.35f, 0.9f));
        main.gravityModifier = -0.02f;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 80;

        var emision = ps.emission;
        emision.rateOverTime = 0f;
        emision.SetBursts(new[] { new ParticleSystem.Burst(0f, 45) });

        var forma = ps.shape;
        forma.enabled = true;
        forma.shapeType = ParticleSystemShapeType.Sphere;
        forma.radius = 0.03f;

        var tamano = ps.sizeOverLifetime;
        tamano.enabled = true;
        tamano.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.6f));

        var color = ps.colorOverLifetime;
        color.enabled = true;
        var degradado = new Gradient();
        degradado.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.15f), new GradientAlphaKey(0f, 1f) });
        color.color = degradado;

        var render = efecto.GetComponent<ParticleSystemRenderer>();
        render.sharedMaterial = material;
        render.renderMode = ParticleSystemRenderMode.Billboard;

        var so = new SerializedObject(controlador);
        so.FindProperty("efectoAparicion").objectReferenceValue = ps;
        so.ApplyModifiedProperties();

        informe.AppendLine("OK Efecto de humo ninja al aparecer el personaje (asignado a Efecto Aparicion)");
        return true;
    }
}
