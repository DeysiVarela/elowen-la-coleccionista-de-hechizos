using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class AjusteVisualElowen
{
    private const string CarpetaMateriales = "Assets/Materials";
    private const string ShaderLitUrp = "Universal Render Pipeline/Lit";

    [MenuItem("Herramientas/Aplicar Estilo Suelo y Orbe")]
    private static void AplicarEstilo()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog(
                "Aplicar estilo",
                "Ejecuta esta herramienta en modo Edición, no durante el juego.",
                "Aceptar");
            return;
        }

        Scene escena = SceneManager.GetActiveScene();
        // Solo se buscan los cinco objetos visuales solicitados.
        Transform pisoInicio = BuscarEnEscena(escena, "Piso_Inicio");
        Transform pisoFinal = BuscarEnEscena(escena, "Piso_Final");
        Transform paredIzquierda = BuscarEnEscena(escena, "Pared_Izq");
        Transform paredDerecha = BuscarEnEscena(escena, "Pared_Der");
        Transform hechizoHielo = BuscarEnEscena(escena, "HechizoHielo");

        List<string> faltantes = new List<string>();
        AgregarSiFalta(faltantes, pisoInicio, "Piso_Inicio");
        AgregarSiFalta(faltantes, pisoFinal, "Piso_Final");
        AgregarSiFalta(faltantes, paredIzquierda, "Pared_Izq");
        AgregarSiFalta(faltantes, paredDerecha, "Pared_Der");
        AgregarSiFalta(faltantes, hechizoHielo, "HechizoHielo");

        MeshRenderer rendererPisoInicio = BuscarMeshRenderer(pisoInicio);
        MeshRenderer rendererPisoFinal = BuscarMeshRenderer(pisoFinal);
        MeshRenderer rendererParedIzquierda = BuscarMeshRenderer(paredIzquierda);
        MeshRenderer rendererParedDerecha = BuscarMeshRenderer(paredDerecha);
        MeshRenderer rendererHechizo = BuscarMeshRenderer(hechizoHielo);

        AgregarSiFalta(faltantes, rendererPisoInicio, "MeshRenderer en Piso_Inicio");
        AgregarSiFalta(faltantes, rendererPisoFinal, "MeshRenderer en Piso_Final");
        AgregarSiFalta(faltantes, rendererParedIzquierda, "MeshRenderer en Pared_Izq");
        AgregarSiFalta(faltantes, rendererParedDerecha, "MeshRenderer en Pared_Der");
        AgregarSiFalta(faltantes, rendererHechizo, "MeshRenderer en HechizoHielo");

        if (faltantes.Count > 0)
        {
            EditorUtility.DisplayDialog(
                "No se pudo aplicar el estilo",
                "Faltan referencias en la escena activa: "
                + string.Join(", ", faltantes.ToArray())
                + ". No se modificó ningún objeto.",
                "Aceptar");
            return;
        }

        Shader shader = Shader.Find(ShaderLitUrp);
        if (shader == null)
        {
            EditorUtility.DisplayDialog(
                "No se encontró el shader",
                "No se pudo encontrar el shader URP Lit: " + ShaderLitUrp,
                "Aceptar");
            return;
        }

        Texture2D texturaSuelo = CargarTexturaSuelo();
        if (texturaSuelo == null)
        {
            EditorUtility.DisplayDialog(
                "No se encontró la textura del suelo",
                "No se encontró una textura basecolor en Roca_Musgo ni en Arbol_Antiguo.",
                "Aceptar");
            return;
        }

        Texture2D texturaPared = CargarTexturaPared();
        if (texturaPared == null)
        {
            EditorUtility.DisplayDialog(
                "No se encontró la textura de la pared",
                "No se encontró una textura utilizable en Torre_Antigua ni en Roca_Musgo.",
                "Aceptar");
            return;
        }

        if (!AssetDatabase.IsValidFolder(CarpetaMateriales))
        {
            AssetDatabase.CreateFolder("Assets", "Materials");
        }

        if (!AssetDatabase.IsValidFolder(CarpetaMateriales))
        {
            EditorUtility.DisplayDialog(
                "No se pudo crear la carpeta",
                "No se pudo preparar la carpeta " + CarpetaMateriales + ".",
                "Aceptar");
            return;
        }

        Undo.IncrementCurrentGroup();
        int grupoUndo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Aplicar estilo visual de Elowen");

        try
        {
            Material materialSuelo = CargarOCrearMaterial(
                CarpetaMateriales + "/Suelo_Bosque.mat",
                "Suelo_Bosque",
                shader);
            Material materialPared = CargarOCrearMaterial(
                CarpetaMateriales + "/Pared_Bosque.mat",
                "Pared_Bosque",
                shader);
            Material materialOrbe = CargarOCrearMaterial(
                CarpetaMateriales + "/Orbe_Hielo.mat",
                "Orbe_Hielo",
                shader);

            ConfigurarMaterialOpaco(
                materialSuelo,
                new Color(0.35f, 0.38f, 0.30f, 1f),
                0.1f);
            materialSuelo.SetTexture("_BaseMap", texturaSuelo);
            materialSuelo.SetTextureScale("_BaseMap", new Vector2(8f, 16f));
            materialSuelo.SetTextureOffset("_BaseMap", Vector2.zero);
            EditorUtility.SetDirty(materialSuelo);
            ConfigurarMaterialOpaco(
                materialPared,
                new Color(0.28f, 0.30f, 0.26f, 1f),
                0.05f);
            materialPared.SetTexture("_BaseMap", texturaPared);
            materialPared.SetTextureScale("_BaseMap", new Vector2(16f, 2f));
            materialPared.SetTextureOffset("_BaseMap", Vector2.zero);
            EditorUtility.SetDirty(materialPared);
            ConfigurarMaterialOrbe(materialOrbe);

            AsignarMaterial(rendererPisoInicio, materialSuelo);
            AsignarMaterial(rendererPisoFinal, materialSuelo);
            AsignarMaterial(rendererParedIzquierda, materialPared);
            AsignarMaterial(rendererParedDerecha, materialPared);
            AsignarMaterial(rendererHechizo, materialOrbe);

            Undo.RecordObject(hechizoHielo, "Reducir el tamaño del orbe de hielo");
            hechizoHielo.localScale = new Vector3(0.35f, 0.35f, 0.35f);
            EditorUtility.SetDirty(hechizoHielo);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(escena);
            Undo.CollapseUndoOperations(grupoUndo);
            Debug.Log("Estilo de suelo, paredes y orbe aplicado a la escena activa.");
        }
        catch (Exception excepcion)
        {
            Undo.RevertAllDownToGroup(grupoUndo);
            Debug.LogException(excepcion);
            EditorUtility.DisplayDialog(
                "Error al aplicar el estilo",
                "Se revirtieron los cambios. Revisa la Consola para más detalles.\n"
                + excepcion.Message,
                "Aceptar");
        }
    }

    private static Texture2D CargarTexturaSuelo()
    {
        Texture2D textura = AssetDatabase.LoadAssetAtPath<Texture2D>(
            "Assets/Art/Environment/Roca_Musgo/Roca_Musgo_basecolor.jpg");

        if (textura == null)
        {
            textura = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Art/Environment/Arbol_Antiguo/Árbol_antiguo_basecolor.jpg");
        }

        return textura;
    }

    private static Texture2D CargarTexturaPared()
    {
        Texture2D textura = AssetDatabase.LoadAssetAtPath<Texture2D>(
            "Assets/Art/Environment/Roca_Musgo/Roca_Musgo_basecolor.jpg");

        if (textura == null)
        {
            textura = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Art/Environment/Torre_Antigua/tripo_image_3725ff26-94ea-49dd-9853-2ce44de33631_0_0.jpg");
        }

        return textura;
    }

    private static Material CargarOCrearMaterial(string ruta, string nombre, Shader shader)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (material == null)
        {
            material = new Material(shader);
            material.name = nombre;
            AssetDatabase.CreateAsset(material, ruta);
            Undo.RegisterCreatedObjectUndo(material, "Crear material " + nombre);
        }
        else
        {
            Undo.RecordObject(material, "Actualizar material " + nombre);
            material.shader = shader;
        }

        return material;
    }

    private static void ConfigurarMaterialOpaco(Material material, Color color, float smoothness)
    {
        material.SetFloat("_Surface", 0f);
        material.SetFloat("_Blend", 0f);
        material.SetFloat("_AlphaClip", 0f);
        material.SetFloat("_SrcBlend", (float)BlendMode.One);
        material.SetFloat("_DstBlend", (float)BlendMode.Zero);
        material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        material.SetFloat("_DstBlendAlpha", (float)BlendMode.Zero);
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_ZWrite", 1f);
        material.SetOverrideTag("RenderType", "Opaque");
        material.renderQueue = (int)RenderQueue.Geometry;
        material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        material.DisableKeyword("_ALPHAMODULATE_ON");
        material.DisableKeyword("_ALPHATEST_ON");
        EditorUtility.SetDirty(material);
    }

    private static void ConfigurarMaterialOrbe(Material material)
    {
        Color cianEmision = new Color(30f / 255f, 144f / 255f, 255f / 255f) * 2f;

        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 0f);
        material.SetFloat("_AlphaClip", 0f);
        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite", 0f);
        material.SetColor("_BaseColor", new Color(0.2f, 0.75f, 1f, 0.45f));
        material.SetColor("_EmissionColor", cianEmision);
        material.SetOverrideTag("RenderType", "Transparent");
        material.renderQueue = (int)RenderQueue.Transparent;
        // URP usa estos estados para dibujar el orbe con mezcla alfa.
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.EnableKeyword("_EMISSION");
        material.DisableKeyword("_ALPHATEST_ON");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        material.DisableKeyword("_ALPHAMODULATE_ON");
        EditorUtility.SetDirty(material);
    }

    private static void AsignarMaterial(MeshRenderer meshRenderer, Material material)
    {
        Undo.RecordObject(meshRenderer, "Asignar material " + material.name);
        meshRenderer.sharedMaterial = material;
        EditorUtility.SetDirty(meshRenderer);
    }

    private static Transform BuscarEnEscena(Scene escena, string nombre)
    {
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            Transform encontrado = BuscarDescendiente(raiz.transform, nombre);
            if (encontrado != null)
            {
                return encontrado;
            }
        }

        return null;
    }

    private static Transform BuscarDescendiente(Transform raiz, string nombre)
    {
        if (raiz.name == nombre)
        {
            return raiz;
        }

        for (int i = 0; i < raiz.childCount; i++)
        {
            Transform encontrado = BuscarDescendiente(raiz.GetChild(i), nombre);
            if (encontrado != null)
            {
                return encontrado;
            }
        }

        return null;
    }

    private static MeshRenderer BuscarMeshRenderer(Transform objeto)
    {
        return objeto != null ? objeto.GetComponentInChildren<MeshRenderer>(true) : null;
    }

    private static void AgregarSiFalta(List<string> faltantes, UnityEngine.Object objeto, string nombre)
    {
        if (objeto == null)
        {
            faltantes.Add(nombre);
        }
    }
}
