using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SetupHechizoZona1
{
    private const string RutaMaterialHielo = "Assets/Art/Environment/Mat_Hechizo_Hielo_Fixed.mat";
    private const string RutaMaterialNucleo = "Assets/Art/Environment/Mat_Nucleo_Hielo.mat";
    private const string RutaPrefabProyectil = "Assets/Prefabs/Proyectil_Hechizo_Hielo.prefab";

    private const string NombreLuz = "LuzElementalHielo";
    private const string NombreNucleo = "NucleoBrillanteHielo";
    private const string NombreParticulas = "ParticulasEscarchaHielo";
    private const string NombreVisual = "HechizoHielo_Visual";

    [MenuItem("Elowen/Configurar Hechizo Zona 1")]
    private static void ConfigurarHechizoZona1()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog(
                "Configurar Hechizo Zona 1",
                "Detén Play Mode antes de configurar el hechizo de la Zona 1.",
                "Aceptar");
            return;
        }

        Scene escena = SceneManager.GetActiveScene();
        if (!escena.IsValid() || escena.name != "SampleScene")
        {
            EditorUtility.DisplayDialog(
                "Configurar Hechizo Zona 1",
                "Abre SampleScene y déjala como escena activa antes de continuar.",
                "Aceptar");
            return;
        }

        string rutaModeloHielo;
        GameObject modeloHielo = BuscarModeloHechizoHielo(out rutaModeloHielo);
        if (modeloHielo == null)
        {
            EditorUtility.DisplayDialog(
                "Configurar Hechizo Zona 1",
                "No se encontró Hechizo_Hielo.glb en Assets/Art/.",
                "Aceptar");
            return;
        }

        Transform hechizoEscena = BuscarEnEscena(escena, "HechizoHielo");

        Undo.IncrementCurrentGroup();
        int grupoUndo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Configurar visuales de Hechizo de Hielo (Zona 1)");

        try
        {
            Material matHielo = CrearMaterialHechizoHielo(rutaModeloHielo);
            Material matNucleo = CrearMaterialNucleoHielo();

            if (hechizoEscena != null)
            {
                AplicarVisualHielo(hechizoEscena.gameObject, modeloHielo, matHielo, matNucleo, false, escena);
                EditorUtility.SetDirty(hechizoEscena.gameObject);
            }

            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            {
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            }

            GameObject tempPrefab = new GameObject("Proyectil_Hechizo_Hielo");
            try
            {
                SphereCollider trigger = tempPrefab.AddComponent<SphereCollider>();
                trigger.isTrigger = true;
                trigger.radius = 0.35f;

                AplicarVisualHielo(tempPrefab, modeloHielo, matHielo, matNucleo, true, escena);
                PrefabUtility.SaveAsPrefabAsset(tempPrefab, RutaPrefabProyectil);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tempPrefab);
            }

            EditorSceneManager.MarkSceneDirty(escena);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(escena))
            {
                throw new InvalidOperationException("Unity no pudo guardar SampleScene.");
            }

            Undo.CollapseUndoOperations(grupoUndo);
            Debug.Log("Hechizo de Hielo (Zona 1) actualizado con relieve 3D, núcleo brillante y luz proyectada.");
        }
        catch (Exception excepcion)
        {
            Undo.RevertAllDownToGroup(grupoUndo);
            Debug.LogException(excepcion);
            EditorUtility.DisplayDialog(
                "No se pudo configurar el Hechizo Zona 1",
                "Se revirtieron los cambios. Revisa la Consola para ver el error.",
                "Aceptar");
        }
    }

    private static GameObject BuscarModeloHechizoHielo(out string rutaEncontrada)
    {
        string[] rutasDirectas =
        {
            "Assets/Art/VFX/Hechizo_Hielo.glb",
            "Assets/Art/Environment/Hechizo_Hielo.glb"
        };

        foreach (string ruta in rutasDirectas)
        {
            GameObject modelo = CargarGlb(ruta);
            if (modelo != null)
            {
                rutaEncontrada = ruta;
                return modelo;
            }
        }

        string[] guids = AssetDatabase.FindAssets("Hechizo_Hielo", new[] { "Assets/Art" });
        foreach (string guid in guids)
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            if (!ruta.EndsWith(".glb", StringComparison.OrdinalIgnoreCase)) continue;
            GameObject modelo = CargarGlb(ruta);
            if (modelo != null)
            {
                rutaEncontrada = ruta;
                return modelo;
            }
        }

        rutaEncontrada = null;
        return null;
    }

    private static GameObject CargarGlb(string ruta)
    {
        if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), ruta)))
        {
            return null;
        }

        GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (modelo == null)
        {
            AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            modelo = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        }
        return modelo;
    }

    private static void AplicarVisualHielo(
        GameObject raiz,
        GameObject modeloHielo,
        Material matHielo,
        Material matNucleo,
        bool esPrefabNuevo,
        Scene escena)
    {
        for (int i = raiz.transform.childCount - 1; i >= 0; i--)
        {
            Transform hijo = raiz.transform.GetChild(i);
            if (hijo.name == NombreLuz
                || hijo.name == NombreNucleo
                || hijo.name == NombreParticulas
                || hijo.name == NombreVisual
                || hijo.name == "NeblinaFriaHielo"
                || hijo.name == "ParticulasElementalesHielo")
            {
                Undo.DestroyObjectImmediate(hijo.gameObject);
            }
        }

        HechizoZona2Visual animAnterior = raiz.GetComponent<HechizoZona2Visual>();
        if (animAnterior != null)
        {
            Undo.DestroyObjectImmediate(animAnterior);
        }

        MeshRenderer rendRaiz = raiz.GetComponent<MeshRenderer>();
        GameObject visual = PrefabUtility.InstantiatePrefab(modeloHielo, escena) as GameObject;
        if (visual != null)
        {
            Undo.RegisterCreatedObjectUndo(visual, "Crear visual Hechizo_Hielo");
            Undo.SetTransformParent(visual.transform, raiz.transform, "Agregar visual Hechizo_Hielo");
            visual.name = NombreVisual;
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;

            Bounds b;
            if (ObtenerBoundsDeMalla(visual, out b))
            {
                float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (maxDim > 0.0001f)
                {
                    float objetivo = esPrefabNuevo ? 0.55f : 0.72f;
                    visual.transform.localScale *= (objetivo / maxDim);
                }
                if (ObtenerBoundsDeMalla(visual, out b))
                {
                    visual.transform.position += (raiz.transform.position - b.center);
                }
            }

            foreach (MeshRenderer r in visual.GetComponentsInChildren<MeshRenderer>(true))
            {
                int count = Math.Max(1, r.sharedMaterials.Length);
                Material[] mats = new Material[count];
                for (int i = 0; i < count; i++) mats[i] = matHielo;
                Undo.RecordObject(r, "Asignar Mat_Hechizo_Hielo_Fixed");
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
                EditorUtility.SetDirty(r);
            }

            if (rendRaiz != null && rendRaiz.enabled)
            {
                Undo.RecordObject(rendRaiz, "Ocultar esfera provisional");
                rendRaiz.enabled = false;
                EditorUtility.SetDirty(rendRaiz);
            }
        }

        // Calcula el centro geométrico real (Renderer.bounds.center) en espacio local del proyectil.
        Vector3 centroLocalReal = Vector3.zero;
        Bounds boundsReales;
        if (visual != null && ObtenerBoundsDeMalla(visual, out boundsReales))
        {
            centroLocalReal = raiz.transform.InverseTransformPoint(boundsReales.center);
        }

        // Núcleo interior brillante centrado en el Bounds.center real (escala 0.22f, sin collider).
        GameObject nucleo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Undo.RegisterCreatedObjectUndo(nucleo, "Crear núcleo brillante de hielo");
        Undo.SetTransformParent(nucleo.transform, raiz.transform, "Agregar núcleo brillante");
        nucleo.name = NombreNucleo;
        nucleo.transform.localPosition = centroLocalReal;
        nucleo.transform.localRotation = Quaternion.identity;
        nucleo.transform.localScale = Vector3.one * 0.22f;
        Collider colNucleo = nucleo.GetComponent<Collider>();
        if (colNucleo != null) Undo.DestroyObjectImmediate(colNucleo);
        MeshRenderer rendNucleo = nucleo.GetComponent<MeshRenderer>();
        if (rendNucleo != null)
        {
            rendNucleo.sharedMaterial = matNucleo;
            rendNucleo.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // Elimina/desactiva colliders en hijos visuales (conserva solo el SphereCollider trigger raíz).
        Collider[] colliders = raiz.GetComponentsInChildren<Collider>(true);
        foreach (Collider col in colliders)
        {
            if (col.gameObject == raiz) continue;
            if (!PrefabUtility.IsPartOfPrefabInstance(col)) Undo.DestroyObjectImmediate(col);
            else if (col.enabled) { Undo.RecordObject(col, "Desactivar collider hijo"); col.enabled = false; EditorUtility.SetDirty(col); }
        }

        // Point Light azul hielo (#5CE1FF, rango 4.5m, intensidad 2.2f) centrada en el Bounds.center real.
        Color colorLuzHielo;
        if (!ColorUtility.TryParseHtmlString("#5CE1FF", out colorLuzHielo))
        {
            colorLuzHielo = new Color(0.361f, 0.882f, 1f, 1f);
        }

        GameObject luzObj = new GameObject(NombreLuz);
        Undo.RegisterCreatedObjectUndo(luzObj, "Crear Point Light de hielo");
        Undo.SetTransformParent(luzObj.transform, raiz.transform, "Agregar Point Light de hielo");
        luzObj.transform.localPosition = centroLocalReal;
        Light luz = luzObj.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = colorLuzHielo;
        luz.range = 4.5f;
        luz.intensity = 2.2f;

        Material matParticula = AssetDatabase.GetBuiltinExtraResource<Material>("Default-ParticleSystem.mat")
            ?? AssetDatabase.GetBuiltinExtraResource<Material>("Default-Particle.mat");

        // TrailRenderer corto (time = 0.25s) con degradado a transparente.
        TrailRenderer trail = raiz.GetComponent<TrailRenderer>();
        if (trail == null) trail = Undo.AddComponent<TrailRenderer>(raiz);
        trail.time = 0.25f;
        trail.startWidth = 0.24f;
        trail.endWidth = 0.02f;
        if (matParticula != null) trail.sharedMaterial = matParticula;
        Gradient gradTrail = new Gradient();
        gradTrail.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.82f, 0.97f, 1f), 0f),
                new GradientColorKey(colorLuzHielo, 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.85f, 0f),
                new GradientAlphaKey(0f, 1f)
            });
        trail.colorGradient = gradTrail;

        // ParticleSystem en World Space con destellos nítidos de escarcha celeste (Rate over Time = 40).
        GameObject psObj = new GameObject(NombreParticulas);
        Undo.RegisterCreatedObjectUndo(psObj, "Crear partículas de escarcha celeste");
        Undo.SetTransformParent(psObj.transform, raiz.transform, "Agregar partículas de escarcha");
        psObj.transform.localPosition = Vector3.zero;

        ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = true;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.48f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 1.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.10f);
        main.startColor = new ParticleSystem.MinMaxGradient(Color.white, colorLuzHielo);
        main.maxParticles = 100;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 40f;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.22f;

        ParticleSystem.ColorOverLifetimeModule colLife = ps.colorOverLifetime;
        colLife.enabled = true;
        Gradient gradPs = new Gradient();
        gradPs.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(colorLuzHielo, 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0f, 1f)
            });
        colLife.color = new ParticleSystem.MinMaxGradient(gradPs);

        ParticleSystemRenderer rendPs = psObj.GetComponent<ParticleSystemRenderer>();
        if (rendPs != null && matParticula != null) rendPs.sharedMaterial = matParticula;

        // Script de rotación continua sobre los 3 ejes (180, 340, 110).
        HechizoHieloVisual anim = raiz.GetComponent<HechizoHieloVisual>();
        if (anim == null) anim = Undo.AddComponent<HechizoHieloVisual>(raiz);
        anim.velocidadRotacion = new Vector3(180f, 340f, 110f);
        anim.particulasEscarcha = ps;
        EditorUtility.SetDirty(anim);
    }

    private static Material CrearMaterialHechizoHielo(string rutaModeloGlb)
    {
        Texture texturaBase = null;
        Texture texturaNormal = null;

        UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(rutaModeloGlb);
        foreach (UnityEngine.Object sub in subAssets)
        {
            if (sub is Material orig)
            {
                if (orig.HasProperty("_BaseMap")) texturaBase = orig.GetTexture("_BaseMap");
                else if (orig.HasProperty("baseColorTexture")) texturaBase = orig.GetTexture("baseColorTexture");
                else if (orig.mainTexture != null) texturaBase = orig.mainTexture;

                if (orig.HasProperty("_BumpMap")) texturaNormal = orig.GetTexture("_BumpMap");
                else if (orig.HasProperty("normalTexture")) texturaNormal = orig.GetTexture("normalTexture");
                break;
            }
        }

        Shader shaderUrp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(shaderUrp);
        mat.name = "Mat_Hechizo_Hielo_Fixed";

        // Modo Opaque URP Lit sin emisión uniforme para que luces y sombras marquen todo el relieve 3D.
        Color baseHielo = texturaBase != null
            ? Color.white
            : new Color(0.243f, 0.659f, 0.878f, 1f);

        if (texturaBase != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", texturaBase);
        if (texturaNormal != null && mat.HasProperty("_BumpMap"))
        {
            mat.SetTexture("_BumpMap", texturaNormal);
            mat.EnableKeyword("_NORMALMAP");
        }
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseHielo);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseHielo);

        mat.DisableKeyword("_EMISSION");
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);

        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.65f);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.65f);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.12f);

        GuardarMaterial(mat, RutaMaterialHielo);
        return AssetDatabase.LoadAssetAtPath<Material>(RutaMaterialHielo) ?? mat;
    }

    private static Material CrearMaterialNucleoHielo()
    {
        Shader shaderUrp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(shaderUrp);
        mat.name = "Mat_Nucleo_Hielo";

        Color core;
        if (!ColorUtility.TryParseHtmlString("#5CE1FF", out core))
        {
            core = new Color(0.361f, 0.882f, 1f, 1f);
        }
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", core);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", core);
        mat.EnableKeyword("_EMISSION");
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", core * 1.6f);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.85f);

        GuardarMaterial(mat, RutaMaterialNucleo);
        return AssetDatabase.LoadAssetAtPath<Material>(RutaMaterialNucleo) ?? mat;
    }

    private static void GuardarMaterial(Material mat, string ruta)
    {
        if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(ruta) != null)
        {
            AssetDatabase.DeleteAsset(ruta);
        }
        AssetDatabase.CreateAsset(mat, ruta);
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
    }

    private static Transform BuscarEnEscena(Scene escena, string nombre)
    {
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            Transform[] todos = raiz.GetComponentsInChildren<Transform>(true);
            foreach (Transform t in todos)
            {
                if (t.name == nombre) return t;
            }
        }
        return null;
    }

    private static bool ObtenerBoundsDeMalla(GameObject objeto, out Bounds bounds)
    {
        Renderer[] renderers = objeto.GetComponentsInChildren<Renderer>(true);
        bool encontro = false;
        bounds = new Bounds();
        foreach (Renderer r in renderers)
        {
            MeshFilter mf = r.GetComponent<MeshFilter>();
            SkinnedMeshRenderer smr = r as SkinnedMeshRenderer;
            bool tieneMalla = (mf != null && mf.sharedMesh != null) || (smr != null && smr.sharedMesh != null);
            if (!tieneMalla || r.bounds.size.sqrMagnitude <= 0.000001f) continue;

            if (!encontro) { bounds = r.bounds; encontro = true; }
            else { bounds.Encapsulate(r.bounds); }
        }
        return encontro;
    }
}
