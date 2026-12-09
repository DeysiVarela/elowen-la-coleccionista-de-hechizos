using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SetupCombateYEnemigos
{
    private const string RutaModeloOrco = "Assets/Models/Orco_Enemigo.glb";
    private const string RutaModeloParca = "Assets/Models/Parca_Enemigo.glb";
    private const string NombreOrco = "Enemigo_OrcoGuerrero";
    private const string NombreParca = "Enemigo_ParcaSombria";

    [MenuItem("Elowen/Configurar Combate y Enemigos")]
    public static void ConfigurarCombateYEnemigos()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog(
                "Configurar Combate y Enemigos",
                "Detén Play Mode antes de ejecutar esta configuración.",
                "Aceptar");
            return;
        }

        Scene escena = SceneManager.GetActiveScene();
        if (!escena.IsValid() || escena.name != "SampleScene")
        {
            escena = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        }

        Undo.IncrementCurrentGroup();
        int grupoUndo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Configurar Combate Elemental y Enemigos");

        try
        {
            ConfigurarJugador(escena);
            InstanciarOrcoZona2(escena);
            InstanciarParcaZona3(escena);
            EquilibrarAudioEscena(escena);

            EditorSceneManager.MarkSceneDirty(escena);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(escena))
            {
                throw new InvalidOperationException("Unity no pudo guardar SampleScene.unity.");
            }

            Undo.CollapseUndoOperations(grupoUndo);
            Debug.Log("Sistema de combate elemental (Fuego/Viento + HUD + Salud) y enemigos (Orco Guerrero y La Parca Sombría) configurados en SampleScene.");
        }
        catch (Exception ex)
        {
            Undo.RevertAllDownToGroup(grupoUndo);
            Debug.LogException(ex);
        }
    }

    private static void ConfigurarJugador(Scene escena)
    {
        GameObject playerObj = null;
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
            {
                if (t.CompareTag("Player") || t.name == "Player")
                {
                    playerObj = t.gameObject;
                    break;
                }
            }
            if (playerObj != null) break;
        }

        if (playerObj == null)
        {
            Debug.LogWarning("No se encontró Player en SampleScene.");
            return;
        }

        PlayerSpells spells = playerObj.GetComponent<PlayerSpells>();
        if (spells == null) spells = Undo.AddComponent<PlayerSpells>(playerObj);
        Undo.RecordObject(spells, "Configurar hechizos iniciales Fuego y Viento");
        spells.hasFire = true;
        spells.hasWind = true;
        spells.activeSpell = SpellType.Fire;
        EditorUtility.SetDirty(spells);

        JugadorSalud salud = playerObj.GetComponent<JugadorSalud>();
        if (salud == null) salud = Undo.AddComponent<JugadorSalud>(playerObj);
        Undo.RecordObject(salud, "Configurar salud de Elowen");
        salud.vidaMaxima = 100f;
        salud.vidaActual = 100f;
        EditorUtility.SetDirty(salud);

        CombateElementalJugador combate = playerObj.GetComponent<CombateElementalJugador>();
        if (combate == null) combate = Undo.AddComponent<CombateElementalJugador>(playerObj);
        EditorUtility.SetDirty(combate);
    }

    private static void InstanciarOrcoZona2(Scene escena)
    {
        EliminarSiExiste(escena, NombreOrco);

        GameObject modeloOrco = AssetDatabase.LoadAssetAtPath<GameObject>(RutaModeloOrco);
        if (modeloOrco == null)
        {
            Debug.LogWarning("No se encontró el modelo del Orco en " + RutaModeloOrco);
            return;
        }

        float zOrco = 55.5f;
        float ySuelo = 0.0f;
        Transform arcoZ2 = BuscarEnEscena(escena, "Arco_Ruinas_EntradaZona2");
        if (arcoZ2 != null)
        {
            zOrco = arcoZ2.position.z + 7.5f;
        }

        GameObject orcoRaiz = new GameObject(NombreOrco);
        Undo.RegisterCreatedObjectUndo(orcoRaiz, "Crear Orco Guerrero");
        orcoRaiz.transform.position = new Vector3(0f, ySuelo, zOrco);
        orcoRaiz.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // Mirando hacia donde llega Elowen (-Z)

        GameObject visual = PrefabUtility.InstantiatePrefab(modeloOrco, escena) as GameObject;
        if (visual != null)
        {
            Undo.RegisterCreatedObjectUndo(visual, "Instanciar malla Orco");
            Undo.SetTransformParent(visual.transform, orcoRaiz.transform, "Emparentar Orco");
            visual.name = "Visual_Orco";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;

            LimpiarCollidersHijos(visual);
            NormalizarAlturaYApoyo(visual, orcoRaiz.transform, 2.15f, ySuelo);
        }

        CapsuleCollider cap = Undo.AddComponent<CapsuleCollider>(orcoRaiz);
        cap.isTrigger = false;
        cap.radius = 0.58f;
        cap.height = 2.15f;
        cap.center = new Vector3(0f, 1.08f, 0f);

        EnemigoOrcoIA ia = Undo.AddComponent<EnemigoOrcoIA>(orcoRaiz);
        ia.vidaMaxima = 120f;
        ia.alturaBarraVida = 2.55f;
        EditorUtility.SetDirty(ia);
    }

    private static void InstanciarParcaZona3(Scene escena)
    {
        EliminarSiExiste(escena, NombreParca);

        GameObject modeloParca = AssetDatabase.LoadAssetAtPath<GameObject>(RutaModeloParca);
        if (modeloParca == null)
        {
            Debug.LogWarning("No se encontró el modelo de la Parca en " + RutaModeloParca);
            return;
        }

        float zParca = 112.0f;
        float ySueloZ3 = 2.44f;

        Transform pisoZ3 = BuscarEnEscena(escena, "PisoSombrioZona3");
        if (pisoZ3 != null && ObtenerBoundsDeMalla(pisoZ3.gameObject, out Bounds bPiso))
        {
            ySueloZ3 = bPiso.max.y;
        }

        Transform barreraZ3 = BuscarEnEscena(escena, "BarreraSombras");
        if (barreraZ3 != null)
        {
            zParca = barreraZ3.position.z - 8.5f;
        }

        float yFlotacion = ySueloZ3 + 0.55f;

        GameObject parcaRaiz = new GameObject(NombreParca);
        Undo.RegisterCreatedObjectUndo(parcaRaiz, "Crear La Parca Sombría");
        parcaRaiz.transform.position = new Vector3(0f, yFlotacion, zParca);
        parcaRaiz.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // Mirando hacia donde llega Elowen (-Z)

        GameObject visual = PrefabUtility.InstantiatePrefab(modeloParca, escena) as GameObject;
        if (visual != null)
        {
            Undo.RegisterCreatedObjectUndo(visual, "Instanciar malla Parca");
            Undo.SetTransformParent(visual.transform, parcaRaiz.transform, "Emparentar Parca");
            visual.name = "Visual_Parca";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;

            LimpiarCollidersHijos(visual);
            NormalizarAlturaYApoyo(visual, parcaRaiz.transform, 2.35f, yFlotacion);
        }

        CapsuleCollider cap = Undo.AddComponent<CapsuleCollider>(parcaRaiz);
        cap.isTrigger = false;
        cap.radius = 0.55f;
        cap.height = 2.35f;
        cap.center = new Vector3(0f, 1.18f, 0f);

        // Point Light violeta (#9B30FF)
        GameObject luzObj = new GameObject("LuzEspectral_Parca");
        Undo.RegisterCreatedObjectUndo(luzObj, "Crear luz violeta de la Parca");
        Undo.SetTransformParent(luzObj.transform, parcaRaiz.transform, "Emparentar luz Parca");
        luzObj.transform.localPosition = new Vector3(0f, 1.55f, 0.35f);
        Light luz = luzObj.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = new Color(0.608f, 0.188f, 1f, 1f); // #9B30FF
        luz.intensity = 3.2f;
        luz.range = 8.0f;

        // Partículas espectrales moradas en la base y manos
        CrearParticulasEspectrales(parcaRaiz.transform, "ParticulasBase_Parca", new Vector3(0f, 0.25f, 0f), 0.55f, 26f);
        CrearParticulasEspectrales(parcaRaiz.transform, "ParticulasManoIzq_Parca", new Vector3(-0.55f, 1.35f, 0.25f), 0.18f, 12f);
        CrearParticulasEspectrales(parcaRaiz.transform, "ParticulasManoDer_Parca", new Vector3(0.55f, 1.35f, 0.25f), 0.18f, 12f);

        EnemigoParcaIA ia = Undo.AddComponent<EnemigoParcaIA>(parcaRaiz);
        ia.vidaMaxima = 140f;
        ia.alturaBarraVida = 2.85f;
        EditorUtility.SetDirty(ia);
    }

    private static void CrearParticulasEspectrales(Transform padre, string nombre, Vector3 localPos, float radio, float rate)
    {
        GameObject psObj = new GameObject(nombre);
        Undo.RegisterCreatedObjectUndo(psObj, "Crear " + nombre);
        Undo.SetTransformParent(psObj.transform, padre, "Emparentar " + nombre);
        psObj.transform.localPosition = localPos;
        psObj.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

        ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.75f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.24f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.61f, 0.19f, 1f, 0.85f),
            new Color(0.24f, 0.04f, 0.45f, 0.65f));
        main.maxParticles = 60;

        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = rate;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = radio;

        ParticleSystemRenderer rend = psObj.GetComponent<ParticleSystemRenderer>();
        Material matPs = AssetDatabase.GetBuiltinExtraResource<Material>("Default-ParticleSystem.mat")
            ?? AssetDatabase.GetBuiltinExtraResource<Material>("Default-Particle.mat");
        if (rend != null && matPs != null) rend.sharedMaterial = matPs;
    }

    private static void NormalizarAlturaYApoyo(GameObject visual, Transform raiz, float alturaDeseada, float yBaseObjetivo)
    {
        if (!ObtenerBoundsDeMalla(visual, out Bounds b) || b.size.y < 0.001f) return;

        float factor = alturaDeseada / b.size.y;
        visual.transform.localScale *= factor;

        if (ObtenerBoundsDeMalla(visual, out b))
        {
            Vector3 offsetMundo = new Vector3(
                raiz.position.x - b.center.x,
                yBaseObjetivo - b.min.y,
                raiz.position.z - b.center.z);
            visual.transform.position += offsetMundo;
        }
    }

    private static void LimpiarCollidersHijos(GameObject obj)
    {
        foreach (Collider c in obj.GetComponentsInChildren<Collider>(true))
        {
            if (c == null) continue;
            if (!PrefabUtility.IsPartOfPrefabInstance(c))
            {
                Undo.DestroyObjectImmediate(c);
            }
            else
            {
                c.enabled = false;
            }
        }
    }

    private static void EquilibrarAudioEscena(Scene escena)
    {
        // 1. Limpia AudioSource vacío en Agua y vuelve espacial (3D) el sonido del río para que solo suene cerca del agua.
        Transform agua = BuscarEnEscena(escena, "Agua");
        if (agua != null)
        {
            AudioSource[] fuentes = agua.GetComponents<AudioSource>();
            foreach (AudioSource a in fuentes)
            {
                if (a == null) continue;
                if (a.clip == null && a.resource == null)
                {
                    Undo.DestroyObjectImmediate(a);
                }
                else
                {
                    Undo.RecordObject(a, "Ajustar audio 3D del río");
                    a.spatialBlend = 1.0f;
                    a.minDistance = 3f;
                    a.maxDistance = 16f;
                    a.rolloffMode = AudioRolloffMode.Linear;
                    a.volume = 0.40f;
                    EditorUtility.SetDirty(a);
                }
            }
        }

        // 2. Evita que el sonido de victoria en Meta suene al iniciar la escena (PlayOnAwake = false).
        Transform meta = BuscarEnEscena(escena, "Meta");
        if (meta != null)
        {
            AudioSource fuenteMeta = meta.GetComponent<AudioSource>();
            if (fuenteMeta != null && fuenteMeta.playOnAwake)
            {
                Undo.RecordObject(fuenteMeta, "Desactivar PlayOnAwake en audio de Meta");
                fuenteMeta.playOnAwake = false;
                EditorUtility.SetDirty(fuenteMeta);
            }
        }
    }

    private static void EliminarSiExiste(Scene escena, string nombre)
    {
        Transform existente = BuscarEnEscena(escena, nombre);
        if (existente != null)
        {
            Undo.DestroyObjectImmediate(existente.gameObject);
        }
    }

    private static Transform BuscarEnEscena(Scene escena, string nombre)
    {
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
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
