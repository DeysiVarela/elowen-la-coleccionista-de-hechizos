using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

public static class SetupMenuPrincipalVisuals
{
    private const string RutaEscenaMenu = "Assets/Scenes/MenuPrincipal.unity";
    private const string RutaImagenFondo = "Assets/Art/UI/Fondo_Menu_Elowen.jpg";
    private const string RutaMusicaMenu = "Assets/Audio/Musica_Menu_Principal.mp3";
    private const string RutaVideoIntro = "Assets/Video/Intro_Elowen.mp4";

    [MenuItem("Elowen/Configurar Menú Principal")]
    private static void ConfigurarMenuPrincipal()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog(
                "Configurar Menú Principal",
                "Detén Play Mode antes de ejecutar esta configuración.",
                "Aceptar");
            return;
        }

        // 1. Configura la textura de fondo en alta calidad sin mipmaps.
        AssetDatabase.ImportAsset(RutaImagenFondo, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        TextureImporter importer = AssetImporter.GetAtPath(RutaImagenFondo) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 2048;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
        }

        Texture2D texFondo = AssetDatabase.LoadAssetAtPath<Texture2D>(RutaImagenFondo);
        if (texFondo == null)
        {
            EditorUtility.DisplayDialog(
                "Error",
                "No se encontró la ilustración en " + RutaImagenFondo,
                "Aceptar");
            return;
        }

        // 1b. Importa la música exclusiva del Menú Principal y el video de intro inicial.
        AssetDatabase.ImportAsset(RutaMusicaMenu, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        AudioClip musicaMenu = AssetDatabase.LoadAssetAtPath<AudioClip>(RutaMusicaMenu);

        AssetDatabase.ImportAsset(RutaVideoIntro, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        VideoClip videoIntro = AssetDatabase.LoadAssetAtPath<VideoClip>(RutaVideoIntro);

        // 2. Abre MenuPrincipal.unity si no es la escena activa.
        Scene escena = SceneManager.GetActiveScene();
        if (!escena.IsValid() || escena.name != "MenuPrincipal")
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }
            escena = EditorSceneManager.OpenScene(RutaEscenaMenu, OpenSceneMode.Single);
        }

        MenuManager manager = null;
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            manager = raiz.GetComponentInChildren<MenuManager>(true);
            if (manager != null) break;
        }

        if (manager == null)
        {
            EditorUtility.DisplayDialog(
                "Error",
                "No se encontró MenuManager en MenuPrincipal.unity.",
                "Aceptar");
            return;
        }

        Undo.RecordObject(manager, "Asignar video intro, ilustración de fondo y música al Menú Principal");
        manager.imagenFondoMenu = texFondo;
        if (videoIntro != null)
        {
            manager.videoIntroInicial = videoIntro;
        }
        if (musicaMenu != null)
        {
            manager.menuAmbient = musicaMenu;
            manager.usarTemaMusicalProcedural = false;
        }
        EditorUtility.SetDirty(manager);

        EditorSceneManager.MarkSceneDirty(escena);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(escena))
        {
            throw new InvalidOperationException("Unity no pudo guardar MenuPrincipal.unity.");
        }

        Debug.Log("Menú Principal configurado con Intro_Elowen.mp4 (video inicial), Fondo_Menu_Elowen.jpg y Musica_Menu_Principal.mp3. Dale Play para verlo.");
    }
}
