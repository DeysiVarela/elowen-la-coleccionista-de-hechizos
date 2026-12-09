using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SetupPuenteZona1
{
    private const string RutaModeloPuenteHielo = "Assets/Art/Environment/Puente_Hielo.glb";
    private const string RutaMaterialPuenteHielo = "Assets/Art/Environment/Mat_Puente_Hielo_Fixed.mat";
    private const string NombreContenedorVisual = "SetupPuenteZona1_Contenedor";
    private const string NombreInstanciaVisual = "SetupPuenteZona1_Visual";

    [MenuItem("Elowen/Configurar Puente Zona 1")]
    private static void ConfigurarPuente()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog(
                "Configurar Puente Zona 1",
                "Detén Play Mode antes de configurar el puente.",
                "Aceptar");
            return;
        }

        Scene escena = SceneManager.GetActiveScene();
        if (!escena.IsValid() || escena.name != "SampleScene")
        {
            EditorUtility.DisplayDialog(
                "Configurar Puente Zona 1",
                "Abre SampleScene y déjala como escena activa antes de continuar.",
                "Aceptar");
            return;
        }

        Transform rampaPuente = BuscarRampaRioZona1(escena);
        if (rampaPuente == null)
        {
            EditorUtility.DisplayDialog(
                "Configurar Puente Zona 1",
                "No se encontró el objeto del puente/rampa del río en Zona 1 (PuenteHielo).",
                "Aceptar");
            return;
        }

        BoxCollider boxCollider = rampaPuente.GetComponent<BoxCollider>();
        Collider colliderRampa = boxCollider != null ? boxCollider : rampaPuente.GetComponent<Collider>();
        if (colliderRampa == null)
        {
            EditorUtility.DisplayDialog(
                "Configurar Puente Zona 1",
                "El objeto " + rampaPuente.name + " no tiene un BoxCollider o MeshCollider caminable.",
                "Aceptar");
            return;
        }

        GameObject modeloPuente = CargarModeloPuenteHielo();
        if (modeloPuente == null)
        {
            EditorUtility.DisplayDialog(
                "Configurar Puente Zona 1",
                "No se encontró " + RutaModeloPuenteHielo
                + ". Confirma que glTFast terminó de importar el archivo GLB.",
                "Aceptar");
            return;
        }

        Undo.IncrementCurrentGroup();
        int grupoUndo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Configurar Puente_Hielo de Zona 1");

        bool rampaEstabaActiva = rampaPuente.gameObject.activeSelf;
        try
        {
            // Activa temporalmente la rampa para leer los Bounds reales del Collider.
            if (!rampaEstabaActiva)
            {
                Undo.RecordObject(rampaPuente.gameObject, "Preparar " + rampaPuente.name);
                rampaPuente.gameObject.SetActive(true);
            }

            // Oculta el MeshRenderer gris provisional conservando intacto el collider caminable.
            MeshRenderer rendererProvisional = rampaPuente.GetComponent<MeshRenderer>();
            if (rendererProvisional != null && rendererProvisional.enabled)
            {
                Undo.RecordObject(rendererProvisional, "Ocultar bloque provisional del puente");
                rendererProvisional.enabled = false;
                EditorUtility.SetDirty(rendererProvisional);
            }

            // Elimina cualquier instancia previa de Puente_Zona1 o visuales anteriores del puente.
            EliminarInstanciasPuentePrevias(escena, rampaPuente);

            // Restablece el BoxCollider a su base alineada y calcula la altura caminable (casi a ras de las orillas).
            float superficieOrillaY = ObtenerAlturaOrillas(escena, colliderRampa.bounds.max.y);
            float superficieCaminableY = superficieOrillaY + 0.02f;

            if (boxCollider != null)
            {
                Undo.RecordObject(boxCollider, "Alinear cara superior del BoxCollider del puente");
                float escalaY = Mathf.Abs(rampaPuente.lossyScale.y) > 0.0001f ? rampaPuente.lossyScale.y : 1f;
                float altoActual = boxCollider.size.y * escalaY;
                float centroYObjetivoMundo = superficieCaminableY - (altoActual * 0.5f);
                Vector3 centroLocal = boxCollider.center;
                centroLocal.y = (centroYObjetivoMundo - rampaPuente.position.y) / escalaY;
                boxCollider.center = centroLocal;
                boxCollider.enabled = true;
                EditorUtility.SetDirty(boxCollider);
            }

            Bounds boundsCollider = colliderRampa.bounds;
            if (boundsCollider.size.sqrMagnitude <= 0.0001f)
            {
                throw new InvalidOperationException(
                    "No se pudieron leer los Bounds del collider de " + rampaPuente.name + ".");
            }

            superficieCaminableY = boundsCollider.max.y;

            Material materialHielo = CrearMaterialPuenteHielo();

            // Contenedor intermedio que neutraliza la escala no uniforme de PuenteHielo (4, 1, 5)
            // para evitar deformación (skew) si el modelo se rota 90° en Y.
            GameObject contenedor = new GameObject(NombreContenedorVisual);
            Undo.RegisterCreatedObjectUndo(contenedor, "Crear contenedor visual del puente");
            Undo.SetTransformParent(contenedor.transform, rampaPuente, "Parentar contenedor del puente");
            contenedor.transform.localPosition = Vector3.zero;
            contenedor.transform.localRotation = Quaternion.identity;
            Vector3 escalaPadre = rampaPuente.lossyScale;
            contenedor.transform.localScale = new Vector3(
                Mathf.Abs(escalaPadre.x) > 0.0001f ? 1f / escalaPadre.x : 1f,
                Mathf.Abs(escalaPadre.y) > 0.0001f ? 1f / escalaPadre.y : 1f,
                Mathf.Abs(escalaPadre.z) > 0.0001f ? 1f / escalaPadre.z : 1f);

            GameObject instancia = PrefabUtility.InstantiatePrefab(modeloPuente, escena) as GameObject;
            if (instancia == null)
            {
                throw new InvalidOperationException("No se pudo instanciar " + RutaModeloPuenteHielo + ".");
            }

            Undo.RegisterCreatedObjectUndo(instancia, "Instanciar Puente_Hielo");
            Undo.SetTransformParent(instancia.transform, contenedor.transform, "Agregar Puente_Hielo");
            Undo.RecordObject(instancia.transform, "Alinear Puente_Hielo");
            instancia.name = NombreInstanciaVisual;
            instancia.transform.localPosition = Vector3.zero;
            instancia.transform.localRotation = rampaPuente.rotation;
            instancia.transform.localScale = Vector3.one;

            Bounds boundsVisual;
            if (!ObtenerBoundsDeMalla(instancia, out boundsVisual)
                || boundsVisual.size.x <= 0.0001f
                || boundsVisual.size.y <= 0.0001f
                || boundsVisual.size.z <= 0.0001f)
            {
                throw new InvalidOperationException(
                    "El modelo " + RutaModeloPuenteHielo + " no tiene mallas renderizables con Bounds válidos.");
            }

            // Alinea el eje más largo del puente con el cruce del río (Z).
            bool rampaEsMasLargaEnZ = boundsCollider.size.z >= boundsCollider.size.x;
            bool visualEsMasLargoEnZ = boundsVisual.size.z >= boundsVisual.size.x;
            if (rampaEsMasLargaEnZ != visualEsMasLargoEnZ)
            {
                instancia.transform.Rotate(0f, 90f, 0f, Space.World);
                ObtenerBoundsDeMalla(instancia, out boundsVisual);
            }

            // Escala para cubrir de orilla a orilla del río (+0.5 m de apoyo) y el ancho completo de la rampa.
            float anchoObjetivo = boundsCollider.size.x + 0.4f;
            float largoObjetivo = boundsCollider.size.z + 0.5f;
            float escalaHorizontal = ((anchoObjetivo / boundsVisual.size.x) + (largoObjetivo / boundsVisual.size.z)) * 0.5f;
            float altoObjetivo = Mathf.Clamp(boundsVisual.size.y * escalaHorizontal, 1.4f, 2.8f);

            Vector3 factores = new Vector3(
                anchoObjetivo / boundsVisual.size.x,
                altoObjetivo / boundsVisual.size.y,
                largoObjetivo / boundsVisual.size.z);

            Quaternion rotInv = Quaternion.Inverse(instancia.transform.localRotation);
            Vector3 ejeX = rotInv * Vector3.right;
            Vector3 ejeY = rotInv * Vector3.up;
            Vector3 ejeZ = rotInv * Vector3.forward;
            Vector3 factoresLocales = new Vector3(
                Mathf.Abs(ejeX.x) * factores.x + Mathf.Abs(ejeY.x) * factores.y + Mathf.Abs(ejeZ.x) * factores.z,
                Mathf.Abs(ejeX.y) * factores.x + Mathf.Abs(ejeY.y) * factores.y + Mathf.Abs(ejeZ.y) * factores.z,
                Mathf.Abs(ejeX.z) * factores.x + Mathf.Abs(ejeY.z) * factores.y + Mathf.Abs(ejeZ.z) * factores.z);
            instancia.transform.localScale = Vector3.Scale(instancia.transform.localScale, factoresLocales);

            if (!ObtenerBoundsDeMalla(instancia, out boundsVisual))
            {
                throw new InvalidOperationException("No se pudieron recalcular los Bounds de Puente_Hielo.");
            }

            // Detecta la altura real de la superficie plana caminable en la franja central del puente
            // para alinearla milimétricamente con la cara superior del BoxCollider (hundiendo cristales inferiores).
            float yTableroDetectado = DetectarAlturaSuperficieCaminable(instancia, boundsVisual);
            Vector3 correccion = new Vector3(
                boundsCollider.center.x - boundsVisual.center.x,
                superficieCaminableY - yTableroDetectado,
                boundsCollider.center.z - boundsVisual.center.z);
            instancia.transform.position += correccion;

            AsignarMaterialAMeshRenderers(instancia, materialHielo);
            LimpiarCollidersVisuales(instancia);

            EditorUtility.SetDirty(instancia);
            EditorUtility.SetDirty(rampaPuente.gameObject);

            if (ObtenerBoundsDeMalla(instancia, out boundsVisual))
            {
                Debug.Log(
                    "Puente_Hielo configurado sobre " + rampaPuente.name
                    + ": tamaño " + boundsVisual.size.x.ToString("F2") + "x"
                    + boundsVisual.size.y.ToString("F2") + "x" + boundsVisual.size.z.ToString("F2")
                    + " m; tablero y BoxCollider alineados en y=" + superficieCaminableY.ToString("F3") + " m.",
                    instancia);
            }

            // Conserva el estado inicial (activo/inactivo) para que el hechizo de hielo siga funcionando igual.
            if (!rampaEstabaActiva)
            {
                Undo.RecordObject(rampaPuente.gameObject, "Restaurar estado inicial de " + rampaPuente.name);
                rampaPuente.gameObject.SetActive(false);
            }

            EditorSceneManager.MarkSceneDirty(escena);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(escena))
            {
                throw new InvalidOperationException("Unity no pudo guardar SampleScene.");
            }

            Undo.CollapseUndoOperations(grupoUndo);
        }
        catch (Exception excepcion)
        {
            if (!rampaEstabaActiva && rampaPuente != null)
            {
                rampaPuente.gameObject.SetActive(false);
            }

            Undo.RevertAllDownToGroup(grupoUndo);
            Debug.LogException(excepcion);
            EditorUtility.DisplayDialog(
                "No se pudo configurar el Puente Zona 1",
                "Se revirtieron los cambios. Revisa la Consola para ver el error.",
                "Aceptar");
        }
    }

    private static float DetectarAlturaSuperficieCaminable(GameObject instancia, Bounds boundsVisual)
    {
        List<float> alturasCentrales = new List<float>();
        float mediaAnchoCentral = boundsVisual.size.x * 0.22f;
        float mediaLargoCentral = boundsVisual.size.z * 0.35f;

        MeshFilter[] filtros = instancia.GetComponentsInChildren<MeshFilter>(true);
        foreach (MeshFilter filtro in filtros)
        {
            Mesh malla = filtro.sharedMesh;
            if (malla == null)
            {
                continue;
            }

            Vector3[] vertices = malla.vertices;
            Vector3[] normales = malla.normals;
            bool tieneNormales = normales != null && normales.Length == vertices.Length;
            Transform tf = filtro.transform;

            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 posMundo = tf.TransformPoint(vertices[i]);
                if (Mathf.Abs(posMundo.x - boundsVisual.center.x) > mediaAnchoCentral
                    || Mathf.Abs(posMundo.z - boundsVisual.center.z) > mediaLargoCentral)
                {
                    continue;
                }

                if (tieneNormales)
                {
                    Vector3 normalMundo = tf.TransformDirection(normales[i]).normalized;
                    if (normalMundo.y < 0.55f)
                    {
                        continue;
                    }
                }

                alturasCentrales.Add(posMundo.y);
            }
        }

        if (alturasCentrales.Count > 0)
        {
            alturasCentrales.Sort();
            // Percentil 60 sobre las caras superiores centrales para capturar el plano exacto del piso de hielo.
            int indice = Mathf.Clamp((int)(alturasCentrales.Count * 0.60f), 0, alturasCentrales.Count - 1);
            return alturasCentrales[indice];
        }

        return boundsVisual.min.y + (boundsVisual.size.y * 0.45f);
    }

    private static float ObtenerAlturaOrillas(Scene escena, float respaldoY)
    {
        Transform pisoInicio = BuscarEnEscena(escena, "Piso_Inicio");
        if (pisoInicio != null)
        {
            Collider col = pisoInicio.GetComponent<Collider>();
            if (col != null)
            {
                return col.bounds.max.y;
            }
        }

        return respaldoY;
    }

    private static Transform BuscarRampaRioZona1(Scene escena)
    {
        string[] nombresCandidatos =
        {
            "PuenteHielo",
            "Puente_Zona1",
            "PuenteZona1",
            "RampaRio",
            "Rampa_Rio"
        };

        foreach (string nombre in nombresCandidatos)
        {
            Transform encontrado = BuscarEnEscena(escena, nombre);
            if (encontrado != null)
            {
                return encontrado;
            }
        }

        return null;
    }

    private static GameObject CargarModeloPuenteHielo()
    {
        GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(RutaModeloPuenteHielo);
        if (modelo == null)
        {
            AssetDatabase.ImportAsset(
                RutaModeloPuenteHielo,
                ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            modelo = AssetDatabase.LoadAssetAtPath<GameObject>(RutaModeloPuenteHielo);
        }

        return modelo;
    }

    private static Material CrearMaterialPuenteHielo()
    {
        UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(RutaModeloPuenteHielo);
        Material originalMat = null;
        foreach (UnityEngine.Object subAsset in subAssets)
        {
            if (subAsset is Material matEmbebido)
            {
                originalMat = matEmbebido;
                break;
            }
        }

        if (originalMat == null)
        {
            GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(RutaModeloPuenteHielo);
            Renderer renderer = modelo != null ? modelo.GetComponentInChildren<Renderer>(true) : null;
            if (renderer != null && renderer.sharedMaterial != null)
            {
                originalMat = renderer.sharedMaterial;
            }
        }

        if (originalMat == null)
        {
            throw new InvalidOperationException(
                "No se encontró un material embebido dentro de " + RutaModeloPuenteHielo + ".");
        }

        Material mat = new Material(originalMat);
        mat.name = "Mat_Puente_Hielo_Fixed";
        AplicarPropiedadesMaterialHielo(mat);

        if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(RutaMaterialPuenteHielo) != null)
        {
            AssetDatabase.DeleteAsset(RutaMaterialPuenteHielo);
        }

        AssetDatabase.CreateAsset(mat, RutaMaterialPuenteHielo);
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();

        return AssetDatabase.LoadAssetAtPath<Material>(RutaMaterialPuenteHielo) ?? mat;
    }

    private static void AplicarPropiedadesMaterialHielo(Material mat)
    {
        Color tinteHielo;
        if (!ColorUtility.TryParseHtmlString("#AEEFFF", out tinteHielo))
        {
            tinteHielo = new Color(0.682f, 0.937f, 1f, 1f);
        }

        Color emisionRunas;
        if (!ColorUtility.TryParseHtmlString("#1E6B8A", out emisionRunas))
        {
            emisionRunas = new Color(0.118f, 0.420f, 0.541f, 1f);
        }

        // Conserva las texturas del .glb (_BaseMap / baseColorTexture) y aplica el tinte azul hielo cristalino.
        if (mat.HasProperty("_BaseColor"))
        {
            mat.SetColor("_BaseColor", tinteHielo);
        }
        if (mat.HasProperty("baseColorFactor"))
        {
            mat.SetColor("baseColorFactor", tinteHielo);
        }
        if (mat.HasProperty("_Color"))
        {
            mat.SetColor("_Color", tinteHielo);
        }

        // Emisión cian suave para las runas mágicas (#1E6B8A).
        mat.EnableKeyword("_EMISSION");
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.SetColor("_EmissionColor", emisionRunas);
        }
        if (mat.HasProperty("_EmissiveColor"))
        {
            mat.SetColor("_EmissiveColor", emisionRunas);
        }
        if (mat.HasProperty("emissiveFactor"))
        {
            mat.SetColor("emissiveFactor", emisionRunas);
        }

        // Acabado semibrillante de hielo (smoothness = 0.65 / roughness = 0.35, metallic = 0.1).
        if (mat.HasProperty("metallicFactor"))
        {
            mat.SetFloat("metallicFactor", 0.1f);
        }
        if (mat.HasProperty("_Metallic"))
        {
            mat.SetFloat("_Metallic", 0.1f);
        }
        if (mat.HasProperty("_MetallicFactor"))
        {
            mat.SetFloat("_MetallicFactor", 0.1f);
        }

        if (mat.HasProperty("roughnessFactor"))
        {
            mat.SetFloat("roughnessFactor", 0.35f);
        }
        if (mat.HasProperty("_RoughnessFactor"))
        {
            mat.SetFloat("_RoughnessFactor", 0.35f);
        }
        if (mat.HasProperty("_Roughness"))
        {
            mat.SetFloat("_Roughness", 0.35f);
        }
        if (mat.HasProperty("_Smoothness"))
        {
            mat.SetFloat("_Smoothness", 0.65f);
        }
        if (mat.HasProperty("_Glossiness"))
        {
            mat.SetFloat("_Glossiness", 0.65f);
        }
    }

    private static void AsignarMaterialAMeshRenderers(GameObject instancia, Material material)
    {
        MeshRenderer[] renderers = instancia.GetComponentsInChildren<MeshRenderer>(true);
        foreach (MeshRenderer renderer in renderers)
        {
            int cantidad = Math.Max(1, renderer.sharedMaterials.Length);
            Material[] materiales = new Material[cantidad];
            for (int i = 0; i < cantidad; i++)
            {
                materiales[i] = material;
            }

            Undo.RecordObject(renderer, "Asignar material mágico de hielo al puente");
            renderer.sharedMaterials = materiales;
            EditorUtility.SetDirty(renderer);
        }
    }

    private static void LimpiarCollidersVisuales(GameObject instancia)
    {
        Collider[] colliders = instancia.GetComponentsInChildren<Collider>(true);
        foreach (Collider collider in colliders)
        {
            if (!PrefabUtility.IsPartOfPrefabInstance(collider))
            {
                Undo.DestroyObjectImmediate(collider);
            }
            else if (collider.enabled)
            {
                Undo.RecordObject(collider, "Desactivar colisión visual de Puente_Hielo");
                collider.enabled = false;
                EditorUtility.SetDirty(collider);
            }
        }
    }

    private static void EliminarInstanciasPuentePrevias(Scene escena, Transform rampaPuente)
    {
        // Elimina hijos visuales previos dentro de la rampa.
        for (int i = rampaPuente.childCount - 1; i >= 0; i--)
        {
            Transform hijo = rampaPuente.GetChild(i);
            if (hijo.name == NombreContenedorVisual
                || hijo.name == NombreInstanciaVisual
                || hijo.name.StartsWith("Puente_Zona1", StringComparison.OrdinalIgnoreCase)
                || hijo.name.StartsWith("Puente_Hielo", StringComparison.OrdinalIgnoreCase))
            {
                Undo.DestroyObjectImmediate(hijo.gameObject);
            }
        }

        // Elimina cualquier instancia suelta de Puente_Zona1 en el resto de la escena.
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            Transform[] elementos = raiz.GetComponentsInChildren<Transform>(true);
            for (int i = elementos.Length - 1; i >= 0; i--)
            {
                Transform elemento = elementos[i];
                if (elemento == null || elemento == rampaPuente)
                {
                    continue;
                }

                if (elemento.name.StartsWith("Puente_Zona1", StringComparison.OrdinalIgnoreCase))
                {
                    Undo.DestroyObjectImmediate(elemento.gameObject);
                }
            }
        }
    }

    private static Transform BuscarEnEscena(Scene escena, string nombre)
    {
        foreach (GameObject objetoRaiz in escena.GetRootGameObjects())
        {
            Transform[] transforms = objetoRaiz.GetComponentsInChildren<Transform>(true);
            foreach (Transform elemento in transforms)
            {
                if (elemento.name == nombre)
                {
                    return elemento;
                }
            }
        }

        return null;
    }

    private static bool ObtenerBoundsDeMalla(GameObject objeto, out Bounds bounds)
    {
        Renderer[] renderers = objeto.GetComponentsInChildren<Renderer>(true);
        bool encontroBounds = false;
        bounds = new Bounds();

        foreach (Renderer renderer in renderers)
        {
            MeshFilter meshFilter = renderer.GetComponent<MeshFilter>();
            SkinnedMeshRenderer mallaAnimada = renderer as SkinnedMeshRenderer;
            bool tieneMalla = (meshFilter != null && meshFilter.sharedMesh != null)
                || (mallaAnimada != null && mallaAnimada.sharedMesh != null);

            if (!tieneMalla || renderer.bounds.size.sqrMagnitude <= 0.000001f)
            {
                continue;
            }

            if (!encontroBounds)
            {
                bounds = renderer.bounds;
                encontroBounds = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        return encontroBounds;
    }
}
