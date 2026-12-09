using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SetupHechizoZona2
{
    private const string RutaCristalMagico = "Assets/Art/Environment/Zona2_Bosque/Cristal_Magico.fbx";
    private const string RutaMaterialPlantas = "Assets/Art/Environment/Zona2_Bosque/Mat_Hechizo_Plantas_Fixed.mat";
    private const string RutaMaterialNucleo = "Assets/Art/Environment/Zona2_Bosque/Mat_Nucleo_Plantas.mat";
    private const string RutaPrefabProyectil = "Assets/Prefabs/Proyectil_Hechizo_Zona2.prefab";

    private const string NombreLuz = "LuzElementalZona2";
    private const string NombreNucleo = "NucleoBrillantePlantas";
    private const string NombreParticulas = "ParticulasElementalesZona2";
    private const string NombreVisual = "HechizoZona2_Visual";

    [MenuItem("Elowen/Configurar Hechizo Zona 2")]
    private static void ConfigurarHechizoZona2()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog(
                "Configurar Hechizo Zona 2",
                "Detén Play Mode antes de configurar el hechizo de la Zona 2.",
                "Aceptar");
            return;
        }

        Scene escena = SceneManager.GetActiveScene();
        if (!escena.IsValid() || escena.name != "SampleScene")
        {
            EditorUtility.DisplayDialog(
                "Configurar Hechizo Zona 2",
                "Abre SampleScene y déjala como escena activa antes de continuar.",
                "Aceptar");
            return;
        }

        Transform hechizoEscena = BuscarEnEscena(escena, "HechizoPlantas");
        GameObject modeloCristal = AssetDatabase.LoadAssetAtPath<GameObject>(RutaCristalMagico);

        Undo.IncrementCurrentGroup();
        int grupoUndo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Configurar visuales de Hechizo de Plantas (Zona 2)");

        try
        {
            Material matPlantas = CrearMaterialHechizoPlantas(hechizoEscena, modeloCristal);
            Material matNucleo = CrearMaterialNucleoPlantas();

            if (hechizoEscena != null)
            {
                AplicarVisualPlantas(hechizoEscena.gameObject, modeloCristal, matPlantas, matNucleo, false, escena);
                EditorUtility.SetDirty(hechizoEscena.gameObject);
            }

            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            {
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            }

            GameObject tempPrefab = new GameObject("Proyectil_Hechizo_Zona2");
            try
            {
                SphereCollider trigger = tempPrefab.AddComponent<SphereCollider>();
                trigger.isTrigger = true;
                trigger.radius = 0.35f;

                AplicarVisualPlantas(tempPrefab, modeloCristal, matPlantas, matNucleo, true, escena);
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
            Debug.Log("Hechizo de Plantas (Zona 2) actualizado con relieve 3D, núcleo brillante y luz proyectada.");
        }
        catch (Exception excepcion)
        {
            Undo.RevertAllDownToGroup(grupoUndo);
            Debug.LogException(excepcion);
            EditorUtility.DisplayDialog(
                "No se pudo configurar el Hechizo Zona 2",
                "Se revirtieron los cambios. Revisa la Consola para ver el error.",
                "Aceptar");
        }
    }

    private static void AplicarVisualPlantas(
        GameObject raiz,
        GameObject modeloCristal,
        Material matPlantas,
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
                || hijo.name == NombreVisual)
            {
                Undo.DestroyObjectImmediate(hijo.gameObject);
            }
        }

        MeshRenderer rendRaiz = raiz.GetComponent<MeshRenderer>();
        bool tieneHijosVisuales = false;
        foreach (MeshRenderer r in raiz.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r.gameObject != raiz)
            {
                tieneHijosVisuales = true;
                break;
            }
        }

        if (!tieneHijosVisuales && modeloCristal != null)
        {
            GameObject visual = PrefabUtility.InstantiatePrefab(modeloCristal, escena) as GameObject;
            if (visual != null)
            {
                Undo.RegisterCreatedObjectUndo(visual, "Crear visual Hechizo Plantas");
                Undo.SetTransformParent(visual.transform, raiz.transform, "Agregar visual Hechizo Plantas");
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
                        float objetivo = esPrefabNuevo ? 0.55f : 0.75f;
                        visual.transform.localScale *= (objetivo / maxDim);
                    }
                    if (ObtenerBoundsDeMalla(visual, out b))
                    {
                        visual.transform.position += (raiz.transform.position - b.center);
                    }
                }

                if (rendRaiz != null && rendRaiz.enabled)
                {
                    Undo.RecordObject(rendRaiz, "Ocultar esfera provisional");
                    rendRaiz.enabled = false;
                }
            }
        }
        else if (rendRaiz != null && !tieneHijosVisuales)
        {
            Undo.RecordObject(rendRaiz, "Aplicar material de plantas");
            rendRaiz.sharedMaterial = matPlantas;
        }

        List<Transform> hijosRotacionOpuesta = new List<Transform>();
        Bounds boundsReales = new Bounds();
        bool tieneBoundsReales = false;
        foreach (MeshRenderer r in raiz.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r.gameObject == raiz && tieneHijosVisuales) continue;
            if (r.gameObject.name == NombreNucleo) continue;

            int count = Math.Max(1, r.sharedMaterials.Length);
            Material[] mats = new Material[count];
            for (int i = 0; i < count; i++) mats[i] = matPlantas;
            Undo.RecordObject(r, "Asignar Mat_Hechizo_Plantas_Fixed");
            r.sharedMaterials = mats;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            r.receiveShadows = true;
            EditorUtility.SetDirty(r);

            if (r.bounds.size.sqrMagnitude > 0.000001f)
            {
                if (!tieneBoundsReales) { boundsReales = r.bounds; tieneBoundsReales = true; }
                else { boundsReales.Encapsulate(r.bounds); }
            }

            if (r.transform != raiz.transform)
            {
                hijosRotacionOpuesta.Add(r.transform);
            }
        }

        Vector3 centroLocalReal = tieneBoundsReales
            ? raiz.transform.InverseTransformPoint(boundsReales.center)
            : Vector3.zero;

        // Núcleo interior brillante centrado en el Bounds.center real (escala 0.22f, sin collider).
        GameObject nucleo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Undo.RegisterCreatedObjectUndo(nucleo, "Crear núcleo brillante de plantas");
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
        foreach (Collider col in raiz.GetComponentsInChildren<Collider>(true))
        {
            if (col.gameObject == raiz) continue;
            if (!PrefabUtility.IsPartOfPrefabInstance(col)) Undo.DestroyObjectImmediate(col);
            else if (col.enabled) { Undo.RecordObject(col, "Desactivar collider hijo"); col.enabled = false; EditorUtility.SetDirty(col); }
        }

        // Point Light verde esmeralda (#4DFF79, rango 4.5m, intensidad 2.2f) centrada en el Bounds.center real.
        Color colorEsmeralda;
        if (!ColorUtility.TryParseHtmlString("#4DFF79", out colorEsmeralda))
        {
            colorEsmeralda = new Color(0.302f, 1f, 0.475f, 1f);
        }

        GameObject luzObj = new GameObject(NombreLuz);
        Undo.RegisterCreatedObjectUndo(luzObj, "Crear Point Light esmeralda");
        Undo.SetTransformParent(luzObj.transform, raiz.transform, "Agregar Point Light esmeralda");
        luzObj.transform.localPosition = centroLocalReal;
        Light luz = luzObj.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = colorEsmeralda;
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
                new GradientColorKey(new Color(0.95f, 0.94f, 0.50f), 0f),
                new GradientColorKey(colorEsmeralda, 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.85f, 0f),
                new GradientAlphaKey(0f, 1f)
            });
        trail.colorGradient = gradTrail;

        // ParticleSystem en World Space con esporas/chispas verde dorado (Rate over Time = 40).
        GameObject psObj = new GameObject(NombreParticulas);
        Undo.RegisterCreatedObjectUndo(psObj, "Crear esporas verde dorado");
        Undo.SetTransformParent(psObj.transform, raiz.transform, "Agregar esporas verde dorado");
        psObj.transform.localPosition = Vector3.zero;

        ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = true;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.48f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 1.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.10f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.88f, 0.40f, 1f),
            colorEsmeralda);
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
                new GradientColorKey(new Color(1f, 0.90f, 0.45f), 0f),
                new GradientColorKey(colorEsmeralda, 1f)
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
        HechizoZona2Visual anim = raiz.GetComponent<HechizoZona2Visual>();
        if (anim == null) anim = Undo.AddComponent<HechizoZona2Visual>(raiz);
        anim.velocidadRotacion = new Vector3(180f, 340f, 110f);
        anim.frecuenciaPulso = 10f;
        anim.amplitudPulso = 0.06f;
        anim.hijosContraRotacion = hijosRotacionOpuesta.ToArray();
        anim.particulasElementales = ps;
        EditorUtility.SetDirty(anim);
    }

    private static Material CrearMaterialHechizoPlantas(Transform hechizoEscena, GameObject modeloCristal)
    {
        Texture texturaBase = null;
        Texture texturaNormal = null;

        Renderer refRend = hechizoEscena != null ? hechizoEscena.GetComponentInChildren<Renderer>(true) : null;
        if (refRend == null && modeloCristal != null)
        {
            refRend = modeloCristal.GetComponentInChildren<Renderer>(true);
        }
        if (refRend != null && refRend.sharedMaterial != null)
        {
            Material orig = refRend.sharedMaterial;
            if (orig.HasProperty("_BaseMap")) texturaBase = orig.GetTexture("_BaseMap");
            else if (orig.HasProperty("baseColorTexture")) texturaBase = orig.GetTexture("baseColorTexture");
            else if (orig.mainTexture != null) texturaBase = orig.mainTexture;

            if (orig.HasProperty("_BumpMap")) texturaNormal = orig.GetTexture("_BumpMap");
            else if (orig.HasProperty("normalTexture")) texturaNormal = orig.GetTexture("normalTexture");
        }

        Shader shaderUrp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(shaderUrp);
        mat.name = "Mat_Hechizo_Plantas_Fixed";

        // Modo Opaque URP Lit sin emisión uniforme para que luces y sombras marquen cada hoja y enredadera.
        Color basePlantas = texturaBase != null
            ? Color.white
            : new Color(0.180f, 0.588f, 0.282f, 1f);

        if (texturaBase != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", texturaBase);
        if (texturaNormal != null && mat.HasProperty("_BumpMap"))
        {
            mat.SetTexture("_BumpMap", texturaNormal);
            mat.EnableKeyword("_NORMALMAP");
        }
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", basePlantas);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", basePlantas);

        mat.DisableKeyword("_EMISSION");
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);

        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.65f);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.65f);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.08f);

        GuardarMaterial(mat, RutaMaterialPlantas);
        return AssetDatabase.LoadAssetAtPath<Material>(RutaMaterialPlantas) ?? mat;
    }

    private static Material CrearMaterialNucleoPlantas()
    {
        Shader shaderUrp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(shaderUrp);
        mat.name = "Mat_Nucleo_Plantas";

        Color core;
        if (!ColorUtility.TryParseHtmlString("#4DFF79", out core))
        {
            core = new Color(0.302f, 1f, 0.475f, 1f);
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
