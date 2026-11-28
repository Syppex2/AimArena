using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// ¿QUÉ ES ESTO?
// Un ayudante que solo funciona dentro del editor de Unity (no va dentro del juego final).
//   - Al abrir el proyecto por primera vez, crea solo la escena, el material y la lista de escenas del build.
//   - Agrega el menú "AimArena" arriba en Unity, con dos opciones: rehacer la escena y compilar el .exe.
//
// ¿POR QUÉ SE GUARDA EL MATERIAL COMO ARCHIVO?
// Al compilar, Unity solo incluye los "shaders" (programas que pintan los objetos) que alguna escena usa.
// Si el material solo se creara al jugar, en el .exe los objetos se verían rosados (shader faltante).
// Guardándolo como archivo y usándolo en la escena, Unity sabe que lo tiene que incluir.
[InitializeOnLoad]
public static class ConfigurarProyecto
{
    const string RutaEscena = "Assets/Scenes/AimArena.unity";
    const string RutaMaterial = "Assets/Materiales/MaterialBase.mat";
    const string RutaExe = "Build/AimArena.exe";

    static ConfigurarProyecto()
    {
        EditorApplication.delayCall += AlCargar;
    }

    static void AlCargar()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        if (!File.Exists(RutaEscena))
        {
            CrearEscena();
            return;
        }

        // Si el editor abrió una escena vacía sin guardar, abre la del juego
        Scene activa = SceneManager.GetActiveScene();
        if (string.IsNullOrEmpty(activa.path) && !activa.isDirty)
            EditorSceneManager.OpenScene(RutaEscena);

        AsegurarBuildSettings();
    }

    [MenuItem("AimArena/Configurar escena", priority = 1)]
    static void ConfigurarEscenaMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        CrearEscena();
        EditorUtility.DisplayDialog("AimArena", "La escena quedó lista en " + RutaEscena + ".\nApreta Play para jugar.", "OK");
    }

    static Material ObtenerMaterial()
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(RutaMaterial);
        if (mat != null) return mat;

        Directory.CreateDirectory(Path.GetDirectoryName(RutaMaterial));
        mat = new Material(Shader.Find("Standard")) { name = "MaterialBase" };
        mat.SetFloat("_Glossiness", 0.25f);
        AssetDatabase.CreateAsset(mat, RutaMaterial);
        AssetDatabase.SaveAssets();
        return mat;
    }

    static void CrearEscena()
    {
        Material mat = ObtenerMaterial();
        Directory.CreateDirectory(Path.GetDirectoryName(RutaEscena));

        Scene escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Se guardan en la escena la niebla y la luz ambiente, para que el build
        // incluya las variantes del shader que las usan
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Arena.ColorFondo;
        RenderSettings.fogStartDistance = 45f;
        RenderSettings.fogEndDistance = 120f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.42f, 0.45f, 0.52f);
        RenderSettings.skybox = null;

        GameObject go = new GameObject("Juego");
        Juego juego = go.AddComponent<Juego>();
        juego.materialBase = mat;

        EditorSceneManager.SaveScene(escena, RutaEscena);
        AsegurarBuildSettings();
        Debug.Log("AimArena: escena creada en " + RutaEscena);
    }

    static void AsegurarBuildSettings()
    {
        EditorBuildSettingsScene[] actuales = EditorBuildSettings.scenes;
        if (actuales.Length == 1 && actuales[0].path == RutaEscena && actuales[0].enabled) return;
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(RutaEscena, true) };
    }

    [MenuItem("AimArena/Compilar para Windows (.exe)", priority = 20)]
    static void CompilarMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (Compilar())
        {
            EditorUtility.RevealInFinder(RutaExe);
            EditorUtility.DisplayDialog("AimArena", "Listo. El juego quedó en la carpeta Build del proyecto:\n" + Path.GetFullPath(RutaExe), "OK");
        }
        else
        {
            EditorUtility.DisplayDialog("AimArena", "No se pudo compilar. Revisa la consola para ver el error.", "OK");
        }
    }

    // También se puede llamar desde la línea de comandos:
    // Unity.exe -batchmode -quit -projectPath <ruta> -executeMethod ConfigurarProyecto.CompilarDesdeConsola
    public static void CompilarDesdeConsola()
    {
        bool ok = Compilar();
        EditorApplication.Exit(ok ? 0 : 1);
    }

    static bool Compilar()
    {
        if (!File.Exists(RutaEscena)) CrearEscena();
        AsegurarBuildSettings();

        BuildPlayerOptions opciones = new BuildPlayerOptions
        {
            scenes = new[] { RutaEscena },
            locationPathName = RutaExe,
            target = BuildTarget.StandaloneWindows64,
            targetGroup = BuildTargetGroup.Standalone,
            options = BuildOptions.None
        };

        BuildReport reporte = BuildPipeline.BuildPlayer(opciones);
        BuildSummary resumen = reporte.summary;
        if (resumen.result == BuildResult.Succeeded)
        {
            Debug.Log("AimArena: build terminado (" + (resumen.totalSize / (1024 * 1024)) + " MB) en " + Path.GetFullPath(RutaExe));
            return true;
        }
        Debug.LogError("AimArena: el build falló con " + resumen.totalErrors + " errores.");
        return false;
    }
}
