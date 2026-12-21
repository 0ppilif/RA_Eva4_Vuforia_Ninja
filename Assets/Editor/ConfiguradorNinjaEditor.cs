// Herramienta de editor (no se incluye en el APK).
// Completa la Parte 3B del proyecto:
//   1) Ninja.fbx: rig Humanoid con su propio avatar, sin clips de animación
//      (es el personaje en T-pose; las animaciones viven en Assets/Animations).
//   2) Idle/Correr/Saltar/Saludar.fbx: rig Humanoid copiando el avatar del ninja,
//      clip renombrado, Loop Time en Idle y Correr, y Bake Into Pose
//      (rotación, Y y XZ) para que el personaje no se desplace fuera de la carta
//      y el salto conserve su altura.
//   3) Escena: Ninja dentro de ImageTarget_Ninja en posición 0, rotación Y 180,
//      escala 0.05, Apply Root Motion desactivado, Culling Mode Always Animate,
//      y se elimina el cubo de prueba.
// Se ejecuta automáticamente una sola vez al compilar y queda disponible en
// el menú "Herramientas RA/Configurar ninja y animaciones" para repetirla.
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class ConfiguradorNinjaEditor
{
    const string RutaModelo = "Assets/Models/Ninja.fbx";
    const string CarpetaAnimaciones = "Assets/Animations/";
    const string RutaEscena = "Assets/Scenes/Escena_Vuforia_Ninja.unity";
    const string NombreTarget = "ImageTarget_Ninja";
    const string NombreModelo = "Ninja";
    const string NombreCubo = "Cube";
    const string ClaveEjecutado = "RA_Eva4.ConfiguradorNinja.v2";
    const string Prefijo = "[ConfiguradorNinja] ";

    // avatarPropio: Correr.fbx se descargó con el esqueleto por defecto de Mixamo
    // (antes de elegir al Ninja). Copiarle el avatar del ninja produce
    // "Copied Avatar Rig Configuration mis-match", así que se le genera su propio
    // avatar humanoide; el retargeting Humanoid traspasa igual el movimiento al ninja.
    static readonly (string nombre, bool enBucle, bool avatarPropio)[] Clips =
    {
        ("Idle", true, false),
        ("Correr", true, true),
        ("Saltar", false, false),
        ("Saludar", false, false),
    };

    static ConfiguradorNinjaEditor()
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

    [MenuItem("Herramientas RA/Configurar ninja y animaciones")]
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

        Avatar avatar = ConfigurarModelo(informe);
        if (avatar == null)
        {
            Debug.LogError(informe.ToString());
            return false;
        }

        bool animacionesOk = true;
        foreach (var (nombre, enBucle, avatarPropio) in Clips)
            animacionesOk &= ConfigurarAnimacion(nombre, enBucle, avatarPropio, avatar, informe);

        bool escenaOk = ConfigurarEscena(informe);

        bool todoOk = animacionesOk && escenaOk;
        if (todoOk)
            Debug.Log(informe.ToString());
        else
            Debug.LogError(informe.ToString());
        return todoOk;
    }

    static Avatar ConfigurarModelo(StringBuilder informe)
    {
        var importador = AssetImporter.GetAtPath(RutaModelo) as ModelImporter;
        if (importador == null)
        {
            informe.AppendLine("ERROR: no existe " + RutaModelo);
            return null;
        }

        bool cambio = false;
        if (importador.animationType != ModelImporterAnimationType.Human ||
            importador.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
        {
            importador.animationType = ModelImporterAnimationType.Human;
            importador.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            cambio = true;
        }
        if (importador.importAnimation || importador.clipAnimations.Length > 0)
        {
            importador.clipAnimations = new ModelImporterClipAnimation[0];
            importador.importAnimation = false;
            cambio = true;
        }
        if (cambio)
            importador.SaveAndReimport();

        Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(RutaModelo).OfType<Avatar>().FirstOrDefault();
        if (avatar == null || !avatar.isValid || !avatar.isHuman)
        {
            informe.AppendLine("ERROR: el avatar de Ninja.fbx no es Humanoid válido.");
            return null;
        }
        informe.AppendLine("OK Ninja.fbx: Humanoid, avatar " + avatar.name + (cambio ? " (corregido: se quitaron los clips del personaje)" : " (ya estaba bien)"));
        return avatar;
    }

    static bool ConfigurarAnimacion(string nombre, bool enBucle, bool avatarPropio, Avatar avatar, StringBuilder informe)
    {
        string ruta = CarpetaAnimaciones + nombre + ".fbx";
        var importador = AssetImporter.GetAtPath(ruta) as ModelImporter;
        if (importador == null)
        {
            informe.AppendLine("ERROR: no existe " + ruta);
            return false;
        }

        // Primero el rig, para que las tomas se lean ya como movimiento humanoide.
        importador.animationType = ModelImporterAnimationType.Human;
        if (avatarPropio)
            UsarAvatarPropio(importador);
        else
            CopiarAvatar(importador, avatar);
        importador.importAnimation = true;
        importador.materialImportMode = ModelImporterMaterialImportMode.None;
        importador.clipAnimations = new ModelImporterClipAnimation[0];
        importador.SaveAndReimport();

        string tipoAvatar = "avatar copiado";
        if (avatarPropio)
        {
            Avatar propio = AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<Avatar>().FirstOrDefault();
            if (propio != null && propio.isValid && propio.isHuman)
            {
                tipoAvatar = "avatar propio";
            }
            else
            {
                // Si el mapeo automático falla, se vuelve a copiar el avatar del ninja.
                CopiarAvatar(importador, avatar);
                importador.SaveAndReimport();
                informe.AppendLine("AVISO: " + ruta + " no generó un avatar propio válido; se copió el del ninja.");
            }
        }

        var tomas = importador.defaultClipAnimations;
        if (tomas == null || tomas.Length == 0)
        {
            informe.AppendLine("ERROR: " + ruta + " no contiene animación.");
            return false;
        }

        var clip = tomas.FirstOrDefault(t => t.takeName == "mixamo.com") ?? tomas[0];
        clip.name = nombre;
        clip.loopTime = enBucle;
        clip.loopPose = enBucle;
        clip.lockRootRotation = true;
        clip.lockRootHeightY = true;
        clip.lockRootPositionXZ = true;
        clip.keepOriginalOrientation = true;
        clip.keepOriginalPositionY = true;
        clip.keepOriginalPositionXZ = true;
        clip.heightFromFeet = false;
        importador.clipAnimations = new[] { clip };
        importador.SaveAndReimport();

        AnimationClip resultado = AssetDatabase.LoadAllAssetsAtPath(ruta)
            .OfType<AnimationClip>()
            .FirstOrDefault(c => c.name == nombre);
        if (resultado == null || !resultado.humanMotion)
        {
            informe.AppendLine("ERROR: " + ruta + " no generó el clip humanoide '" + nombre + "'.");
            return false;
        }

        informe.AppendLine($"OK {nombre}.fbx: Humanoid ({tipoAvatar}), clip '{nombre}' {resultado.length:0.00} s, Loop Time {(enBucle ? "sí" : "no")}");
        return true;
    }

    static void CopiarAvatar(ModelImporter importador, Avatar avatar)
    {
        importador.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
        importador.sourceAvatar = avatar;
    }

    static void UsarAvatarPropio(ModelImporter importador)
    {
        // Igual que elegir "Create From This Model" en el Inspector: se borra el
        // mapeo copiado y Unity lo genera desde los huesos de este archivo.
        importador.sourceAvatar = null;
        importador.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        HumanDescription descripcion = importador.humanDescription;
        descripcion.human = new HumanBone[0];
        descripcion.skeleton = new SkeletonBone[0];
        importador.humanDescription = descripcion;
        importador.autoGenerateAvatarMappingIfUnspecified = true;
    }

    static bool ConfigurarEscena(StringBuilder informe)
    {
        Scene escena = SceneManager.GetSceneByPath(RutaEscena);
        bool abiertaAqui = false;
        if (!escena.IsValid() || !escena.isLoaded)
        {
            escena = EditorSceneManager.OpenScene(RutaEscena, OpenSceneMode.Additive);
            abiertaAqui = true;
        }
        bool teniaCambiosSinGuardar = escena.isDirty;

        GameObject target = escena.GetRootGameObjects().FirstOrDefault(g => g.name == NombreTarget);
        Transform ninja = target != null ? target.transform.Find(NombreModelo) : null;
        if (ninja == null)
        {
            informe.AppendLine("ERROR: no encontré " + NombreTarget + "/" + NombreModelo + " en la escena.");
            if (abiertaAqui) EditorSceneManager.CloseScene(escena, true);
            return false;
        }

        Undo.RecordObject(ninja, "Configurar ninja");
        ninja.localPosition = Vector3.zero;
        ninja.localRotation = Quaternion.Euler(0f, 180f, 0f);
        ninja.localScale = Vector3.one * 0.05f;

        var animador = ninja.GetComponent<Animator>();
        if (animador != null)
        {
            Undo.RecordObject(animador, "Configurar Animator del ninja");
            animador.applyRootMotion = false;
            animador.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }
        informe.AppendLine("OK Escena: Ninja en 0,0,0 · rotación 0,180,0 · escala 0.05 · Apply Root Motion off · Always Animate");

        Transform cubo = target.transform.Find(NombreCubo);
        if (cubo != null)
        {
            Undo.DestroyObjectImmediate(cubo.gameObject);
            informe.AppendLine("OK Escena: cubo de prueba eliminado");
        }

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

        if (abiertaAqui) EditorSceneManager.CloseScene(escena, true);
        return true;
    }
}
