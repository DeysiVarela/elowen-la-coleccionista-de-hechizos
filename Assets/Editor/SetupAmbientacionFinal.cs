using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class SetupAmbientacionFinal
{
    private const string RutaArcoRuinas = "Assets/Art/Environment/Zona2_Bosque/Arco_Ruinas.fbx";
    private const string RutaTexRioOndas = "Assets/Art/Environment/Tex_Rio_Ondas.png";
    private const string RutaMatRioFluido = "Assets/Art/Environment/Mat_Rio_Fluido.mat";
    private const string RutaTexMuroEnredaderas = "Assets/Art/Environment/Tex_Muro_Enredaderas.png";
    private const string RutaMatMuroEnredaderas = "Assets/Art/Environment/Mat_Muro_Enredaderas.mat";
    private const string RutaTexPortalVortice = "Assets/Art/Environment/Tex_Portal_Vortice.png";
    private const string RutaMatPortalVortice = "Assets/Art/Environment/Mat_Portal_Vortice.mat";
    private const string PrefijoTorre = "TorreSetup_";
    private const string PrefijoEspuma = "EspumaFuente_";
    private const string NombrePortalZona2 = "TorreSetup_PortalZona2";
    private const string NombreMitadTrasera = "TorreSetup_MitadTrasera";

    [MenuItem("Elowen/Configurar Torre, Colisiones, Viento y Agua")]
    private static void ConfigurarAmbientacionFinal()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog(
                "Configurar Ambientación Final",
                "Detén Play Mode antes de ejecutar esta configuración.",
                "Aceptar");
            return;
        }

        Scene escena = SceneManager.GetActiveScene();
        if (!escena.IsValid() || escena.name != "SampleScene")
        {
            EditorUtility.DisplayDialog(
                "Configurar Ambientación Final",
                "Abre SampleScene y déjala como escena activa antes de continuar.",
                "Aceptar");
            return;
        }

        Undo.IncrementCurrentGroup();
        int grupoUndo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Configurar Torre Bidireccional, Colisiones, Viento y Agua");

        try
        {
            ConfigurarTorreYPortalBidireccional(escena);
            RestaurarParedesOriginales(escena);
            ConfigurarAudioProcedural(escena);
            int collidersAsegurados = AsegurarColisionesSolidasEntorno(escena);
            int arbolesConViento = AplicarVientoAArboles(escena);
            int aguasAnimadas = ConfigurarAguaYFuentes(escena);

            EditorSceneManager.MarkSceneDirty(escena);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(escena))
            {
                throw new InvalidOperationException("Unity no pudo guardar SampleScene.");
            }

            Undo.CollapseUndoOperations(grupoUndo);
            Debug.Log(
                "Ambientación final actualizada: portal bidireccional contenido, HechizoPlantas alineado, audio procedural configurado, "
                + collidersAsegurados + " mallas/objetos con collider sólido, "
                + arbolesConViento + " árboles con viento, "
                + aguasAnimadas + " aguas/fuentes animadas.");
        }
        catch (Exception excepcion)
        {
            Undo.RevertAllDownToGroup(grupoUndo);
            Debug.LogException(excepcion);
            EditorUtility.DisplayDialog(
                "Error en Ambientación Final",
                "Se revirtieron los cambios. Revisa la Consola para ver el detalle.",
                "Aceptar");
        }
    }

    private static void ConfigurarTorreYPortalBidireccional(Scene escena)
    {
        // 1. Ajusta CharacterController del jugador para trepar rocas/escalones y verifica capa física.
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            foreach (CharacterController cc in raiz.GetComponentsInChildren<CharacterController>(true))
            {
                if (cc == null) continue;
                Undo.RecordObject(cc, "Ajustar CharacterController para trepar y colisionar");
                cc.stepOffset = Mathf.Max(cc.stepOffset, 0.55f);
                cc.slopeLimit = Mathf.Max(cc.slopeLimit, 55f);
                EditorUtility.SetDirty(cc);

                // Asegura que la capa de Elowen colisione con Default (capa 0).
                Physics.IgnoreLayerCollision(cc.gameObject.layer, 0, false);
            }
        }

        // Elimina cualquier portal anterior de Zona 1 o Zona 2 para recrearlos limpios.
        Transform portalZ1Anterior = BuscarEnEscena(escena, PrefijoTorre + "PortalZona1");
        if (portalZ1Anterior != null)
        {
            Undo.DestroyObjectImmediate(portalZ1Anterior.gameObject);
        }

        Transform portalZ2Anterior = BuscarEnEscena(escena, NombrePortalZona2);
        if (portalZ2Anterior != null)
        {
            Undo.DestroyObjectImmediate(portalZ2Anterior.gameObject);
        }

        Transform torre = BuscarEnEscenaPorSubcadena(escena, "Torre_Antigua");
        if (torre == null)
        {
            Debug.LogWarning("No se encontró Torre_Antigua en SampleScene; se omitió el portal de torre.");
            return;
        }

        // Elimina bloques negros anteriores y auxiliares previos en la torre.
        for (int i = torre.childCount - 1; i >= 0; i--)
        {
            Transform hijo = torre.GetChild(i);
            if (hijo.name.StartsWith(PrefijoTorre, StringComparison.Ordinal))
            {
                Undo.DestroyObjectImmediate(hijo.gameObject);
            }
        }

        // 2. Configura los materiales de Torre_Antigua a Render Face = Both (doble cara, _Cull = 0)
        // para que nunca se vea hueca ni cortada por detrás (sin necesitar bloque negro).
        foreach (MeshRenderer mr in torre.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (mr == null) continue;
            foreach (Material mat in mr.sharedMaterials)
            {
                if (mat == null) continue;
                Undo.RecordObject(mat, "Configurar Render Face Both en material de Torre_Antigua");
                if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
                if (mat.HasProperty("_DoubleSidedEnable")) mat.SetFloat("_DoubleSidedEnable", 1f);
                EditorUtility.SetDirty(mat);
            }
        }

        // Elimina mitad trasera previa si existe como hermana de la torre.
        Transform mitadTraseraAnterior = BuscarEnEscena(escena, NombreMitadTrasera);
        if (mitadTraseraAnterior != null)
        {
            Undo.DestroyObjectImmediate(mitadTraseraAnterior.gameObject);
        }

        // 3. Añade MeshCollider cóncavo (convex = false) a los MeshFilter de la torre/rocas.
        foreach (MeshFilter mf in torre.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf == null || mf.sharedMesh == null) continue;
            MeshCollider mc = mf.gameObject.GetComponent<MeshCollider>();
            if (mc == null) mc = Undo.AddComponent<MeshCollider>(mf.gameObject);
            mc.sharedMesh = mf.sharedMesh;
            mc.convex = false;
            mc.enabled = true;
            EditorUtility.SetDirty(mc);
        }

        Bounds boundsTorre;
        if (!ObtenerBoundsDeMalla(torre.gameObject, out boundsTorre))
        {
            return;
        }

        Transform spawn = BuscarEnEscena(escena, "SpawnPoint");
        Vector3 dirHaciaFrente = spawn != null
            ? (spawn.position - boundsTorre.center)
            : Vector3.forward;
        dirHaciaFrente.y = 0f;
        if (dirHaciaFrente.sqrMagnitude < 0.01f) dirHaciaFrente = Vector3.forward;
        dirHaciaFrente.Normalize();

        float radioHorizontal = Mathf.Min(boundsTorre.extents.x, boundsTorre.extents.z);
        float alturaUmbral = Mathf.Clamp(boundsTorre.size.y * 0.16f, 0.8f, 1.8f);

        // 4. Rampa invisible suave frente a la puerta de la torre (lado Zona 1).
        Vector3 escTorre = torre.lossyScale;
        Vector3 invEscTorre = new Vector3(
            1f / Mathf.Max(0.01f, Mathf.Abs(escTorre.x)),
            1f / Mathf.Max(0.01f, Mathf.Abs(escTorre.y)),
            1f / Mathf.Max(0.01f, Mathf.Abs(escTorre.z)));

        GameObject rampaFrente = new GameObject(PrefijoTorre + "RampaFrente");
        Undo.RegisterCreatedObjectUndo(rampaFrente, "Crear rampa frontal de la torre");
        Undo.SetTransformParent(rampaFrente.transform, torre, "Agregar rampa frontal");
        rampaFrente.transform.position = new Vector3(
            boundsTorre.center.x,
            boundsTorre.min.y + alturaUmbral * 0.45f,
            boundsTorre.center.z) + dirHaciaFrente * (radioHorizontal * 0.72f);
        rampaFrente.transform.rotation = Quaternion.LookRotation(-dirHaciaFrente, Vector3.up) * Quaternion.Euler(-22f, 0f, 0f);
        rampaFrente.transform.localScale = invEscTorre;
        BoxCollider colRampaFrente = rampaFrente.AddComponent<BoxCollider>();
        colRampaFrente.isTrigger = false;
        colRampaFrente.size = new Vector3(2.8f, 0.25f, 3.6f);

        // 5. Portales con partículas mágicas (sin plano blanco):
        //    - Portal 1 en la puerta de piedra de la torre (Zona 1 -> Zona 2).
        //    - Portal 2 con arco de piedra musgosa justo detrás de la torre (Zona 2 -> Zona 1).
        Transform hechizoPlantas = BuscarEnEscena(escena, "HechizoPlantas");
        Transform pisoZona2 = BuscarEnEscena(escena, "Piso_Conexion_Zona2");
        float sueloZona2Y = 0.0f;
        if (pisoZona2 != null)
        {
            Bounds bPiso2;
            if (ObtenerBoundsDeMalla(pisoZona2.gameObject, out bPiso2))
            {
                sueloZona2Y = bPiso2.max.y;
            }
        }

        // Mide Pared_Izq y Pared_Der para cerrar de lado a lado con la misma separación y altura sin huecos.
        Transform paredIzq = BuscarEnEscena(escena, "Pared_Izq");
        Transform paredDer = BuscarEnEscena(escena, "Pared_Der");
        Bounds bParedIzq = new Bounds(new Vector3(-5.5f, 2f, 65f), new Vector3(1f, 4f, 142f));
        Bounds bParedDer = new Bounds(new Vector3(5.5f, 2f, 65f), new Vector3(1f, 4f, 142f));
        if (paredIzq != null) ObtenerBoundsDeMalla(paredIzq.gameObject, out bParedIzq);
        if (paredDer != null) ObtenerBoundsDeMalla(paredDer.gameObject, out bParedDer);

        float anchoMuroDivisorio = Mathf.Max(10.2f, (bParedDer.min.x - bParedIzq.max.x) + 0.5f);
        float centroXMuro = (bParedIzq.max.x + bParedDer.min.x) * 0.5f;
        float altoMuroDivisorio = Mathf.Max(4.0f, bParedIzq.size.y);
        float centroYMuro = bParedIzq.center.y;
        float grosorMuroDivisorio = 0.85f;

        // Coloca el muro divisorio detrás de la espalda de la torre (sin atravesar el cilindro ni tapar la puerta).
        float zMuroDivisorio = boundsTorre.max.z + (grosorMuroDivisorio * 0.5f) - 0.05f;

        // 5b. Muro divisorio con piedra y enredaderas (Mat_Muro_Enredaderas.mat) cerrando de muro a muro.
        Transform decoracionZona2 = BuscarEnEscena(escena, "DecoracionZona2");
        Transform muroAnterior = BuscarEnEscena(escena, PrefijoTorre + "MuroDivisorio");
        if (muroAnterior != null)
        {
            Undo.DestroyObjectImmediate(muroAnterior.gameObject);
        }

        Material matMuroEnredaderas = CrearMaterialMuroEnredaderas(anchoMuroDivisorio, altoMuroDivisorio);

        GameObject muroDivisorio = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Undo.RegisterCreatedObjectUndo(muroDivisorio, "Crear muro divisorio con enredaderas detrás de la torre");
        if (decoracionZona2 != null)
        {
            Undo.SetTransformParent(muroDivisorio.transform, decoracionZona2, "Agregar muro divisorio");
        }
        muroDivisorio.name = PrefijoTorre + "MuroDivisorio";
        muroDivisorio.transform.position = new Vector3(centroXMuro, centroYMuro, zMuroDivisorio);
        muroDivisorio.transform.rotation = Quaternion.identity;
        muroDivisorio.transform.localScale = new Vector3(anchoMuroDivisorio, altoMuroDivisorio, grosorMuroDivisorio);

        MeshRenderer rendMuroDiv = muroDivisorio.GetComponent<MeshRenderer>();
        if (rendMuroDiv != null && matMuroEnredaderas != null)
        {
            rendMuroDiv.sharedMaterial = matMuroEnredaderas;
            EditorUtility.SetDirty(rendMuroDiv);
        }
        BoxCollider colMuroDiv = muroDivisorio.GetComponent<BoxCollider>();
        if (colMuroDiv != null)
        {
            colMuroDiv.isTrigger = false;
            colMuroDiv.enabled = true;
        }

        // Posición de la puerta de regreso pegada a la cara posterior del muro (mirando hacia Zona 2).
        Vector3 posPuertaZona2 = new Vector3(
            centroXMuro,
            sueloZona2Y + 1.35f,
            zMuroDivisorio + (grosorMuroDivisorio * 0.5f) + 0.25f);

        // Destino en Zona 2: a 2.0m frente al muro divisorio de ladrillos mirando hacia adelante (+Z).
        float zCaraTraseraMuro = zMuroDivisorio + (grosorMuroDivisorio * 0.5f);
        float zLlegadaZona2 = zCaraTraseraMuro + 2.0f;
        Vector3 llegadaZona2 = new Vector3(
            centroXMuro,
            sueloZona2Y + 0.15f,
            zLlegadaZona2);

        // Coloca HechizoPlantas después de cruzar Arco_Ruinas_EntradaZona2 (en el centro abierto de la Zona 2).
        if (hechizoPlantas != null)
        {
            Transform arcoEntradaZ2 = BuscarEnEscena(escena, "Arco_Ruinas_EntradaZona2");
            float zHechizoObjetivo = arcoEntradaZ2 != null
                ? arcoEntradaZ2.position.z + 3.2f
                : llegadaZona2.z + 5.5f;

            Undo.RecordObject(hechizoPlantas, "Colocar HechizoPlantas después de cruzar el arco de Zona 2");
            hechizoPlantas.position = new Vector3(centroXMuro, hechizoPlantas.position.y, zHechizoObjetivo);
            EditorUtility.SetDirty(hechizoPlantas);
        }

        // Destino de regreso en Zona 1: frente a la puerta delantera de la torre, fuera del trigger.
        Vector3 llegadaZona1 = new Vector3(
            boundsTorre.center.x,
            boundsTorre.min.y + 0.25f,
            boundsTorre.center.z) + dirHaciaFrente * (radioHorizontal + 3.8f);

        // 5a. Portal 1 en la raíz de escena (escala 1,1,1 limpia, sin heredar escala 12x de Torre_Antigua),
        // centrado exactamente en el centro de la abertura de la puerta, con velo mágico opaco al fondo
        // y BoxCollider amplio hacia adelante y abajo para que teletransporte siempre al acercarse.
        Vector3 posPuertaTorre = new Vector3(
            boundsTorre.center.x - 0.16f,
            boundsTorre.min.y + alturaUmbral + 0.68f,
            boundsTorre.center.z) + dirHaciaFrente * (radioHorizontal * 0.48f);

        GameObject portalZ1 = CrearPuertaPortal(
            null,
            PrefijoTorre + "PortalZona1",
            posPuertaTorre,
            Quaternion.LookRotation(dirHaciaFrente, Vector3.up),
            new Vector2(2.8f, 4.2f),
            1.6f,
            llegadaZona2,
            Vector3.forward);
        if (portalZ1 != null)
        {
            BoxCollider colZ1 = portalZ1.GetComponent<BoxCollider>();
            if (colZ1 != null)
            {
                colZ1.center = new Vector3(0f, -0.5f, 1.6f);
                colZ1.size = new Vector3(2.8f, 4.2f, 3.6f);
                EditorUtility.SetDirty(colZ1);
            }
            CrearVeloPortalArco(portalZ1.transform, new Vector2(1.55f, 2.25f));
        }

        // 5c. Portal 2 pegado a la cara posterior del muro divisorio (Zona 2 -> Zona 1).
        GameObject portalZ2 = CrearPuertaPortal(
            decoracionZona2,
            NombrePortalZona2,
            posPuertaZona2,
            Quaternion.identity,
            new Vector2(1.4f, 2.2f),
            0.35f,
            llegadaZona1,
            dirHaciaFrente);

        // Coloca el marco/arco de salida pegado a la superficie del muro mirando hacia Zona 2 (sin colliders bloqueantes).
        GameObject modeloArco = AssetDatabase.LoadAssetAtPath<GameObject>(RutaArcoRuinas);
        if (modeloArco != null && portalZ2 != null)
        {
            GameObject arcoVisual = PrefabUtility.InstantiatePrefab(modeloArco, escena) as GameObject;
            if (arcoVisual != null)
            {
                Undo.RegisterCreatedObjectUndo(arcoVisual, "Crear arco de puerta trasera");
                Undo.SetTransformParent(arcoVisual.transform, portalZ2.transform, "Agregar arco a portal Zona 2");
                arcoVisual.name = "Arco_Ruinas_PortalRetorno";
                arcoVisual.transform.localPosition = Vector3.zero;
                arcoVisual.transform.localRotation = Quaternion.identity;
                arcoVisual.transform.localScale = Vector3.one;

                Bounds bArco;
                if (ObtenerBoundsDeMalla(arcoVisual, out bArco) && bArco.size.x > 0.001f && bArco.size.y > 0.001f)
                {
                    if (bArco.size.z > bArco.size.x * 1.15f)
                    {
                        arcoVisual.transform.Rotate(0f, 90f, 0f, Space.World);
                        ObtenerBoundsDeMalla(arcoVisual, out bArco);
                    }

                    float factor = 3.4f / bArco.size.x;
                    arcoVisual.transform.localScale *= factor;
                    if (ObtenerBoundsDeMalla(arcoVisual, out bArco))
                    {
                        arcoVisual.transform.position += new Vector3(
                            posPuertaZona2.x - bArco.center.x,
                            sueloZona2Y - bArco.min.y,
                            posPuertaZona2.z - bArco.center.z);
                    }
                }

                foreach (Collider col in arcoVisual.GetComponentsInChildren<Collider>(true))
                {
                    if (col != null && col.enabled) col.enabled = false;
                }
            }
        }

        // 5d. Reubica los dos árboles laterales frente a la torre para que no se incrusten ni estorben.
        ReubicarArbolesFrenteTorre(escena, boundsTorre, bParedIzq, bParedDer);
    }

    private static void ReubicarArbolesFrenteTorre(
        Scene escena,
        Bounds boundsTorre,
        Bounds bParedIzq,
        Bounds bParedDer)
    {
        float zMinBusqueda = boundsTorre.min.z - 10f;
        float zMaxBusqueda = boundsTorre.max.z + 2.0f;
        float zObjetivo = boundsTorre.min.z - 2.4f;
        float limiteIzq = bParedIzq.max.x + 0.25f;
        float limiteDer = bParedDer.min.x - 0.25f;

        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
            {
                if (t == null) continue;
                string n = t.name;
                bool esArbol = (n.Contains("ArbolLateral") || n.StartsWith("Arbol_", StringComparison.OrdinalIgnoreCase))
                    && !n.Contains("_Visual");
                if (!esArbol) continue;

                Bounds bArbol;
                if (!ObtenerBoundsDeMalla(t.gameObject, out bArbol)) continue;
                if (bArbol.center.z < zMinBusqueda || bArbol.center.z > zMaxBusqueda) continue;

                float lado = bArbol.center.x < boundsTorre.center.x ? -1f : 1f;
                float xObjetivo = lado < 0f
                    ? Mathf.Max(limiteIzq + bArbol.extents.x * 0.65f, -4.1f)
                    : Mathf.Min(limiteDer - bArbol.extents.x * 0.65f, 4.1f);

                Vector3 delta = new Vector3(
                    xObjetivo - bArbol.center.x,
                    0f,
                    zObjetivo - bArbol.center.z);

                Undo.RecordObject(t, "Reubicar árbol lateral frente a la torre");
                t.position += delta;
                EditorUtility.SetDirty(t);
            }
        }
    }

    private static GameObject CrearPuertaPortal(
        Transform padre,
        string nombre,
        Vector3 posicionMundo,
        Quaternion rotacionMundo,
        Vector2 tamanoUmbral,
        float offsetAdelanteCollider,
        Vector3 destinoMundo,
        Vector3 direccionMiradaDestino)
    {
        GameObject portalObj = new GameObject(nombre);
        Undo.RegisterCreatedObjectUndo(portalObj, "Crear " + nombre);
        if (padre != null)
        {
            Undo.SetTransformParent(portalObj.transform, padre, "Agregar " + nombre);
        }
        portalObj.transform.position = posicionMundo;
        portalObj.transform.rotation = rotacionMundo;
        if (padre != null)
        {
            Vector3 esc = padre.lossyScale;
            portalObj.transform.localScale = new Vector3(
                1f / Mathf.Max(0.01f, Mathf.Abs(esc.x)),
                1f / Mathf.Max(0.01f, Mathf.Abs(esc.y)),
                1f / Mathf.Max(0.01f, Mathf.Abs(esc.z)));
        }

        BoxCollider colPortal = portalObj.AddComponent<BoxCollider>();
        colPortal.isTrigger = true;
        colPortal.center = new Vector3(0f, 0f, offsetAdelanteCollider);
        colPortal.size = new Vector3(tamanoUmbral.x, tamanoUmbral.y, 1.4f);

        ParticleSystem psPortal = CrearParticulasPortal(portalObj.transform, tamanoUmbral.x);

        // Brillo sutil vertical celeste/dorado en el umbral (sin plano blanco opaco).
        Light luzPortal = portalObj.AddComponent<Light>();
        luzPortal.type = LightType.Point;
        luzPortal.color = new Color(0.62f, 0.92f, 1f, 1f);
        luzPortal.intensity = 2.6f;
        luzPortal.range = 6.0f;

        TorrePortal portalScript = portalObj.AddComponent<TorrePortal>();
        portalScript.bidireccionalPorLado = false;
        portalScript.destinoZona2 = destinoMundo;
        portalScript.miradaZona2 = direccionMiradaDestino;
        portalScript.cooldownSegundos = 2.0f;
        portalScript.efectoPortal = psPortal;
        EditorUtility.SetDirty(portalScript);
        return portalObj;
    }

    private static void RestaurarParedesOriginales(Scene escena)
    {
        string rutaOriginal = AssetDatabase.GUIDToAssetPath("fdf21eb5e4b066a4aa21a09f070a0237");
        Material matOriginal = !string.IsNullOrEmpty(rutaOriginal)
            ? AssetDatabase.LoadAssetAtPath<Material>(rutaOriginal)
            : null;
        if (matOriginal == null)
        {
            Debug.LogWarning("No se encontró el material original de las paredes (GUID fdf21eb5e4b066a4aa21a09f070a0237).");
            return;
        }

        string[] nombresParedes = { "Pared_Izq", "Pared_Der", "Pared_Frente", "Pared_Fondo" };
        foreach (string nombrePared in nombresParedes)
        {
            Transform pared = BuscarEnEscena(escena, nombrePared);
            if (pared == null) continue;

            MeshRenderer rend = pared.GetComponent<MeshRenderer>();
            if (rend == null) continue;

            Undo.RecordObject(rend, "Restaurar material original en " + nombrePared);
            rend.sharedMaterial = matOriginal;
            EditorUtility.SetDirty(rend);
        }
    }

    private static Material CrearMaterialMuroEnredaderas(float anchoMuro, float altoMuro)
    {
        Texture2D tex = CrearTexturaMuroEnredaderas();
        Shader shaderUrp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(shaderUrp);
        mat.name = "Mat_Muro_Enredaderas";

        // Tiling proporcionado al tamaño del muro divisorio (~10.2 x 8.5 m).
        Vector2 tiling = new Vector2(
            Mathf.Max(1f, Mathf.Round(anchoMuro / 2.8f)),
            Mathf.Max(1f, Mathf.Round(altoMuro / 2.8f)));
        if (tex != null)
        {
            if (mat.HasProperty("_BaseMap")) { mat.SetTexture("_BaseMap", tex); mat.SetTextureScale("_BaseMap", tiling); }
            if (mat.HasProperty("_MainTex")) { mat.SetTexture("_MainTex", tex); mat.SetTextureScale("_MainTex", tiling); }
        }

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.14f);
        mat.DisableKeyword("_EMISSION");

        if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(RutaMatMuroEnredaderas) != null)
        {
            AssetDatabase.DeleteAsset(RutaMatMuroEnredaderas);
        }
        AssetDatabase.CreateAsset(mat, RutaMatMuroEnredaderas);
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        return AssetDatabase.LoadAssetAtPath<Material>(RutaMatMuroEnredaderas) ?? mat;
    }

    private static Texture2D CrearTexturaMuroEnredaderas()
    {
        const int tam = 256;
        Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, true);
        Color[] pix = new Color[tam * tam];

        Color piedraClara = new Color(0.46f, 0.49f, 0.45f, 1f);
        Color piedraOscura = new Color(0.30f, 0.33f, 0.31f, 1f);
        Color junta = new Color(0.18f, 0.20f, 0.19f, 1f);
        Color musgoOscuro = new Color(0.16f, 0.34f, 0.18f, 1f);
        Color enredaderaVerde = new Color(0.26f, 0.52f, 0.24f, 1f);

        for (int y = 0; y < tam; y++)
        {
            float v = (float)y / tam;
            int fila = y / 32;
            for (int x = 0; x < tam; x++)
            {
                float u = (float)x / tam;
                int xDesf = (x + (fila % 2) * 32) % tam;
                bool esJunta = (y % 32) < 3 || (xDesf % 64) < 3;

                float ruidoPiedra = Mathf.PerlinNoise(u * 10f + 1.7f, v * 10f + 3.4f);
                Color colorBase = esJunta ? junta : Color.Lerp(piedraOscura, piedraClara, ruidoPiedra);

                // Parches de musgo y enredaderas colgantes de arriba hacia abajo.
                float angU = u * Mathf.PI * 2f;
                float ruidoMusgo = Mathf.PerlinNoise(Mathf.Cos(angU) * 1.8f + 6.2f, v * 5.0f + 2.1f);
                float cascadaEnredadera = Mathf.PerlinNoise(Mathf.Cos(angU * 2f) * 2.2f + 11.5f, v * 2.5f + 0.8f);
                float factorSuperior = Mathf.Clamp01(v * 1.15f);

                if (cascadaEnredadera * factorSuperior > 0.46f)
                {
                    float tHoja = Mathf.Clamp01((cascadaEnredadera * factorSuperior - 0.46f) / 0.25f);
                    colorBase = Color.Lerp(colorBase, Color.Lerp(musgoOscuro, enredaderaVerde, ruidoPiedra), tHoja * 0.92f);
                }
                else if (ruidoMusgo > 0.56f)
                {
                    float tMusgo = Mathf.Clamp01((ruidoMusgo - 0.56f) / 0.24f);
                    colorBase = Color.Lerp(colorBase, musgoOscuro, tMusgo * 0.75f);
                }

                pix[y * tam + x] = colorBase;
            }
        }

        tex.SetPixels(pix);
        tex.Apply();
        byte[] bytes = tex.EncodeToPNG();
        UnityEngine.Object.DestroyImmediate(tex);

        File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), RutaTexMuroEnredaderas), bytes);
        AssetDatabase.ImportAsset(RutaTexMuroEnredaderas, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        TextureImporter imp = AssetImporter.GetAtPath(RutaTexMuroEnredaderas) as TextureImporter;
        if (imp != null)
        {
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.anisoLevel = 4;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(RutaTexMuroEnredaderas);
    }

    private static void CrearVeloPortalArco(Transform padre, Vector2 tamanoArco)
    {
        Material matVortice = CrearMaterialPortalVortice();

        GameObject velo = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Undo.RegisterCreatedObjectUndo(velo, "Crear velo mágico de la puerta");
        Undo.SetTransformParent(velo.transform, padre, "Agregar velo mágico al portal");
        velo.name = "PortalVeloMagico";
        velo.transform.localPosition = new Vector3(0f, 0f, 0.05f);
        // Quad mira por defecto hacia -Z; rotamos 180° en Y para mirar hacia +Z (hacia Elowen).
        velo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        velo.transform.localScale = new Vector3(tamanoArco.x, tamanoArco.y, 1f);

        Collider colVelo = velo.GetComponent<Collider>();
        if (colVelo != null) Undo.DestroyObjectImmediate(colVelo);

        MeshRenderer mr = velo.GetComponent<MeshRenderer>();
        if (mr != null && matVortice != null)
        {
            mr.sharedMaterial = matVortice;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            EditorUtility.SetDirty(mr);
        }
    }

    private static Material CrearMaterialPortalVortice()
    {
        Texture2D tex = CrearTexturaPortalVortice();
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Transparent");
        Material mat = new Material(shader);
        mat.name = "Mat_Portal_Vortice";

        if (tex != null)
        {
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        }

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // Transparent
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
        if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;

        if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(RutaMatPortalVortice) != null)
        {
            AssetDatabase.DeleteAsset(RutaMatPortalVortice);
        }
        AssetDatabase.CreateAsset(mat, RutaMatPortalVortice);
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        return AssetDatabase.LoadAssetAtPath<Material>(RutaMatPortalVortice) ?? mat;
    }

    private static Texture2D CrearTexturaPortalVortice()
    {
        const int tam = 256;
        Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        Color[] pix = new Color[tam * tam];

        Color fondoIndigo = new Color(0.05f, 0.16f, 0.34f, 1f);
        Color cianMagico = new Color(0.18f, 0.72f, 0.96f, 1f);
        Color nucleoDorado = new Color(0.95f, 0.92f, 0.68f, 1f);

        for (int y = 0; y < tam; y++)
        {
            float v = (float)y / (tam - 1);
            for (int x = 0; x < tam; x++)
            {
                float u = (float)x / (tam - 1);
                float dx = (u - 0.5f) * 2f; // -1..1

                // Silueta de arco de puerta: recta abajo (v < 0.62) y semicircular arriba (v >= 0.62).
                float distBorde;
                if (v < 0.62f)
                {
                    distBorde = Mathf.Abs(dx);
                }
                else
                {
                    float dyArco = (v - 0.62f) / 0.38f;
                    distBorde = Mathf.Sqrt(dx * dx + dyArco * dyArco);
                }

                // Interior 100% opaco para tapar por completo el fondo de la puerta; borde suave al arco.
                float alpha = 1f - Mathf.SmoothStep(0.86f, 1.0f, distBorde);
                float fadeBase = Mathf.SmoothStep(0.0f, 0.06f, v);
                alpha *= fadeBase;

                float rx = (u - 0.5f) * 2f;
                float ry = (v - 0.48f) * 2f;
                float radio = Mathf.Sqrt(rx * rx + ry * ry);
                float angulo = Mathf.Atan2(ry, rx);

                float espiral = 0.5f + 0.5f * Mathf.Sin(radio * 11f - angulo * 3f);
                float brilloCentro = Mathf.Clamp01(1f - radio * 0.95f);

                Color c = Color.Lerp(fondoIndigo, cianMagico, Mathf.Clamp01(espiral * 0.55f + brilloCentro * 0.65f));
                c = Color.Lerp(c, nucleoDorado, Mathf.Pow(brilloCentro, 2.2f) * 0.75f);
                c.a = alpha;
                pix[y * tam + x] = c;
            }
        }

        tex.SetPixels(pix);
        tex.Apply();
        byte[] bytes = tex.EncodeToPNG();
        UnityEngine.Object.DestroyImmediate(tex);

        File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), RutaTexPortalVortice), bytes);
        AssetDatabase.ImportAsset(RutaTexPortalVortice, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        TextureImporter imp = AssetImporter.GetAtPath(RutaTexPortalVortice) as TextureImporter;
        if (imp != null)
        {
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(RutaTexPortalVortice);
    }

    private static ParticleSystem CrearParticulasPortal(Transform padre, float ancho)
    {
        GameObject psObj = new GameObject("PortalParticulas");
        Undo.RegisterCreatedObjectUndo(psObj, "Crear partículas del portal");
        Undo.SetTransformParent(psObj.transform, padre, "Agregar partículas al portal");
        psObj.transform.localPosition = new Vector3(0f, 0f, 0.12f);
        psObj.transform.localRotation = Quaternion.identity;

        ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = true;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.9f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.34f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.45f, 0.92f, 1f, 0.95f),
            new Color(1f, 0.92f, 0.55f, 0.95f));
        main.maxParticles = 300;

        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 140f;

        // Caja centrada en el vano del arco, densa y rellena para cubrir toda la puerta.
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(1.15f, 1.95f, 0.35f);

        // Flotación suave vertical con velocidad radial cero para no salirse de la abertura.
        ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.x = new ParticleSystem.MinMaxCurve(0f);
        vel.y = new ParticleSystem.MinMaxCurve(0.10f, 0.28f);
        vel.z = new ParticleSystem.MinMaxCurve(0f);
        vel.radial = new ParticleSystem.MinMaxCurve(0f);

        ParticleSystem.ColorOverLifetimeModule colLife = ps.colorOverLifetime;
        colLife.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.58f, 0.94f, 1f), 0f),
                new GradientColorKey(new Color(1f, 0.92f, 0.55f), 0.65f),
                new GradientColorKey(Color.white, 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.9f, 0.2f),
                new GradientAlphaKey(0.85f, 0.8f),
                new GradientAlphaKey(0f, 1f)
            });
        colLife.color = new ParticleSystem.MinMaxGradient(grad);

        ParticleSystemRenderer rend = psObj.GetComponent<ParticleSystemRenderer>();
        Material matPs = AssetDatabase.GetBuiltinExtraResource<Material>("Default-ParticleSystem.mat")
            ?? AssetDatabase.GetBuiltinExtraResource<Material>("Default-Particle.mat");
        if (rend != null && matPs != null) rend.sharedMaterial = matPs;

        return ps;
    }

    private static void ConfigurarAudioProcedural(Scene escena)
    {
        // 1. Controlador global de audio procedural para hechizos (Hielo, Plantas y Luz).
        Transform audioHechizos = BuscarEnEscena(escena, "AudioHechizos_Elowen");
        if (audioHechizos == null)
        {
            GameObject obj = new GameObject("AudioHechizos_Elowen");
            Undo.RegisterCreatedObjectUndo(obj, "Crear AudioHechizos_Elowen");
            obj.AddComponent<SpellAudioController>();
        }
        else if (audioHechizos.GetComponent<SpellAudioController>() == null)
        {
            Undo.AddComponent<SpellAudioController>(audioHechizos.gameObject);
        }

        // 2. Trigger de ambiente tenso en Zona 3 Oscura (antes de la Biblioteca Élfica).
        Transform zona3Amb = BuscarEnEscena(escena, "Zona3_AmbienteAudioTrigger");
        GameObject ambObj;
        if (zona3Amb == null)
        {
            ambObj = new GameObject("Zona3_AmbienteAudioTrigger");
            Undo.RegisterCreatedObjectUndo(ambObj, "Crear trigger de ambiente Zona 3");
        }
        else
        {
            ambObj = zona3Amb.gameObject;
        }

        float zInicio = 96.75f;
        float zFin = 120.5f;
        float ySuelo = 2.44f;

        Transform arcoZ3 = BuscarEnEscena(escena, "Arco_Ruinas_EntradaZona3");
        if (arcoZ3 != null) zInicio = arcoZ3.position.z;

        Transform barreraZ3 = BuscarEnEscena(escena, "BarreraSombras");
        if (barreraZ3 != null) zFin = barreraZ3.position.z;

        Transform pisoZ3 = BuscarEnEscena(escena, "PisoSombrioZona3");
        if (pisoZ3 != null)
        {
            Bounds bPiso;
            if (ObtenerBoundsDeMalla(pisoZ3.gameObject, out bPiso))
            {
                ySuelo = bPiso.max.y;
            }
        }

        float largoZ = Mathf.Max(8f, zFin - zInicio);
        float centroZ = (zInicio + zFin) * 0.5f;

        Undo.RecordObject(ambObj.transform, "Posicionar trigger de ambiente Zona 3");
        ambObj.transform.position = new Vector3(0f, ySuelo + 3.25f, centroZ);
        ambObj.transform.rotation = Quaternion.identity;
        ambObj.transform.localScale = Vector3.one;

        BoxCollider box = ambObj.GetComponent<BoxCollider>();
        if (box == null) box = Undo.AddComponent<BoxCollider>(ambObj);
        box.isTrigger = true;
        box.center = Vector3.zero;
        box.size = new Vector3(10.2f, 6.5f, largoZ);
        EditorUtility.SetDirty(box);

        Zona3AmbienteAudio ambScript = ambObj.GetComponent<Zona3AmbienteAudio>();
        if (ambScript == null) ambScript = Undo.AddComponent<Zona3AmbienteAudio>(ambObj);
        EditorUtility.SetDirty(ambScript);
    }

    private static int AsegurarColisionesSolidasEntorno(Scene escena)
    {
        // Garantiza que el agua y el lecho del río NO bloqueen la caída hacia KillZone/FallCatcher.
        string[] sinColisionRio = { "Agua", "LechoRio" };
        foreach (string nombreRio in sinColisionRio)
        {
            Transform tRio = BuscarEnEscena(escena, nombreRio);
            if (tRio == null) continue;
            foreach (Collider col in tRio.GetComponents<Collider>())
            {
                if (col == null) continue;
                if (col is MeshCollider && !PrefabUtility.IsPartOfPrefabInstance(col))
                {
                    Undo.DestroyObjectImmediate(col);
                }
                else if (col.enabled)
                {
                    Undo.RecordObject(col, "Desactivar collider bloqueante en " + nombreRio);
                    col.enabled = false;
                    EditorUtility.SetDirty(col);
                }
            }
        }

        int asegurados = 0;

        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            MeshFilter[] filtros = raiz.GetComponentsInChildren<MeshFilter>(true);
            foreach (MeshFilter mf in filtros)
            {
                if (mf == null || mf.sharedMesh == null) continue;

                MeshRenderer mr = mf.GetComponent<MeshRenderer>();
                if (mr == null || !mr.enabled) continue;

                if (EstaEnJerarquiaExcluida(mf.transform))
                {
                    continue;
                }

                // Si algún ancestro directo (como árbol, columna o estantería) ya tiene un Collider sólido activo, respétalo.
                if (TieneColliderSolidoEnObjetoOAncestro(mf.transform))
                {
                    continue;
                }

                // Si es parte de un árbol, coloca un CapsuleCollider limpio en el tronco del árbol padre.
                Transform arbolPadre = BuscarAncestroArbol(mf.transform);
                if (arbolPadre != null)
                {
                    Bounds bArbol;
                    if (ObtenerBoundsDeMalla(arbolPadre.gameObject, out bArbol))
                    {
                        CapsuleCollider cap = Undo.AddComponent<CapsuleCollider>(arbolPadre.gameObject);
                        cap.isTrigger = false;
                        Vector3 esc = arbolPadre.lossyScale;
                        float escXZ = Mathf.Max(0.01f, (Mathf.Abs(esc.x) + Mathf.Abs(esc.z)) * 0.5f);
                        float escY = Mathf.Max(0.01f, Mathf.Abs(esc.y));
                        float radioMundo = Mathf.Clamp(Mathf.Min(bArbol.size.x, bArbol.size.z) * 0.16f, 0.30f, 0.58f);
                        cap.radius = radioMundo / escXZ;
                        cap.height = Mathf.Max(bArbol.size.y / escY, cap.radius * 2f);
                        cap.center = arbolPadre.InverseTransformPoint(bArbol.center);
                        EditorUtility.SetDirty(cap);
                        asegurados++;
                    }
                    continue;
                }

                // Para todas las demás mallas sólidas del entorno (rocas, setas, ruinas, fuentes, muebles, altares):
                // MeshCollider cóncavo (convex = false) activo directamente sobre el MeshFilter.
                MeshCollider mc = mf.gameObject.GetComponent<MeshCollider>();
                if (mc == null)
                {
                    mc = Undo.AddComponent<MeshCollider>(mf.gameObject);
                }
                mc.sharedMesh = mf.sharedMesh;
                mc.convex = false;
                mc.isTrigger = false;
                mc.enabled = true;
                EditorUtility.SetDirty(mc);
                asegurados++;
            }
        }

        return asegurados;
    }

    private static bool EstaEnJerarquiaExcluida(Transform t)
    {
        Transform actual = t;
        while (actual != null)
        {
            if (actual.CompareTag("Player")) return true;
            if (actual.GetComponent<ParticleSystem>() != null
                || actual.GetComponent<Light>() != null
                || actual.GetComponent<TrailRenderer>() != null
                || actual.GetComponent<TorrePortal>() != null
                || actual.GetComponent<KillZone>() != null
                || actual.GetComponent<FallRespawn>() != null
                || actual.GetComponent<EnemigoCombateBase>() != null
                || actual.GetComponent<GuardianBibliotecaNPC>() != null
                || actual.GetComponent<LibroFlotanteAnim>() != null
                || actual.GetComponent<HechizoLuzVisual>() != null
                || actual.GetComponent<HechizoHieloVisual>() != null
                || actual.GetComponent<HechizoZona2Visual>() != null)
            {
                return true;
            }

            string n = actual.name;
            if (n == "Agua"
                || n == "LechoRio"
                || n == "KillZone"
                || n == "FallCatcher"
                || n == "SenderoLuz"
                || n == "Meta"
                || n.Contains("Camino")
                || n.Contains("Libro_Flotante")
                || n.Contains("Destellos")
                || n.Contains("Indicador")
                || n.Contains("Nucleo")
                || n.Contains("Hechizo")
                || n.Contains("Arco_Ruinas")
                || n.Contains("Gazebo")
                || n.Contains("Alfombra")
                || n.Contains("Suelo_Biblioteca")
                || n.Contains("BarreraLlamas")
                || n.Contains("SetupPuenteZona1")
                || n.StartsWith("Portal", StringComparison.OrdinalIgnoreCase)
                || n.StartsWith("Zona", StringComparison.OrdinalIgnoreCase) && !n.StartsWith("Zona3_", StringComparison.OrdinalIgnoreCase)
                || n.StartsWith(PrefijoTorre, StringComparison.Ordinal)
                || n.StartsWith(PrefijoEspuma, StringComparison.Ordinal))
            {
                return true;
            }

            actual = actual.parent;
        }

        return false;
    }

    private static bool TieneColliderSolidoEnObjetoOAncestro(Transform t)
    {
        Transform actual = t;
        int profundidad = 0;
        while (actual != null && profundidad < 4)
        {
            foreach (Collider c in actual.GetComponents<Collider>())
            {
                if (c != null && c.enabled && !c.isTrigger)
                {
                    return true;
                }
            }
            actual = actual.parent;
            profundidad++;
        }
        return false;
    }

    private static Transform BuscarAncestroArbol(Transform t)
    {
        Transform actual = t;
        while (actual != null)
        {
            string n = actual.name;
            if ((n.Contains("ArbolLateral") || n.StartsWith("Arbol_", StringComparison.OrdinalIgnoreCase))
                && !n.Contains("_Visual"))
            {
                return actual;
            }
            actual = actual.parent;
        }
        return null;
    }

    private static int AplicarVientoAArboles(Scene escena)
    {
        int count = 0;
        System.Random rng = new System.Random(20260401);

        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
            {
                if (t == null) continue;
                string n = t.name;
                bool esArbol = (n.Contains("ArbolLateral") || n.StartsWith("Arbol_", StringComparison.OrdinalIgnoreCase))
                    && !n.Contains("_Visual");
                if (!esArbol) continue;

                VientoArboles viento = t.GetComponent<VientoArboles>();
                if (viento == null)
                {
                    viento = Undo.AddComponent<VientoArboles>(t.gameObject);
                }
                viento.amplitudGradosX = 0.9f + (float)rng.NextDouble() * 0.35f;
                viento.amplitudGradosZ = 0.9f + (float)rng.NextDouble() * 0.35f;
                viento.velocidadBrisa = 0.85f + (float)rng.NextDouble() * 0.45f;
                viento.desfase = (float)rng.NextDouble() * Mathf.PI * 2f;
                EditorUtility.SetDirty(viento);
                count++;
            }
        }

        return count;
    }

    private static int ConfigurarAguaYFuentes(Scene escena)
    {
        int count = 0;
        Material matParticula = AssetDatabase.GetBuiltinExtraResource<Material>("Default-ParticleSystem.mat")
            ?? AssetDatabase.GetBuiltinExtraResource<Material>("Default-Particle.mat");

        Material matRioFluido = CrearMaterialRioFluido();

        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
            {
                if (t == null) continue;
                string n = t.name;

                if (n == "Agua")
                {
                    MeshRenderer rendRio = t.GetComponent<MeshRenderer>();
                    if (rendRio != null && matRioFluido != null)
                    {
                        Undo.RecordObject(rendRio, "Aplicar Mat_Rio_Fluido al río");
                        rendRio.sharedMaterial = matRioFluido;
                        EditorUtility.SetDirty(rendRio);
                    }

                    AguaAnimada agua = t.GetComponent<AguaAnimada>();
                    if (agua == null) agua = Undo.AddComponent<AguaAnimada>(t.gameObject);
                    agua.velocidadUV = new Vector2(0.35f, 0.08f);
                    agua.velocidadNormalUV = new Vector2(0.24f, -0.06f);
                    EditorUtility.SetDirty(agua);

                    AsegurarEspumaRioBajoPuente(t, matParticula);
                    count++;
                }
                else if (n.Contains("FuenteLarga") || n.Contains("FuenteMini"))
                {
                    AguaAnimada agua = t.GetComponent<AguaAnimada>();
                    if (agua == null) agua = Undo.AddComponent<AguaAnimada>(t.gameObject);
                    agua.velocidadUV = new Vector2(0f, -0.42f);
                    agua.velocidadNormalUV = new Vector2(0.03f, -0.32f);
                    EditorUtility.SetDirty(agua);

                    AsegurarEspumaFuente(t, n.Contains("FuenteLarga"), matParticula);
                    count++;
                }
            }
        }

        return count;
    }

    private static Material CrearMaterialRioFluido()
    {
        Texture2D texOndas = CrearTexturaRioOndas();

        Shader shaderUrp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(shaderUrp);
        mat.name = "Mat_Rio_Fluido";

        Color turquesa;
        if (!ColorUtility.TryParseHtmlString("#2A8EB8", out turquesa))
        {
            turquesa = new Color(0.165f, 0.557f, 0.722f, 0.82f);
        }
        turquesa.a = 0.82f;

        // Modo Transparent en URP Lit para agua cristalina turquesa.
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;

        Vector2 tiling = new Vector2(8f, 2f);
        if (texOndas != null)
        {
            if (mat.HasProperty("_BaseMap")) { mat.SetTexture("_BaseMap", texOndas); mat.SetTextureScale("_BaseMap", tiling); }
            if (mat.HasProperty("_MainTex")) { mat.SetTexture("_MainTex", texOndas); mat.SetTextureScale("_MainTex", tiling); }
        }

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", turquesa);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", turquesa);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.9f);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.9f);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.05f);
        mat.DisableKeyword("_EMISSION");

        if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(RutaMatRioFluido) != null)
        {
            AssetDatabase.DeleteAsset(RutaMatRioFluido);
        }
        AssetDatabase.CreateAsset(mat, RutaMatRioFluido);
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        return AssetDatabase.LoadAssetAtPath<Material>(RutaMatRioFluido) ?? mat;
    }

    private static Texture2D CrearTexturaRioOndas()
    {
        const int tam = 256;
        Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, true);
        Color[] pix = new Color[tam * tam];

        Color aguaProfunda = new Color(0.58f, 0.84f, 0.94f, 1f);
        Color aguaOnda = new Color(0.78f, 0.95f, 1f, 1f);
        Color espuma = new Color(0.97f, 0.99f, 1f, 1f);

        for (int y = 0; y < tam; y++)
        {
            float v = (float)y / tam;
            for (int x = 0; x < tam; x++)
            {
                float u = (float)x / tam;
                float angU = u * Mathf.PI * 2f;
                float angV = v * Mathf.PI * 2f;

                // Líneas de corriente periódicas (100% tileables) estiradas en U para simular flujo de río.
                float onda1 = Mathf.Sin(angV * 4f + Mathf.Sin(angU * 2f) * 1.1f) * 0.5f + 0.5f;
                float onda2 = Mathf.Sin(angU * 3f - angV * 6f + 1.3f) * 0.5f + 0.5f;
                float ruido = Mathf.PerlinNoise(
                    Mathf.Cos(angU) * 1.5f + 4.2f,
                    Mathf.Sin(angV) * 3.0f + 2.7f);

                float cresta = onda1 * 0.55f + onda2 * 0.25f + ruido * 0.20f;
                Color c = Color.Lerp(aguaProfunda, aguaOnda, cresta);
                if (cresta > 0.78f)
                {
                    float tEspuma = Mathf.Clamp01((cresta - 0.78f) / 0.16f);
                    c = Color.Lerp(c, espuma, tEspuma);
                }

                pix[y * tam + x] = c;
            }
        }

        tex.SetPixels(pix);
        tex.Apply();
        byte[] bytes = tex.EncodeToPNG();
        UnityEngine.Object.DestroyImmediate(tex);

        File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), RutaTexRioOndas), bytes);
        AssetDatabase.ImportAsset(RutaTexRioOndas, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        TextureImporter imp = AssetImporter.GetAtPath(RutaTexRioOndas) as TextureImporter;
        if (imp != null)
        {
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.anisoLevel = 4;
            imp.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Texture2D>(RutaTexRioOndas);
    }

    private static void AsegurarEspumaRioBajoPuente(Transform rio, Material matParticula)
    {
        const string nombreEspuma = PrefijoEspuma + "RioBajoPuente";
        Transform existente = rio.Find(nombreEspuma);
        if (existente != null)
        {
            Undo.DestroyObjectImmediate(existente.gameObject);
        }

        Bounds b;
        if (!ObtenerBoundsDeMalla(rio.gameObject, out b))
        {
            return;
        }

        GameObject espumaObj = new GameObject(nombreEspuma);
        Undo.RegisterCreatedObjectUndo(espumaObj, "Crear espuma de río bajo puente");
        Undo.SetTransformParent(espumaObj.transform, rio, "Agregar espuma al río");
        espumaObj.transform.position = new Vector3(b.min.x + 0.4f, b.max.y + 0.05f, b.center.z);
        espumaObj.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
        Vector3 escPadre = rio.lossyScale;
        espumaObj.transform.localScale = new Vector3(
            1f / Mathf.Max(0.01f, Mathf.Abs(escPadre.x)),
            1f / Mathf.Max(0.01f, Mathf.Abs(escPadre.y)),
            1f / Mathf.Max(0.01f, Mathf.Abs(escPadre.z)));

        ParticleSystem ps = espumaObj.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = true;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.4f, 3.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.36f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.95f, 0.99f, 1f, 0.65f),
            new Color(0.75f, 0.94f, 1f, 0.35f));
        main.maxParticles = 140;

        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 36f;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(Mathf.Max(2f, b.size.z * 0.85f), 0.1f, 0.4f);

        ParticleSystem.ColorOverLifetimeModule colLife = ps.colorOverLifetime;
        colLife.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.78f, 0.95f, 1f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.65f, 0.15f), new GradientAlphaKey(0.55f, 0.8f), new GradientAlphaKey(0f, 1f) });
        colLife.color = new ParticleSystem.MinMaxGradient(grad);

        ParticleSystemRenderer rend = espumaObj.GetComponent<ParticleSystemRenderer>();
        if (rend != null && matParticula != null) rend.sharedMaterial = matParticula;
    }

    private static void AsegurarEspumaFuente(Transform fuente, bool esFuenteLarga, Material matParticula)
    {
        string nombreEspuma = PrefijoEspuma + fuente.name;
        Transform existente = fuente.Find(nombreEspuma);
        if (existente != null)
        {
            Undo.DestroyObjectImmediate(existente.gameObject);
        }

        Bounds bounds;
        if (!ObtenerBoundsDeMalla(fuente.gameObject, out bounds))
        {
            return;
        }

        GameObject espumaObj = new GameObject(nombreEspuma);
        Undo.RegisterCreatedObjectUndo(espumaObj, "Crear espuma de fuente");
        Undo.SetTransformParent(espumaObj.transform, fuente, "Agregar espuma a fuente");
        espumaObj.transform.position = new Vector3(bounds.center.x, bounds.min.y + 0.12f, bounds.center.z);
        espumaObj.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
        Vector3 escPadre = fuente.lossyScale;
        espumaObj.transform.localScale = new Vector3(
            1f / Mathf.Max(0.01f, Mathf.Abs(escPadre.x)),
            1f / Mathf.Max(0.01f, Mathf.Abs(escPadre.y)),
            1f / Mathf.Max(0.01f, Mathf.Abs(escPadre.z)));

        ParticleSystem ps = espumaObj.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = true;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.92f, 0.98f, 1f, 0.75f),
            new Color(0.68f, 0.90f, 1f, 0.45f));
        main.maxParticles = esFuenteLarga ? 140 : 45;

        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = esFuenteLarga ? 55f : 18f;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = esFuenteLarga
            ? new Vector3(Mathf.Max(2f, bounds.size.x * 0.82f), 0.45f, 0.2f)
            : new Vector3(0.55f, 0.35f, 0.2f);

        ParticleSystemRenderer rend = espumaObj.GetComponent<ParticleSystemRenderer>();
        if (rend != null && matParticula != null) rend.sharedMaterial = matParticula;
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

    private static Transform BuscarEnEscenaPorSubcadena(Scene escena, string subcadena)
    {
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.IndexOf(subcadena, StringComparison.OrdinalIgnoreCase) >= 0) return t;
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
