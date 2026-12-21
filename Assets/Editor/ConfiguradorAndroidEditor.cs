// Herramienta de editor (no se incluye en el APK).
// Fase 5: deja los ajustes de Android como los exige Vuforia Engine 11.4 y genera el APK.
//   • Minimum API Level 29 (Android 10): Vuforia 11.4 cancela el build con una API menor.
//   • Orientación Landscape Left (la interfaz está diseñada a 1920 × 1080).
//   • Application Entry Point: Activity · IL2CPP · ARM64 · solo OpenGLES3 · Target API automático.
//   • Lista de escenas del build: solo Escena_Vuforia_Ninja.
//   • Compila Builds/NinjaDogRA.apk (se instala con adb o desde el menú de Unity).
// Se ejecuta automáticamente una sola vez; queda en el menú "Herramientas RA".
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

[InitializeOnLoad]
public static class ConfiguradorAndroidEditor
{
    const string RutaEscena = "Assets/Scenes/Escena_Vuforia_Ninja.unity";
    const string RutaApk = "Builds/NinjaDogRA.apk";
    const string ClaveEjecutado = "RA_Eva4.ConfiguradorAndroid.v1";
    const string Prefijo = "[ConfiguradorAndroid] ";

    static ConfiguradorAndroidEditor()
    {
        if (Application.isBatchMode || EditorPrefs.GetBool(Clave(), false))
            return;
        EditorApplication.delayCall += EjecutarAutomaticamente;
    }

    static string Clave() => ClaveEjecutado + "|" + Application.dataPath;

    static void EjecutarAutomaticamente()
    {
        if (EditorPrefs.GetBool(Clave(), false)) return;   // ya se compiló desde el menú
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += EjecutarAutomaticamente;
            return;
        }
        // Se marca antes de compilar: si el build falla no se repite solo en cada recarga.
        EditorPrefs.SetBool(Clave(), true);
        if (ConfigurarAjustes())
            Compilar(false);
    }

    [MenuItem("Herramientas RA/Configurar ajustes de Android")]
    static void MenuAjustes() => ConfigurarAjustes();

    [MenuItem("Herramientas RA/Compilar APK e instalar en el celular")]
    static void MenuCompilar()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning(Prefijo + "Sal del modo Play antes de compilar.");
            return;
        }
        EditorPrefs.SetBool(Clave(), true);
        if (ConfigurarAjustes())
            Compilar(true);
    }

    static bool ConfigurarAjustes()
    {
        var informe = new StringBuilder(Prefijo + "Ajustes de Android:\n");

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            informe.AppendLine("Cambiando la plataforma activa a Android…");
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Debug.LogError(informe + "ERROR: no se pudo cambiar a Android. ¿Está instalado Android Build Support?");
                return false;
            }
        }

        PlayerSettings.companyName = string.IsNullOrWhiteSpace(PlayerSettings.companyName) || PlayerSettings.companyName == "DefaultCompany"
            ? "INACAP" : PlayerSettings.companyName;
        PlayerSettings.productName = "Ninja Dog RA";
        if (string.IsNullOrWhiteSpace(PlayerSettings.bundleVersion) || PlayerSettings.bundleVersion.StartsWith("0."))
            PlayerSettings.bundleVersion = "1.0";

        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "cl.inacap.ra.eva4.vuforia");
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });

        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

        EditorUserBuildSettings.buildAppBundle = false;     // APK, no AAB
        EditorUserBuildSettings.development = false;

        if (!File.Exists(RutaEscena))
        {
            Debug.LogError(informe + "ERROR: no existe " + RutaEscena);
            return false;
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(RutaEscena, true) };

        AssetDatabase.SaveAssets();

        informe.AppendLine("OK Minimum API Level 29 (Android 10) · Target API automático");
        informe.AppendLine("OK IL2CPP · ARM64 · solo OpenGLES3 · Application Entry Point: Activity");
        informe.AppendLine("OK Orientación Landscape Left (giro solo entre horizontales)");
        informe.AppendLine($"OK {PlayerSettings.companyName} · {PlayerSettings.productName} · versión {PlayerSettings.bundleVersion}");
        informe.AppendLine("OK Escenas del build: solo Escena_Vuforia_Ninja");
        Debug.Log(informe.ToString());
        return true;
    }

    static void Compilar(bool instalar)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(RutaApk));

        var opciones = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = RutaApk,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = instalar ? BuildOptions.AutoRunPlayer : BuildOptions.None,
        };

        Debug.Log(Prefijo + "Compilando " + RutaApk + "… (la primera vez con IL2CPP tarda 15–30 min)");
        BuildReport reporte = BuildPipeline.BuildPlayer(opciones);
        BuildSummary resumen = reporte.summary;

        var texto = new StringBuilder();
        texto.AppendLine($"Resultado: {resumen.result}");
        texto.AppendLine($"Duración: {resumen.totalTime:hh\\:mm\\:ss}");
        texto.AppendLine($"Tamaño: {resumen.totalSize / (1024f * 1024f):0.0} MB");
        texto.AppendLine($"Errores: {resumen.totalErrors} · Advertencias: {resumen.totalWarnings}");
        foreach (var paso in reporte.steps)
            foreach (var m in paso.messages.Where(m => m.type == LogType.Error || m.type == LogType.Exception))
                texto.AppendLine("ERROR: " + m.content);

        File.WriteAllText("Builds/resultado_build.txt", texto.ToString());

        if (resumen.result == BuildResult.Succeeded)
            Debug.Log(Prefijo + "APK generado en " + RutaApk + (instalar ? " e instalado en el celular." : ".") + "\n" + texto);
        else
            Debug.LogError(Prefijo + "El build falló.\n" + texto);
    }
}
