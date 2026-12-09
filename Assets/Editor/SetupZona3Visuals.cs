using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SetupZona3Visuals
{
    private const string CarpetaZona3 = "Assets/Art/Environment/Zona3_Oscuridad";
    private const string CarpetaBiblioteca = "Assets/Art/Environment/Zona3_Biblioteca";
    private const string RutaCristalGlb = CarpetaZona3 + "/Cristal_Corrupcion.glb";
    private const string RutaArbolGlb = CarpetaZona3 + "/Arbol_Marchito.glb";
    private const string RutaPilarGlb = CarpetaZona3 + "/Pilar_Corrupto.glb";
    private const string RutaRaicesGlb = CarpetaZona3 + "/Raices_Corruptas.glb";
    private const string RutaBarreraLlamasGlb = CarpetaZona3 + "/Barrera_Llamas_Moradas.glb";
    private const string RutaHechizoLuzGlb = CarpetaZona3 + "/Hechizo_Luz.glb";
    private const string RutaGuardianGlb = CarpetaBiblioteca + "/Guardian_Biblioteca.glb";

    private const string RutaTexSueloCenizas = CarpetaZona3 + "/Tex_Suelo_Cenizas_Agrietadas.png";
    private const string RutaMatSueloCenizas = CarpetaZona3 + "/Mat_Suelo_Cenizas_Agrietadas.mat";
    private const string RutaMatBarreraLlamas = CarpetaZona3 + "/Mat_Barrera_Llamas_Fixed.mat";
    private const string RutaMatHechizoLuz = CarpetaZona3 + "/Mat_Hechizo_Luz_Fixed.mat";
    private const string RutaMatGuardian = CarpetaBiblioteca + "/Mat_Guardian_Biblioteca_Fixed.mat";
    private const string RutaPrefabProyectilLuz = "Assets/Prefabs/Proyectil_Hechizo_Luz.prefab";
    private const string RutaMatCristal = CarpetaZona3 + "/Mat_Cristal_Corrupcion_Fixed.mat";
    private const string RutaMatArbol = CarpetaZona3 + "/Mat_Arbol_Marchito_Fixed.mat";
    private const string RutaMatPilar = CarpetaZona3 + "/Mat_Pilar_Corrupto_Fixed.mat";
    private const string RutaMatRaices = CarpetaZona3 + "/Mat_Raices_Corruptas_Fixed.mat";

    private const string NombreZona3Oscuridad = "Zona3_Oscuridad";
    private const string NombreZona3Biblioteca = "Zona3_Biblioteca";
    private const string NombreZona3Purificacion = "Zona3_Purificacion";
    private const string NombreContenedorBarrera = "BarreraLlamas_Contenedor";

    [MenuItem("Elowen/Configurar Zona 3 (Oscuridad y Biblioteca)")]
    private static void ConfigurarZona3()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog(
                "Configurar Zona 3",
                "Detén Play Mode antes de configurar la Zona 3.",
                "Aceptar");
            return;
        }

        Scene escena = SceneManager.GetActiveScene();
        if (!escena.IsValid() || escena.name != "SampleScene")
        {
            EditorUtility.DisplayDialog(
                "Configurar Zona 3",
                "Abre SampleScene y déjala como escena activa antes de continuar.",
                "Aceptar");
            return;
        }

        Transform pisoZona3 = BuscarEnEscena(escena, "PisoSombrioZona3");
        if (pisoZona3 == null)
        {
            EditorUtility.DisplayDialog(
                "Configurar Zona 3",
                "No se encontró PisoSombrioZona3 en SampleScene.",
                "Aceptar");
            return;
        }

        Bounds boundsPisoZona3;
        if (!ObtenerBoundsRenderer(pisoZona3, out boundsPisoZona3))
        {
            EditorUtility.DisplayDialog(
                "Configurar Zona 3",
                "No se pudieron leer los Renderer.bounds de PisoSombrioZona3.",
                "Aceptar");
            return;
        }

        GameObject modeloCristal = CargarModeloGlb(RutaCristalGlb);
        GameObject modeloArbol = CargarModeloGlb(RutaArbolGlb);
        GameObject modeloPilar = CargarModeloGlb(RutaPilarGlb);
        GameObject modeloRaices = CargarModeloGlb(RutaRaicesGlb);
        GameObject modeloBarreraLlamas = CargarModeloGlb(RutaBarreraLlamasGlb);
        GameObject modeloHechizoLuz = CargarModeloGlb(RutaHechizoLuzGlb);
        GameObject modeloGuardian = CargarModeloGlb(RutaGuardianGlb);

        string[] nombres =
        {
            "Cristal_Corrupcion.glb",
            "Arbol_Marchito.glb",
            "Pilar_Corrupto.glb",
            "Raices_Corruptas.glb",
            "Barrera_Llamas_Moradas.glb",
            "Hechizo_Luz.glb",
            "Guardian_Biblioteca.glb"
        };
        GameObject[] modelos =
        {
            modeloCristal,
            modeloArbol,
            modeloPilar,
            modeloRaices,
            modeloBarreraLlamas,
            modeloHechizoLuz,
            modeloGuardian
        };
        string faltantes = "";
        for (int i = 0; i < modelos.Length; i++)
        {
            if (modelos[i] == null)
            {
                faltantes += (faltantes.Length == 0 ? "" : ", ") + nombres[i];
            }
        }

        if (faltantes.Length > 0)
        {
            EditorUtility.DisplayDialog(
                "Configurar Zona 3",
                "Faltan modelos en " + CarpetaZona3 + ": " + faltantes + ".",
                "Aceptar");
            return;
        }

        Transform barreraSombras = BuscarEnEscena(escena, "BarreraSombras");
        Transform zonaLuz = BuscarEnEscena(escena, "ZonaLuz");
        Transform senderoLuz = BuscarEnEscena(escena, "SenderoLuz");
        Transform luzVictoria = BuscarEnEscena(escena, "LuzVictoriaGrimorio");
        Transform metaAtril = BuscarEnEscena(escena, "Meta");

        Undo.IncrementCurrentGroup();
        int grupoUndo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Configurar Zona 3 (Oscuridad y Biblioteca)");

        try
        {
            // 1. Suelo de cenizas blancas/grises agrietadas exclusivamente en la Zona 3.
            Texture2D texSueloCenizas = CrearTexturaCenizasAgrietadas();
            Material matSueloCenizas = CrearMaterialSueloCenizas(texSueloCenizas, boundsPisoZona3);

            MeshRenderer rendererPisoZona3 = pisoZona3.GetComponent<MeshRenderer>();
            if (rendererPisoZona3 != null)
            {
                Undo.RecordObject(rendererPisoZona3, "Aplicar suelo de cenizas agrietadas a PisoSombrioZona3");
                rendererPisoZona3.sharedMaterial = matSueloCenizas;
                EditorUtility.SetDirty(rendererPisoZona3);
            }

            // 2. Materiales PBR corregidos para los modelos GLB de Zona 3 Oscuridad.
            Material matCristal = CrearMaterialGlbCorregido(
                RutaCristalGlb,
                RutaMatCristal,
                "Mat_Cristal_Corrupcion_Fixed",
                0.05f,
                0.65f,
                0.35f,
                true,
                "#6A2CA8");
            Material matArbol = CrearMaterialGlbCorregido(
                RutaArbolGlb,
                RutaMatArbol,
                "Mat_Arbol_Marchito_Fixed",
                0f,
                0.88f,
                0.12f,
                false,
                null);
            Material matPilar = CrearMaterialGlbCorregido(
                RutaPilarGlb,
                RutaMatPilar,
                "Mat_Pilar_Corrupto_Fixed",
                0f,
                0.85f,
                0.15f,
                false,
                null);
            Material matRaices = CrearMaterialGlbCorregido(
                RutaRaicesGlb,
                RutaMatRaices,
                "Mat_Raices_Corruptas_Fixed",
                0f,
                0.88f,
                0.12f,
                false,
                null);
            Material matBarreraLlamas = CrearMaterialGlbCorregido(
                RutaBarreraLlamasGlb,
                RutaMatBarreraLlamas,
                "Mat_Barrera_Llamas_Fixed",
                0f,
                0.55f,
                0.45f,
                true,
                "#9D3BFF");
            Material matHechizoLuz = CrearMaterialGlbCorregido(
                RutaHechizoLuzGlb,
                RutaMatHechizoLuz,
                "Mat_Hechizo_Luz_Fixed",
                0f,
                0.25f,
                0.75f,
                true,
                "#FFE885",
                2.5f);

            // 3. Limpia contenedores previos de Zona 3 si existen.
            EliminarObjetoSiExiste(escena, NombreZona3Oscuridad);
            EliminarObjetoSiExiste(escena, NombreZona3Biblioteca);
            EliminarObjetoSiExiste(escena, NombreZona3Purificacion);

            float sueloY = boundsPisoZona3.max.y;
            float centroX = boundsPisoZona3.center.x;
            float limiteMuro = boundsPisoZona3.extents.x - 0.15f;
            float zBarrera = barreraSombras != null ? barreraSombras.position.z : 120.5f;

            // 4. Fase 1: Zona3_Oscuridad (únicamente en Subzona 3A, antes de Barrera_Llamas_Moradas).
            GameObject zona3Oscuridad = new GameObject(NombreZona3Oscuridad);
            Undo.RegisterCreatedObjectUndo(zona3Oscuridad, "Crear " + NombreZona3Oscuridad);
            zona3Oscuridad.transform.position = Vector3.zero;
            zona3Oscuridad.SetActive(true);

            // 4a. Núcleos de Corrupción (3 obeliscos con CapsuleCollider limpio y receptor de hechizo de luz).
            CristalCorrupcionObjetivo[] cristales = ColocarCristalesCorrupcion(
                modeloCristal,
                matCristal,
                zona3Oscuridad.transform,
                centroX,
                sueloY,
                escena);

            // 4b. Bosque Marchito simétrico únicamente antes de Barrera_Llamas_Moradas (Subzona 3A).
            ColocarBosqueMarchito(
                modeloArbol,
                matArbol,
                zona3Oscuridad.transform,
                centroX,
                sueloY,
                limiteMuro,
                zBarrera,
                escena);

            // 4c. Pilares Corruptos únicamente antes de Barrera_Llamas_Moradas (Subzona 3A).
            ColocarPilaresCorruptos(
                modeloPilar,
                matPilar,
                zona3Oscuridad.transform,
                centroX,
                sueloY,
                limiteMuro,
                zBarrera,
                escena);

            // 4d. Raíces Corruptas únicamente antes de Barrera_Llamas_Moradas (Subzona 3A).
            ColocarRaicesCorruptas(
                modeloRaices,
                matRaices,
                zona3Oscuridad.transform,
                centroX,
                sueloY,
                limiteMuro,
                zBarrera,
                escena);

            // Limpia cualquier prop oscuro remanente más allá de Barrera_Llamas_Moradas (Subzona 3B / Biblioteca).
            LimpiarPropsOscurosEnBiblioteca(escena, zBarrera);

            // 5. Reemplaza visualmente BarreraSombras por Barrera_Llamas_Moradas.glb manteniendo su BoxCollider sólido.
            Transform contenedorVisualBarrera = ConfigurarBarreraLlamas3D(
                barreraSombras,
                zonaLuz,
                modeloBarreraLlamas,
                matBarreraLlamas,
                boundsPisoZona3,
                sueloY,
                escena);

            // 5b. Integra el modelo 3D Hechizo_Luz.glb en HechizoLuz y genera el prefab Proyectil_Hechizo_Luz.prefab.
            ConfigurarVisualHechizoLuz(escena, modeloHechizoLuz, matHechizoLuz);

            // 6. Subzona 3B: Zona3_Biblioteca (siempre visible detrás de la barrera, con suelo de losas claras y ambientación completa).
            GameObject zona3Biblioteca = new GameObject(NombreZona3Biblioteca);
            Undo.RegisterCreatedObjectUndo(zona3Biblioteca, "Crear " + NombreZona3Biblioteca);
            zona3Biblioteca.transform.position = new Vector3(centroX, sueloY, boundsPisoZona3.center.z);
            zona3Biblioteca.SetActive(true);
            SetupZona3BibliotecaBuilder.ConstruirBibliotecaElfica(
                zona3Biblioteca.transform,
                boundsPisoZona3,
                zBarrera,
                sueloY,
                metaAtril,
                senderoLuz,
                matHechizoLuz,
                escena);

            // 7. Controlador de purificación (solo desbloquea BarreraSombras al caer el 3.er cristal).
            GameObject controladorObj = new GameObject(NombreZona3Purificacion);
            Undo.RegisterCreatedObjectUndo(controladorObj, "Crear " + NombreZona3Purificacion);
            controladorObj.transform.position = new Vector3(centroX, sueloY + 1.2f, 111f);

            ParticleSystem particulas = CrearParticulasPurificacion(controladorObj.transform);
            Zona3PurificacionController controlador = controladorObj.AddComponent<Zona3PurificacionController>();
            controlador.zona3Biblioteca = zona3Biblioteca;
            controlador.cristalesCorrupcion = cristales;
            controlador.barreraSombras = barreraSombras != null ? barreraSombras.gameObject : null;
            controlador.contenedorVisualBarrera = contenedorVisualBarrera;

            List<GameObject> activarAlFinal = new List<GameObject>();
            if (luzVictoria != null) activarAlFinal.Add(luzVictoria.gameObject);
            controlador.objetosActivarAlPurificar = activarAlFinal.ToArray();

            controlador.renderersSueloZona3 = rendererPisoZona3 != null
                ? new Renderer[] { rendererPisoZona3 }
                : Array.Empty<Renderer>();
            controlador.materialSueloOscuro = matSueloCenizas;
            controlador.materialSueloLimpio = null;
            controlador.efectoPurificacion = particulas;
            EditorUtility.SetDirty(controlador);

            foreach (CristalCorrupcionObjetivo cristal in cristales)
            {
                if (cristal != null)
                {
                    cristal.controlador = controlador;
                    EditorUtility.SetDirty(cristal);
                }
            }

            EditorSceneManager.MarkSceneDirty(escena);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(escena))
            {
                throw new InvalidOperationException("Unity no pudo guardar SampleScene.");
            }

            Undo.CollapseUndoOperations(grupoUndo);
            Debug.Log("Zona 3 (Oscuridad y Biblioteca) configurada correctamente; SampleScene guardada.");
        }
        catch (Exception excepcion)
        {
            Undo.RevertAllDownToGroup(grupoUndo);
            Debug.LogException(excepcion);
            EditorUtility.DisplayDialog(
                "No se pudo configurar la Zona 3",
                "Se revirtieron los cambios. Revisa la Consola para ver el error.",
                "Aceptar");
        }
    }

    private static CristalCorrupcionObjetivo[] ColocarCristalesCorrupcion(
        GameObject modeloCristal,
        Material matCristal,
        Transform padre,
        float centroX,
        float sueloY,
        Scene escena)
    {
        // 1 obelisco central grande + 2 obeliscos laterales estratégicos antes de BarreraSombras.
        Vector3[] posiciones =
        {
            new Vector3(centroX, sueloY, 110.5f),
            new Vector3(centroX - 2.6f, sueloY, 114.8f),
            new Vector3(centroX + 2.6f, sueloY, 114.8f)
        };
        float[] alturas = { 3.8f, 2.8f, 2.8f };
        float[] rotaciones = { 0f, 35f, -35f };
        string[] nombres =
        {
            "Cristal_Corrupcion_Central",
            "Cristal_Corrupcion_Izq",
            "Cristal_Corrupcion_Der"
        };

        List<CristalCorrupcionObjetivo> creados = new List<CristalCorrupcionObjetivo>();
        for (int i = 0; i < posiciones.Length; i++)
        {
            GameObject nodoCristal = new GameObject(nombres[i]);
            Undo.RegisterCreatedObjectUndo(nodoCristal, "Crear " + nombres[i]);
            Undo.SetTransformParent(nodoCristal.transform, padre, "Agregar " + nombres[i]);
            nodoCristal.transform.position = posiciones[i];

            GameObject visual = InstanciarModeloEscalaAltura(
                modeloCristal,
                nodoCristal.transform,
                nombres[i] + "_Visual",
                alturas[i],
                posiciones[i],
                rotaciones[i],
                matCristal,
                escena);

            if (visual != null)
            {
                Bounds bounds;
                CapsuleCollider capsula = nodoCristal.AddComponent<CapsuleCollider>();
                if (ObtenerBoundsDeMalla(visual, out bounds))
                {
                    float radio = Mathf.Clamp(Mathf.Min(bounds.size.x, bounds.size.z) * 0.32f, 0.45f, 1.0f);
                    capsula.radius = radio;
                    capsula.height = Mathf.Max(bounds.size.y, radio * 2f);
                    capsula.center = new Vector3(0f, capsula.height * 0.5f, 0f);
                }
                else
                {
                    capsula.radius = 0.65f;
                    capsula.height = alturas[i];
                    capsula.center = new Vector3(0f, alturas[i] * 0.5f, 0f);
                }

                CristalCorrupcionObjetivo objetivo = nodoCristal.AddComponent<CristalCorrupcionObjetivo>();
                objetivo.impactosNecesarios = 1;
                EditorUtility.SetDirty(capsula);
                EditorUtility.SetDirty(objetivo);
                creados.Add(objetivo);
            }
        }

        return creados.ToArray();
    }

    private static Transform ConfigurarBarreraLlamas3D(
        Transform barreraSombras,
        Transform zonaLuz,
        GameObject modeloBarreraLlamas,
        Material matBarreraLlamas,
        Bounds boundsPisoZona3,
        float sueloY,
        Scene escena)
    {
        if (zonaLuz != null)
        {
            // Desactiva el trigger antiguo que destruía BarreraSombras directamente con el hechizo de luz.
            SpellZoneDeactivator[] deactivators = zonaLuz.GetComponents<SpellZoneDeactivator>();
            foreach (SpellZoneDeactivator deactivator in deactivators)
            {
                if (deactivator != null && deactivator.enabled)
                {
                    Undo.RecordObject(deactivator, "Desactivar SpellZoneDeactivator directo en ZonaLuz");
                    deactivator.enabled = false;
                    EditorUtility.SetDirty(deactivator);
                }
            }

            SpellZone[] spellZones = zonaLuz.GetComponents<SpellZone>();
            foreach (SpellZone zone in spellZones)
            {
                if (zone != null && zone.enabled)
                {
                    Undo.RecordObject(zone, "Desactivar SpellZone directo en ZonaLuz");
                    zone.enabled = false;
                    EditorUtility.SetDirty(zone);
                }
            }
        }

        if (barreraSombras == null)
        {
            return null;
        }

        // Deja únicamente el BoxCollider sólido en BarreraSombras, sin scripts destructibles ni receptores de luz.
        MonoBehaviour[] scriptsMuro = barreraSombras.GetComponents<MonoBehaviour>();
        foreach (MonoBehaviour script in scriptsMuro)
        {
            if (script != null)
            {
                Undo.DestroyObjectImmediate(script);
            }
        }

        BoxCollider colMuro = barreraSombras.GetComponent<BoxCollider>();
        if (colMuro != null)
        {
            Undo.RecordObject(colMuro, "Asegurar BoxCollider sólido en BarreraSombras");
            colMuro.enabled = true;
            colMuro.isTrigger = false;
            EditorUtility.SetDirty(colMuro);
        }

        // Oculta la malla opaca provisional del muro para que se vea únicamente la barrera de llamas 3D.
        MeshRenderer rendererMuro = barreraSombras.GetComponent<MeshRenderer>();
        if (rendererMuro != null && rendererMuro.enabled)
        {
            Undo.RecordObject(rendererMuro, "Ocultar malla opaca de BarreraSombras");
            rendererMuro.enabled = false;
            EditorUtility.SetDirty(rendererMuro);
        }

        Undo.RecordObject(barreraSombras.gameObject, "Activar BarreraSombras");
        barreraSombras.gameObject.SetActive(true);
        EditorUtility.SetDirty(barreraSombras.gameObject);

        // Limpia hijos visuales anteriores en BarreraSombras.
        for (int i = barreraSombras.childCount - 1; i >= 0; i--)
        {
            Transform hijo = barreraSombras.GetChild(i);
            if (hijo.name == NombreContenedorBarrera
                || hijo.name.StartsWith("BarreraLlamas", StringComparison.Ordinal)
                || hijo.name == "LlamasBarreraSombras")
            {
                Undo.DestroyObjectImmediate(hijo.gameObject);
            }
        }

        // Contenedor anclado al suelo (y = sueloY) que compensa la escala no uniforme de BarreraSombras.
        GameObject contenedor = new GameObject(NombreContenedorBarrera);
        Undo.RegisterCreatedObjectUndo(contenedor, "Crear " + NombreContenedorBarrera);
        Undo.SetTransformParent(contenedor.transform, barreraSombras, "Agregar contenedor de barrera de llamas");
        contenedor.transform.position = new Vector3(boundsPisoZona3.center.x, sueloY, barreraSombras.position.z);
        contenedor.transform.localRotation = Quaternion.identity;
        Vector3 escalaPadre = barreraSombras.lossyScale;
        contenedor.transform.localScale = new Vector3(
            Mathf.Abs(escalaPadre.x) > 0.0001f ? 1f / escalaPadre.x : 1f,
            Mathf.Abs(escalaPadre.y) > 0.0001f ? 1f / escalaPadre.y : 1f,
            Mathf.Abs(escalaPadre.z) > 0.0001f ? 1f / escalaPadre.z : 1f);

        // 2 instancias simétricas lado a lado para cubrir todo el ancho del pasillo sin huecos.
        float anchoCorredor = Mathf.Max(boundsPisoZona3.size.x, 10.2f);
        float anchoSegmento = anchoCorredor * 0.52f;
        float altoObjetivo = 3.9f;
        float profundidadObjetivo = 0.95f;
        float[] lados = { -1f, 1f };
        string[] nombresSegmento = { "BarreraLlamas_Izq", "BarreraLlamas_Der" };

        for (int i = 0; i < lados.Length; i++)
        {
            GameObject instancia = PrefabUtility.InstantiatePrefab(modeloBarreraLlamas, escena) as GameObject;
            if (instancia == null)
            {
                continue;
            }

            Undo.RegisterCreatedObjectUndo(instancia, "Crear " + nombresSegmento[i]);
            Undo.SetTransformParent(instancia.transform, contenedor.transform, "Agregar " + nombresSegmento[i]);
            instancia.name = nombresSegmento[i];
            instancia.transform.localPosition = Vector3.zero;
            instancia.transform.localRotation = Quaternion.identity;
            instancia.transform.localScale = Vector3.one;

            Bounds bounds;
            if (!ObtenerBoundsDeMalla(instancia, out bounds)
                || bounds.size.x <= 0.0001f
                || bounds.size.y <= 0.0001f
                || bounds.size.z <= 0.0001f)
            {
                Undo.DestroyObjectImmediate(instancia);
                continue;
            }

            // Alinea el eje más ancho de la barrera de llamas a lo largo de X (de muro a muro).
            if (bounds.size.z > bounds.size.x * 1.15f)
            {
                instancia.transform.Rotate(0f, 90f, 0f, Space.World);
                ObtenerBoundsDeMalla(instancia, out bounds);
            }

            if (i == 1)
            {
                // Espejo/rotación simétrica en la segunda mitad para evitar repetición visual rígida.
                instancia.transform.Rotate(0f, 180f, 0f, Space.World);
                ObtenerBoundsDeMalla(instancia, out bounds);
            }

            Vector3 factores = new Vector3(
                anchoSegmento / bounds.size.x,
                altoObjetivo / bounds.size.y,
                Mathf.Min(profundidadObjetivo / bounds.size.z, anchoSegmento / bounds.size.x));

            Quaternion rotInv = Quaternion.Inverse(instancia.transform.localRotation);
            Vector3 ejeX = rotInv * Vector3.right;
            Vector3 ejeY = rotInv * Vector3.up;
            Vector3 ejeZ = rotInv * Vector3.forward;
            Vector3 factoresLocales = new Vector3(
                Mathf.Abs(ejeX.x) * factores.x + Mathf.Abs(ejeY.x) * factores.y + Mathf.Abs(ejeZ.x) * factores.z,
                Mathf.Abs(ejeX.y) * factores.x + Mathf.Abs(ejeY.y) * factores.y + Mathf.Abs(ejeZ.y) * factores.z,
                Mathf.Abs(ejeX.z) * factores.x + Mathf.Abs(ejeY.z) * factores.y + Mathf.Abs(ejeZ.z) * factores.z);
            instancia.transform.localScale = Vector3.Scale(instancia.transform.localScale, factoresLocales);

            if (!ObtenerBoundsDeMalla(instancia, out bounds))
            {
                Undo.DestroyObjectImmediate(instancia);
                continue;
            }

            float centroXObjetivo = boundsPisoZona3.center.x + lados[i] * (anchoCorredor * 0.25f);
            Vector3 correccion = new Vector3(
                centroXObjetivo - bounds.center.x,
                sueloY - bounds.min.y,
                barreraSombras.position.z - bounds.center.z);
            instancia.transform.position += correccion;

            AsignarMaterialAMeshRenderers(instancia, matBarreraLlamas);
            LimpiarCollidersVisuales(instancia);
            EditorUtility.SetDirty(instancia);
        }

        // Anima la malla 3D de base (vaivén en Y, pulso de emisión y scroll de textura).
        LlamasOscilantes animador = contenedor.AddComponent<LlamasOscilantes>();
        animador.velocidadOscilacionY = 4f;
        animador.amplitudOscilacionY = 0.08f;
        animador.velocidadPulsoEmision = 3f;
        animador.rangoPulsoEmision = 0.4f;
        EditorUtility.SetDirty(animador);

        // Cortina de fuego vivo, chispas ascendentes y luz morada sobre toda la barrera.
        CrearParticulasFuegoVivoBarrera(contenedor.transform, anchoCorredor);
        return contenedor.transform;
    }

    private static void CrearParticulasFuegoVivoBarrera(Transform contenedorBarrera, float anchoCorredor)
    {
        Material matParticula = AssetDatabase.GetBuiltinExtraResource<Material>("Default-ParticleSystem.mat")
            ?? AssetDatabase.GetBuiltinExtraResource<Material>("Default-Particle.mat");
        float anchoEmision = Mathf.Max(1f, anchoCorredor - 0.35f);

        // 1. Cortina principal de fuego vivo (Barrera_Llamas_Particulas).
        GameObject fuegoObj = new GameObject("Barrera_Llamas_Particulas");
        Undo.RegisterCreatedObjectUndo(fuegoObj, "Crear Barrera_Llamas_Particulas");
        Undo.SetTransformParent(fuegoObj.transform, contenedorBarrera, "Agregar Barrera_Llamas_Particulas");
        fuegoObj.transform.localPosition = new Vector3(0f, 0.15f, 0f);
        fuegoObj.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        fuegoObj.transform.localScale = Vector3.one;

        ParticleSystem psFuego = fuegoObj.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule mainFuego = psFuego.main;
        mainFuego.playOnAwake = true;
        mainFuego.loop = true;
        mainFuego.duration = 2.0f;
        mainFuego.simulationSpace = ParticleSystemSimulationSpace.World;
        mainFuego.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.0f);
        mainFuego.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.0f);
        mainFuego.startSize = new ParticleSystem.MinMaxCurve(0.85f, 1.35f);
        mainFuego.maxParticles = 320;

        ParticleSystem.EmissionModule emisionFuego = psFuego.emission;
        emisionFuego.rateOverTime = 100f;
        emisionFuego.SetBursts(new[]
        {
            new ParticleSystem.Burst(0.25f, (short)8, (short)14, 0, 0.7f)
        });

        ParticleSystem.ShapeModule shapeFuego = psFuego.shape;
        shapeFuego.shapeType = ParticleSystemShapeType.Box;
        shapeFuego.scale = new Vector3(anchoEmision, 0.4f, 0.35f);

        ParticleSystem.VelocityOverLifetimeModule velFuego = psFuego.velocityOverLifetime;
        velFuego.enabled = true;
        velFuego.space = ParticleSystemSimulationSpace.World;
        velFuego.x = new ParticleSystem.MinMaxCurve(-0.45f, 0.45f);
        velFuego.y = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
        velFuego.z = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);

        ParticleSystem.SizeOverLifetimeModule sizeFuego = psFuego.sizeOverLifetime;
        sizeFuego.enabled = true;
        AnimationCurve curvaTamano = new AnimationCurve(
            new Keyframe(0f, 0.78f),
            new Keyframe(0.25f, 1.05f),
            new Keyframe(0.70f, 0.55f),
            new Keyframe(1f, 0.06f));
        sizeFuego.size = new ParticleSystem.MinMaxCurve(1f, curvaTamano);

        ParticleSystem.ColorOverLifetimeModule colorFuego = psFuego.colorOverLifetime;
        colorFuego.enabled = true;
        Gradient gradienteFuego = new Gradient();
        gradienteFuego.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.467f, 1f), 0f),         // #FF77FF
                new GradientColorKey(new Color(0.616f, 0.231f, 1f), 0.32f),  // #9D3BFF
                new GradientColorKey(new Color(0.294f, 0f, 0.510f), 0.72f),  // #4B0082
                new GradientColorKey(Color.black, 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.95f, 0f),
                new GradientAlphaKey(0.90f, 0.35f),
                new GradientAlphaKey(0.55f, 0.72f),
                new GradientAlphaKey(0f, 1f)
            });
        colorFuego.color = new ParticleSystem.MinMaxGradient(gradienteFuego);

        ParticleSystem.NoiseModule noiseFuego = psFuego.noise;
        noiseFuego.enabled = true;
        noiseFuego.strength = 0.2f;
        noiseFuego.frequency = 0.5f;
        noiseFuego.scrollSpeed = 0.6f;

        ParticleSystemRenderer rendFuego = fuegoObj.GetComponent<ParticleSystemRenderer>();
        if (rendFuego != null && matParticula != null)
        {
            rendFuego.sharedMaterial = matParticula;
        }

        // 2. Partículas secundarias: chispas y briznas mágicas ascendentes más rápidas.
        GameObject chispasObj = new GameObject("Barrera_Llamas_Chispas");
        Undo.RegisterCreatedObjectUndo(chispasObj, "Crear Barrera_Llamas_Chispas");
        Undo.SetTransformParent(chispasObj.transform, fuegoObj.transform, "Agregar Barrera_Llamas_Chispas");
        chispasObj.transform.localPosition = Vector3.zero;
        chispasObj.transform.localRotation = Quaternion.identity;
        chispasObj.transform.localScale = Vector3.one;

        ParticleSystem psChispas = chispasObj.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule mainChispas = psChispas.main;
        mainChispas.playOnAwake = true;
        mainChispas.loop = true;
        mainChispas.duration = 2.0f;
        mainChispas.simulationSpace = ParticleSystemSimulationSpace.World;
        mainChispas.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.2f);
        mainChispas.startSpeed = new ParticleSystem.MinMaxCurve(3.0f, 4.0f);
        mainChispas.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.24f);
        mainChispas.maxParticles = 160;

        ParticleSystem.EmissionModule emisionChispas = psChispas.emission;
        emisionChispas.rateOverTime = 35f;

        ParticleSystem.ShapeModule shapeChispas = psChispas.shape;
        shapeChispas.shapeType = ParticleSystemShapeType.Box;
        shapeChispas.scale = new Vector3(anchoEmision, 0.4f, 0.35f);

        ParticleSystem.ColorOverLifetimeModule colorChispas = psChispas.colorOverLifetime;
        colorChispas.enabled = true;
        Gradient gradienteChispas = new Gradient();
        gradienteChispas.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.78f, 1f), 0f),
                new GradientColorKey(new Color(0.616f, 0.231f, 1f), 0.45f),
                new GradientColorKey(new Color(0.294f, 0f, 0.510f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0.85f, 0.5f),
                new GradientAlphaKey(0f, 1f)
            });
        colorChispas.color = new ParticleSystem.MinMaxGradient(gradienteChispas);

        ParticleSystem.NoiseModule noiseChispas = psChispas.noise;
        noiseChispas.enabled = true;
        noiseChispas.strength = 0.2f;
        noiseChispas.frequency = 0.5f;
        noiseChispas.scrollSpeed = 0.8f;

        ParticleSystemRenderer rendChispas = chispasObj.GetComponent<ParticleSystemRenderer>();
        if (rendChispas != null && matParticula != null)
        {
            rendChispas.sharedMaterial = matParticula;
        }

        // 3. Luz morada de la barrera que se atenúa progresivamente al caer cada cristal.
        GameObject luzObj = new GameObject("LuzBarreraLlamas");
        Undo.RegisterCreatedObjectUndo(luzObj, "Crear LuzBarreraLlamas");
        Undo.SetTransformParent(luzObj.transform, contenedorBarrera, "Agregar LuzBarreraLlamas");
        luzObj.transform.localPosition = new Vector3(0f, 2.0f, -0.6f);

        Light luzBarrera = luzObj.AddComponent<Light>();
        luzBarrera.type = LightType.Point;
        luzBarrera.color = new Color(0.70f, 0.30f, 1f, 1f);
        luzBarrera.intensity = 3.5f;
        luzBarrera.range = 10f;
    }

    private static void ColocarBosqueMarchito(
        GameObject modeloArbol,
        Material matArbol,
        Transform padre,
        float centroX,
        float sueloY,
        float limiteMuro,
        float zBarrera,
        Scene escena)
    {
        float[] posicionesZ = { 104.0f, 112.5f };
        float[] alturas = { 5.0f, 5.2f };
        float xInicial = Mathf.Min(3.65f, limiteMuro - 1.1f);
        float margenCentro = 2.0f;

        int indice = 1;
        for (int par = 0; par < posicionesZ.Length; par++)
        {
            if (posicionesZ[par] >= zBarrera - 0.5f)
            {
                continue;
            }

            foreach (float lado in new[] { -1f, 1f })
            {
                string nombre = "Arbol_Marchito_" + indice;
                Vector3 basePos = new Vector3(centroX + (lado * xInicial), sueloY, posicionesZ[par]);
                float rotY = lado < 0f ? 25f * par : -25f * par + 180f;

                GameObject arbol = InstanciarModeloEscalaAltura(
                    modeloArbol,
                    padre,
                    nombre,
                    alturas[par],
                    basePos,
                    rotY,
                    matArbol,
                    escena);

                if (arbol != null)
                {
                    AjustarEntrePasilloYMuro(arbol.transform, centroX, lado, margenCentro, limiteMuro);
                }

                indice++;
            }
        }
    }

    private static void ColocarPilaresCorruptos(
        GameObject modeloPilar,
        Material matPilar,
        Transform padre,
        float centroX,
        float sueloY,
        float limiteMuro,
        float zBarrera,
        Scene escena)
    {
        float[] posicionesZ = { 99.0f, 119.2f };
        float[] alturas = { 4.2f, 4.2f };
        float xPilar = Mathf.Min(3.9f, limiteMuro - 0.85f);

        int indice = 1;
        for (int par = 0; par < posicionesZ.Length; par++)
        {
            if (posicionesZ[par] >= zBarrera - 0.5f)
            {
                continue;
            }

            foreach (float lado in new[] { -1f, 1f })
            {
                string nombre = "Pilar_Corrupto_" + indice;
                Vector3 basePos = new Vector3(centroX + (lado * xPilar), sueloY, posicionesZ[par]);
                float rotY = lado < 0f ? 90f : -90f;

                GameObject pilar = InstanciarModeloEscalaAltura(
                    modeloPilar,
                    padre,
                    nombre,
                    alturas[par],
                    basePos,
                    rotY,
                    matPilar,
                    escena);

                if (pilar != null)
                {
                    AjustarEntrePasilloYMuro(pilar.transform, centroX, lado, 2.3f, limiteMuro);
                }

                indice++;
            }
        }
    }

    private static void ColocarRaicesCorruptas(
        GameObject modeloRaices,
        Material matRaices,
        Transform padre,
        float centroX,
        float sueloY,
        float limiteMuro,
        float zBarrera,
        Scene escena)
    {
        System.Random rng = new System.Random(20260303);
        float[] posicionesZ = { 101.5f, 108.0f, 116.5f };
        float xBorde = Mathf.Min(4.15f, limiteMuro - 0.55f);

        int indice = 1;
        foreach (float z in posicionesZ)
        {
            if (z >= zBarrera - 0.5f)
            {
                continue;
            }

            foreach (float lado in new[] { -1f, 1f })
            {
                string nombre = "Raices_Corruptas_" + indice;
                float altura = 1.3f + (float)rng.NextDouble() * 0.65f;
                float rotY = (float)rng.NextDouble() * 360f;
                Vector3 basePos = new Vector3(centroX + (lado * xBorde), sueloY, z);

                GameObject raiz = InstanciarModeloEscalaAltura(
                    modeloRaices,
                    padre,
                    nombre,
                    altura,
                    basePos,
                    rotY,
                    matRaices,
                    escena);

                if (raiz != null)
                {
                    AjustarEntrePasilloYMuro(raiz.transform, centroX, lado, 2.4f, limiteMuro);
                }

                indice++;
            }
        }
    }

    private static void LimpiarPropsOscurosEnBiblioteca(Scene escena, float zBarrera)
    {
        string[] prefijosOscuros = { "Arbol_Marchito", "Raices_Corruptas", "Pilar_Corrupto" };
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            Transform[] elementos = raiz.GetComponentsInChildren<Transform>(true);
            for (int i = elementos.Length - 1; i >= 0; i--)
            {
                Transform t = elementos[i];
                if (t == null || t.position.z <= zBarrera)
                {
                    continue;
                }

                foreach (string prefijo in prefijosOscuros)
                {
                    if (t.name.StartsWith(prefijo, StringComparison.OrdinalIgnoreCase))
                    {
                        Undo.DestroyObjectImmediate(t.gameObject);
                        break;
                    }
                }
            }
        }
    }

    private static void ConfigurarVisualHechizoLuz(
        Scene escena,
        GameObject modeloHechizoLuz,
        Material matHechizoLuz)
    {
        // 1. Reemplaza la esfera provisional del orbe HechizoLuz en SampleScene.
        Transform hechizoLuzEscena = BuscarEnEscena(escena, "HechizoLuz");
        if (hechizoLuzEscena != null)
        {
            MeshRenderer rendererProvisional = hechizoLuzEscena.GetComponent<MeshRenderer>();
            if (rendererProvisional != null && rendererProvisional.enabled)
            {
                Undo.RecordObject(rendererProvisional, "Ocultar esfera provisional de HechizoLuz");
                rendererProvisional.enabled = false;
                EditorUtility.SetDirty(rendererProvisional);
            }

            // Limpia hijos visuales anteriores de Hechizo_Luz si se reejecuta el menú.
            for (int i = hechizoLuzEscena.childCount - 1; i >= 0; i--)
            {
                Transform hijo = hechizoLuzEscena.GetChild(i);
                if (hijo.name == "HechizoLuz_Visual"
                    || hijo.name == "LuzDoradaHechizo"
                    || hijo.name == "ChispasDoradasHechizo")
                {
                    Undo.DestroyObjectImmediate(hijo.gameObject);
                }
            }

            MontarVisualOrbeLuz(hechizoLuzEscena, modeloHechizoLuz, matHechizoLuz, 0.72f, false, escena);
        }

        // 2. Crea/actualiza el prefab Proyectil_Hechizo_Luz.prefab listo para disparos de Elowen.
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
        {
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        }

        GameObject tempProyectil = new GameObject("Proyectil_Hechizo_Luz");
        try
        {
            SphereCollider trigger = tempProyectil.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.35f;

            MontarVisualOrbeLuz(tempProyectil.transform, modeloHechizoLuz, matHechizoLuz, 0.55f, true, escena);

            PrefabUtility.SaveAsPrefabAsset(tempProyectil, RutaPrefabProyectilLuz);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(tempProyectil);
        }
    }

    private static void MontarVisualOrbeLuz(
        Transform padre,
        GameObject modeloHechizoLuz,
        Material matHechizoLuz,
        float diametroObjetivo,
        bool incluirTrail,
        Scene escena)
    {
        GameObject visual = PrefabUtility.InstantiatePrefab(modeloHechizoLuz, escena) as GameObject;
        if (visual != null)
        {
            Undo.RegisterCreatedObjectUndo(visual, "Crear visual Hechizo_Luz");
            Undo.SetTransformParent(visual.transform, padre, "Agregar visual Hechizo_Luz");
            visual.name = "HechizoLuz_Visual";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;

            Bounds bounds;
            if (ObtenerBoundsDeMalla(visual, out bounds))
            {
                float maxDim = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
                if (maxDim > 0.0001f)
                {
                    float factor = diametroObjetivo / maxDim;
                    visual.transform.localScale *= factor;
                }

                if (ObtenerBoundsDeMalla(visual, out bounds))
                {
                    visual.transform.position += (padre.position - bounds.center);
                }
            }

            AsignarMaterialAMeshRenderers(visual, matHechizoLuz);
            LimpiarCollidersVisuales(visual);

            HechizoLuzVisual rotador = visual.AddComponent<HechizoLuzVisual>();
            rotador.velocidadRotacion = new Vector3(180f, 360f, 90f);
            EditorUtility.SetDirty(visual);
        }

        // Point Light suave color dorado (#FFD966).
        GameObject luzObj = new GameObject("LuzDoradaHechizo");
        Undo.RegisterCreatedObjectUndo(luzObj, "Crear luz dorada del hechizo");
        Undo.SetTransformParent(luzObj.transform, padre, "Agregar luz dorada del hechizo");
        luzObj.transform.localPosition = Vector3.zero;
        Light luz = luzObj.AddComponent<Light>();
        luz.type = LightType.Point;
        Color colorLuz;
        if (!ColorUtility.TryParseHtmlString("#FFD966", out colorLuz))
        {
            colorLuz = new Color(1f, 0.851f, 0.4f, 1f);
        }
        luz.color = colorLuz;
        luz.intensity = 2.4f;
        luz.range = 6.5f;

        // Chispas doradas alrededor del orbe/proyectil.
        Material matParticula = AssetDatabase.GetBuiltinExtraResource<Material>("Default-ParticleSystem.mat")
            ?? AssetDatabase.GetBuiltinExtraResource<Material>("Default-Particle.mat");

        GameObject chispasObj = new GameObject("ChispasDoradasHechizo");
        Undo.RegisterCreatedObjectUndo(chispasObj, "Crear chispas doradas del hechizo");
        Undo.SetTransformParent(chispasObj.transform, padre, "Agregar chispas doradas del hechizo");
        chispasObj.transform.localPosition = Vector3.zero;

        ParticleSystem ps = chispasObj.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = true;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.9f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.95f, 0.65f, 1f),
            new Color(1f, 0.80f, 0.30f, 0.9f));
        main.maxParticles = 60;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 24f;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.28f;

        ParticleSystemRenderer rendPs = chispasObj.GetComponent<ParticleSystemRenderer>();
        if (rendPs != null && matParticula != null)
        {
            rendPs.sharedMaterial = matParticula;
        }

        if (incluirTrail)
        {
            TrailRenderer trail = padre.gameObject.AddComponent<TrailRenderer>();
            trail.time = 0.35f;
            trail.startWidth = 0.28f;
            trail.endWidth = 0.02f;
            if (matParticula != null)
            {
                trail.sharedMaterial = matParticula;
            }
            Gradient gradTrail = new Gradient();
            gradTrail.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.91f, 0.52f), 0f),
                    new GradientColorKey(new Color(1f, 0.72f, 0.22f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.9f, 0f),
                    new GradientAlphaKey(0f, 1f)
                });
            trail.colorGradient = gradTrail;
        }
    }

    private static void ColocarGuardianBiblioteca(
        GameObject modeloGuardian,
        Material matGuardian,
        Material matDoradoIndicador,
        Transform padreBiblioteca,
        Transform metaAtril,
        float centroX,
        float sueloY,
        Scene escena)
    {
        // Coloca al Guardián a un lado del atril/libro final de la Biblioteca, mirando hacia la entrada (-Z).
        Vector3 posAtril = metaAtril != null
            ? metaAtril.position
            : new Vector3(centroX, sueloY, 130.5f);
        Vector3 posBaseGuardian = new Vector3(posAtril.x - 2.1f, sueloY, posAtril.z - 0.8f);

        GameObject guardianRoot = new GameObject("Guardian_Biblioteca_NPC");
        Undo.RegisterCreatedObjectUndo(guardianRoot, "Crear Guardian_Biblioteca_NPC");
        Undo.SetTransformParent(guardianRoot.transform, padreBiblioteca, "Agregar Guardian_Biblioteca_NPC");
        guardianRoot.transform.position = posBaseGuardian;
        guardianRoot.transform.rotation = Quaternion.LookRotation(new Vector3(0.25f, 0f, -1f), Vector3.up);

        // Modelo 3D apoyado a ras del suelo y escalado a estatura élfica (~1.95 m), sin colliders en hijos.
        GameObject visual = InstanciarModeloEscalaAltura(
            modeloGuardian,
            guardianRoot.transform,
            "Guardian_Biblioteca_Visual",
            1.95f,
            posBaseGuardian,
            0f,
            matGuardian,
            escena);

        if (visual != null)
        {
            visual.transform.localRotation = Quaternion.identity;
            Bounds bounds;
            if (ObtenerBoundsDeMalla(visual, out bounds))
            {
                Vector3 corr = new Vector3(
                    posBaseGuardian.x - bounds.center.x,
                    sueloY - bounds.min.y,
                    posBaseGuardian.z - bounds.center.z);
                visual.transform.position += corr;
            }
        }

        // CapsuleCollider sólido para que el jugador no atraviese al Guardián.
        CapsuleCollider colSolido = guardianRoot.AddComponent<CapsuleCollider>();
        colSolido.isTrigger = false;
        colSolido.radius = 0.42f;
        colSolido.height = 1.95f;
        colSolido.center = new Vector3(0f, 0.975f, 0f);

        // SphereCollider trigger (radio 3.0 m) para detectar la cercanía de Elowen.
        SphereCollider colInteraccion = guardianRoot.AddComponent<SphereCollider>();
        colInteraccion.isTrigger = true;
        colInteraccion.radius = 3.0f;
        colInteraccion.center = new Vector3(0f, 1.0f, 0f);

        // Indicador visual dorado sutil sobre su cabeza para señalar interacción.
        GameObject indicador = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Undo.RegisterCreatedObjectUndo(indicador, "Crear indicador dorado del Guardián");
        Undo.SetTransformParent(indicador.transform, guardianRoot.transform, "Agregar indicador del Guardián");
        indicador.name = "IndicadorInteraccion";
        indicador.transform.localPosition = new Vector3(0f, 2.35f, 0f);
        indicador.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
        indicador.transform.localScale = Vector3.one * 0.18f;
        Collider colIndicador = indicador.GetComponent<Collider>();
        if (colIndicador != null)
        {
            Undo.DestroyObjectImmediate(colIndicador);
        }
        MeshRenderer rendIndicador = indicador.GetComponent<MeshRenderer>();
        if (rendIndicador != null && matDoradoIndicador != null)
        {
            rendIndicador.sharedMaterial = matDoradoIndicador;
        }

        Light luzIndicador = indicador.AddComponent<Light>();
        luzIndicador.type = LightType.Point;
        luzIndicador.color = new Color(1f, 0.851f, 0.4f, 1f);
        luzIndicador.intensity = 1.8f;
        luzIndicador.range = 3.5f;

        // Partículas doradas al reclamar la recompensa.
        GameObject psObj = new GameObject("ParticulasRecompensaGuardian");
        Undo.RegisterCreatedObjectUndo(psObj, "Crear partículas de recompensa del Guardián");
        Undo.SetTransformParent(psObj.transform, guardianRoot.transform, "Agregar partículas de recompensa");
        psObj.transform.localPosition = new Vector3(0f, 1.2f, 0f);

        ParticleSystem psRecompensa = psObj.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = psRecompensa.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 2.2f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 5.0f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.94f, 0.58f, 1f),
            new Color(1f, 0.78f, 0.25f, 1f));
        main.maxParticles = 120;

        ParticleSystem.EmissionModule emission = psRecompensa.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)90) });

        ParticleSystem.ShapeModule shape = psRecompensa.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.8f;

        ParticleSystemRenderer rendPs = psObj.GetComponent<ParticleSystemRenderer>();
        Material matParticula = AssetDatabase.GetBuiltinExtraResource<Material>("Default-ParticleSystem.mat")
            ?? AssetDatabase.GetBuiltinExtraResource<Material>("Default-Particle.mat");
        if (rendPs != null && matParticula != null)
        {
            rendPs.sharedMaterial = matParticula;
        }

        // Componente de diálogo, postura natural (sin T-pose) y recompensa.
        GuardianBibliotecaNPC npc = guardianRoot.AddComponent<GuardianBibliotecaNPC>();
        npc.raizVisual = visual != null ? visual.transform : null;
        npc.indicadorInteractuar = indicador.transform;
        npc.efectoRecompensaDorada = psRecompensa;
        EditorUtility.SetDirty(npc);
    }

    private static GameObject InstanciarModeloEscalaAltura(
        GameObject modelo,
        Transform padre,
        string nombre,
        float alturaObjetivo,
        Vector3 posicionBase,
        float rotacionY,
        Material materialReemplazo,
        Scene escena)
    {
        GameObject instancia = PrefabUtility.InstantiatePrefab(modelo, escena) as GameObject;
        if (instancia == null)
        {
            Debug.LogWarning("No se pudo instanciar " + nombre + ".");
            return null;
        }

        Undo.RegisterCreatedObjectUndo(instancia, "Crear " + nombre);
        Undo.SetTransformParent(instancia.transform, padre, "Agregar " + nombre);
        Undo.RecordObject(instancia.transform, "Ajustar " + nombre);
        instancia.name = nombre;
        instancia.transform.localPosition = Vector3.zero;
        instancia.transform.localScale = Vector3.one;

        Bounds bounds;
        if (!ObtenerBoundsDeMalla(instancia, out bounds) || bounds.size.y <= 0.0001f)
        {
            Undo.DestroyObjectImmediate(instancia);
            Debug.LogWarning("El modelo " + modelo.name + " no tiene Bounds válidos.", modelo);
            return null;
        }

        float factor = alturaObjetivo / bounds.size.y;
        instancia.transform.localScale *= factor;

        if (Mathf.Abs(rotacionY) > 0.0001f)
        {
            instancia.transform.Rotate(0f, rotacionY, 0f, Space.World);
        }

        if (!ObtenerBoundsDeMalla(instancia, out bounds))
        {
            Undo.DestroyObjectImmediate(instancia);
            return null;
        }

        Vector3 correccion = new Vector3(
            posicionBase.x - bounds.center.x,
            posicionBase.y - bounds.min.y,
            posicionBase.z - bounds.center.z);
        instancia.transform.position += correccion;

        if (materialReemplazo != null)
        {
            AsignarMaterialAMeshRenderers(instancia, materialReemplazo);
        }

        LimpiarCollidersVisuales(instancia);
        EditorUtility.SetDirty(instancia);
        return instancia;
    }

    private static void AjustarEntrePasilloYMuro(
        Transform elemento,
        float centroX,
        float lado,
        float margenCentro,
        float limiteMuro)
    {
        Bounds bounds;
        if (!ObtenerBoundsDeMalla(elemento.gameObject, out bounds))
        {
            return;
        }

        float anchoDisponible = limiteMuro - margenCentro;
        float correccionX = 0f;

        if (bounds.size.x >= anchoDisponible)
        {
            float centroObjetivo = centroX + lado * (margenCentro + anchoDisponible * 0.5f);
            correccionX = centroObjetivo - bounds.center.x;
        }
        else if (lado < 0f)
        {
            float maxPermitido = centroX - margenCentro;
            float minPermitido = centroX - limiteMuro;
            if (bounds.max.x > maxPermitido)
            {
                correccionX = maxPermitido - bounds.max.x;
            }
            if (bounds.min.x + correccionX < minPermitido)
            {
                correccionX = minPermitido - bounds.min.x;
            }
        }
        else if (lado > 0f)
        {
            float minPermitido = centroX + margenCentro;
            float maxPermitido = centroX + limiteMuro;
            if (bounds.min.x < minPermitido)
            {
                correccionX = minPermitido - bounds.min.x;
            }
            if (bounds.max.x + correccionX > maxPermitido)
            {
                correccionX = maxPermitido - bounds.max.x;
            }
        }

        if (Mathf.Abs(correccionX) > 0.0001f)
        {
            Undo.RecordObject(elemento, "Ajustar posición lateral de " + elemento.name);
            elemento.position += Vector3.right * correccionX;
            EditorUtility.SetDirty(elemento);
        }
    }

    private static ParticleSystem CrearParticulasPurificacion(Transform padre)
    {
        GameObject obj = new GameObject("ParticulasPurificacionZona3");
        Undo.RegisterCreatedObjectUndo(obj, "Crear partículas de purificación Zona 3");
        Undo.SetTransformParent(obj.transform, padre, "Agregar partículas de purificación");
        obj.transform.localPosition = Vector3.zero;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 2.0f;
        main.startLifetime = 1.6f;
        main.startSpeed = 4.5f;
        main.startSize = 0.35f;
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.55f, 0.92f, 1f, 1f),
            new Color(1f, 0.92f, 0.62f, 1f));
        main.maxParticles = 120;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 80) });

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 2.5f;

        ParticleSystemRenderer renderer = obj.GetComponent<ParticleSystemRenderer>();
        if (renderer != null)
        {
            Material matParticula = AssetDatabase.GetBuiltinExtraResource<Material>("Default-ParticleSystem.mat")
                ?? AssetDatabase.GetBuiltinExtraResource<Material>("Default-Particle.mat");
            if (matParticula != null)
            {
                renderer.sharedMaterial = matParticula;
            }
        }

        return ps;
    }

    private static Texture2D CrearTexturaCenizasAgrietadas()
    {
        const int tamano = 512;
        const int celdas = 9;
        System.Random rng = new System.Random(20260309);

        // Semillas Voronoi periódicas para un patrón de grietas 100% tileable sin costuras.
        Vector2[,] semillas = new Vector2[celdas, celdas];
        for (int gx = 0; gx < celdas; gx++)
        {
            for (int gy = 0; gy < celdas; gy++)
            {
                semillas[gx, gy] = new Vector2(
                    gx + 0.15f + (float)rng.NextDouble() * 0.70f,
                    gy + 0.15f + (float)rng.NextDouble() * 0.70f);
            }
        }

        Color cenizaClara = new Color(0.847f, 0.835f, 0.816f, 1f);     // #D8D5D0
        Color cenizaMedia = new Color(0.663f, 0.643f, 0.620f, 1f);     // #A9A49E
        Color grietaCarbon = new Color(0.149f, 0.133f, 0.165f, 1f);    // #26222A
        Color fondoViolaceo = new Color(0.220f, 0.145f, 0.285f, 1f);   // matiz violáceo sutil en fisuras

        Texture2D tex = new Texture2D(tamano, tamano, TextureFormat.RGBA32, true);
        Color[] pixeles = new Color[tamano * tamano];

        for (int y = 0; y < tamano; y++)
        {
            float v = (float)y / tamano;
            for (int x = 0; x < tamano; x++)
            {
                float u = (float)x / tamano;

                // Perturbación orgánica periódica para grietas irregulares.
                float angU = u * Mathf.PI * 2f;
                float angV = v * Mathf.PI * 2f;
                float warpX = (Mathf.PerlinNoise(Mathf.Cos(angU) * 1.4f + 3.1f, Mathf.Sin(angV) * 1.4f + 5.7f) - 0.5f) * 0.42f;
                float warpY = (Mathf.PerlinNoise(Mathf.Sin(angU) * 1.4f + 8.3f, Mathf.Cos(angV) * 1.4f + 2.4f) - 0.5f) * 0.42f;

                float px = ((u * celdas + warpX) % celdas + celdas) % celdas;
                float py = ((v * celdas + warpY) % celdas + celdas) % celdas;
                int cx = Mathf.FloorToInt(px);
                int cy = Mathf.FloorToInt(py);

                float d1 = 999f;
                float d2 = 999f;
                for (int ox = -1; ox <= 1; ox++)
                {
                    for (int oy = -1; oy <= 1; oy++)
                    {
                        int nx = (cx + ox + celdas) % celdas;
                        int ny = (cy + oy + celdas) % celdas;
                        Vector2 s = semillas[nx, ny];
                        float sx = s.x + (cx + ox - nx);
                        float sy = s.y + (cy + oy - ny);
                        float dx = px - sx;
                        float dy = py - sy;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        if (dist < d1)
                        {
                            d2 = d1;
                            d1 = dist;
                        }
                        else if (dist < d2)
                        {
                            d2 = dist;
                        }
                    }
                }

                float borde = d2 - d1;
                float ruidoPolvo = Mathf.PerlinNoise(u * 14f + 1.3f, v * 14f + 4.2f);
                float granoFino = Mathf.PerlinNoise(u * 48f + 9.7f, v * 48f + 2.1f);
                Color colorCeniza = Color.Lerp(cenizaMedia, cenizaClara, Mathf.Clamp01(ruidoPolvo * 0.72f + granoFino * 0.28f));

                Color colorFinal;
                if (borde < 0.048f)
                {
                    // Fondo profundo de la fisura con sutil matiz violáceo sobre carbón.
                    float tFondo = Mathf.Clamp01(1f - (borde / 0.048f));
                    colorFinal = Color.Lerp(grietaCarbon, fondoViolaceo, tFondo * 0.55f);
                }
                else if (borde < 0.095f)
                {
                    // Transición polvorienta del borde de la grieta hacia la ceniza.
                    float tBorde = (borde - 0.048f) / (0.095f - 0.048f);
                    colorFinal = Color.Lerp(grietaCarbon, colorCeniza, Mathf.SmoothStep(0f, 1f, tBorde));
                }
                else
                {
                    colorFinal = colorCeniza;
                }

                pixeles[y * tamano + x] = colorFinal;
            }
        }

        tex.SetPixels(pixeles);
        tex.Apply();

        byte[] pngBytes = tex.EncodeToPNG();
        UnityEngine.Object.DestroyImmediate(tex);

        string rutaCompleta = Path.Combine(Directory.GetCurrentDirectory(), RutaTexSueloCenizas);
        File.WriteAllBytes(rutaCompleta, pngBytes);
        AssetDatabase.ImportAsset(RutaTexSueloCenizas, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);

        TextureImporter importer = AssetImporter.GetAtPath(RutaTexSueloCenizas) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Default;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.anisoLevel = 4;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Texture2D>(RutaTexSueloCenizas);
    }

    private static Material CrearMaterialSueloCenizas(Texture2D textura, Bounds boundsPisoZona3)
    {
        Shader shaderUrp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(shaderUrp);
        mat.name = "Mat_Suelo_Cenizas_Agrietadas";

        Vector2 tiling = new Vector2(
            Mathf.Max(1f, Mathf.Round(boundsPisoZona3.size.x / 3.4f)),
            Mathf.Max(1f, Mathf.Round(boundsPisoZona3.size.z / 3.4f)));

        if (textura != null)
        {
            if (mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", textura);
                mat.SetTextureScale("_BaseMap", tiling);
            }
            if (mat.HasProperty("_MainTex"))
            {
                mat.SetTexture("_MainTex", textura);
                mat.SetTextureScale("_MainTex", tiling);
            }
        }

        if (mat.HasProperty("_BaseColor"))
        {
            mat.SetColor("_BaseColor", Color.white);
        }
        if (mat.HasProperty("_Color"))
        {
            mat.SetColor("_Color", Color.white);
        }

        mat.DisableKeyword("_EMISSION");
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.SetColor("_EmissionColor", Color.black);
        }

        // Acabado totalmente mate (metallic = 0, smoothness = 0.08).
        if (mat.HasProperty("_Metallic"))
        {
            mat.SetFloat("_Metallic", 0f);
        }
        if (mat.HasProperty("_Smoothness"))
        {
            mat.SetFloat("_Smoothness", 0.08f);
        }
        if (mat.HasProperty("_Glossiness"))
        {
            mat.SetFloat("_Glossiness", 0.08f);
        }

        if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(RutaMatSueloCenizas) != null)
        {
            AssetDatabase.DeleteAsset(RutaMatSueloCenizas);
        }

        AssetDatabase.CreateAsset(mat, RutaMatSueloCenizas);
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();

        return AssetDatabase.LoadAssetAtPath<Material>(RutaMatSueloCenizas) ?? mat;
    }

    private static Material CrearMaterialGlbCorregido(
        string rutaGlb,
        string rutaSalida,
        string nombreMaterial,
        float metallic,
        float roughness,
        float smoothness,
        bool emitirRunas,
        string hexEmision,
        float intensidadEmision = 1f)
    {
        UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(rutaGlb);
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
            throw new InvalidOperationException(
                "No se encontró un material embebido dentro de " + rutaGlb + ".");
        }

        Material mat = new Material(originalMat);
        mat.name = nombreMaterial;

        if (mat.HasProperty("_BaseColor"))
        {
            mat.SetColor("_BaseColor", Color.white);
        }
        if (mat.HasProperty("baseColorFactor"))
        {
            mat.SetColor("baseColorFactor", Color.white);
        }
        if (mat.HasProperty("_Color"))
        {
            mat.SetColor("_Color", Color.white);
        }

        if (emitirRunas && !string.IsNullOrEmpty(hexEmision))
        {
            Color colorEmision;
            if (!ColorUtility.TryParseHtmlString(hexEmision, out colorEmision))
            {
                colorEmision = new Color(0.42f, 0.17f, 0.66f, 1f);
            }

            Color colorEmisionHdr = new Color(
                colorEmision.r * intensidadEmision,
                colorEmision.g * intensidadEmision,
                colorEmision.b * intensidadEmision,
                1f);

            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.SetColor("_EmissionColor", colorEmisionHdr);
            }
            if (mat.HasProperty("_EmissiveColor"))
            {
                mat.SetColor("_EmissiveColor", colorEmisionHdr);
            }
            if (mat.HasProperty("emissiveFactor"))
            {
                mat.SetColor("emissiveFactor", colorEmisionHdr);
            }
        }
        else
        {
            mat.DisableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.SetColor("_EmissionColor", Color.black);
            }
            if (mat.HasProperty("_EmissiveColor"))
            {
                mat.SetColor("_EmissiveColor", Color.black);
            }
            if (mat.HasProperty("emissiveFactor"))
            {
                mat.SetColor("emissiveFactor", Color.black);
            }
        }

        if (mat.HasProperty("metallicFactor"))
        {
            mat.SetFloat("metallicFactor", metallic);
        }
        if (mat.HasProperty("_Metallic"))
        {
            mat.SetFloat("_Metallic", metallic);
        }
        if (mat.HasProperty("_MetallicFactor"))
        {
            mat.SetFloat("_MetallicFactor", metallic);
        }

        if (mat.HasProperty("roughnessFactor"))
        {
            mat.SetFloat("roughnessFactor", roughness);
        }
        if (mat.HasProperty("_RoughnessFactor"))
        {
            mat.SetFloat("_RoughnessFactor", roughness);
        }
        if (mat.HasProperty("_Roughness"))
        {
            mat.SetFloat("_Roughness", roughness);
        }
        if (mat.HasProperty("_Smoothness"))
        {
            mat.SetFloat("_Smoothness", smoothness);
        }
        if (mat.HasProperty("_Glossiness"))
        {
            mat.SetFloat("_Glossiness", smoothness);
        }

        if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(rutaSalida) != null)
        {
            AssetDatabase.DeleteAsset(rutaSalida);
        }

        AssetDatabase.CreateAsset(mat, rutaSalida);
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();

        return AssetDatabase.LoadAssetAtPath<Material>(rutaSalida) ?? mat;
    }

    private static GameObject CargarModeloGlb(string ruta)
    {
        GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (modelo == null)
        {
            AssetDatabase.ImportAsset(
                ruta,
                ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            modelo = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        }

        return modelo;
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

            Undo.RecordObject(renderer, "Asignar material corregido a " + instancia.name);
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
                Undo.RecordObject(collider, "Desactivar colisión decorativa");
                collider.enabled = false;
                EditorUtility.SetDirty(collider);
            }
        }
    }

    private static void EliminarObjetoSiExiste(Scene escena, string nombre)
    {
        Transform existente = BuscarEnEscena(escena, nombre);
        if (existente != null)
        {
            Undo.DestroyObjectImmediate(existente.gameObject);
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

    private static bool ObtenerBoundsRenderer(Transform objeto, out Bounds bounds)
    {
        Renderer[] renderers = objeto.GetComponentsInChildren<Renderer>(true);
        bool encontroBounds = false;
        bounds = new Bounds();

        foreach (Renderer renderer in renderers)
        {
            if (renderer == null || renderer.bounds.size.sqrMagnitude <= 0.000001f)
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
