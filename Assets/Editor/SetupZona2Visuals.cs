using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SetupZona2Visuals
{
    private const string CarpetaModelosZona2 = "Assets/Art/Environment/Zona2_Bosque";
    private const string CarpetaModelosBase = "Assets/Art/Environment";
    private const string RutaArbolElficoGlb = CarpetaModelosZona2 + "/Arbol_Elfico.glb";
    private const string RutaMaterialArbolElfico = CarpetaModelosZona2 + "/Mat_Arbol_Elfico_Fixed.mat";
    private const string RutaGazeboElficoGlb = CarpetaModelosZona2 + "/Gazebo_Elfico.glb";
    private const string RutaMaterialGazeboElfico = CarpetaModelosZona2 + "/Mat_Gazebo_Elfico_Fixed.mat";
    private const string ShaderUrpLit = "Universal Render Pipeline/Lit";
    private const string PrefijoVisual = "SetupZona2Visual_";
    private const string MarcaEmisionReducida = "ElowenEmissionScale";

    [MenuItem("Elowen/Configurar Visuales Zona 2")]
    private static void ConfigurarVisuales()
    {
        // La herramienta solo debe ejecutarse en edición y sobre SampleScene.
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog(
                "Configurar Zona 2",
                "Detén Play Mode antes de configurar los modelos.",
                "Aceptar");
            return;
        }

        Scene escena = SceneManager.GetActiveScene();
        if (!escena.IsValid() || escena.name != "SampleScene")
        {
            EditorUtility.DisplayDialog(
                "Configurar Zona 2",
                "Abre SampleScene y déjala como escena activa antes de continuar.",
                "Aceptar");
            return;
        }

        Transform decoracion = BuscarEnEscena(escena, "DecoracionZona2");
        Transform repisa = BuscarEnEscena(escena, "RepisaPlantas");
        Transform pisoZona2 = BuscarEnEscena(escena, "Piso_Conexion_Zona2");
        Transform pisoSuperior = BuscarEnEscena(escena, "Piso_Superior_Zona2");

        if (decoracion == null || repisa == null || pisoZona2 == null || pisoSuperior == null)
        {
            EditorUtility.DisplayDialog(
                "Configurar Zona 2",
                "Falta una referencia de Zona 2: DecoracionZona2, RepisaPlantas o alguno de sus pisos.",
                "Aceptar");
            return;
        }

        GameObject modeloFuenteLarga = BuscarModeloGlb("Fuente_Larga");
        GameObject modeloFuenteMini = BuscarModeloGlb("Fuente_Mini");
        GameObject modeloArbolElfico = BuscarModeloGlb("Arbol_Elfico");
        GameObject modeloGazeboElfico = BuscarModeloGlb("Gazebo_Elfico");
        GameObject modeloRocas = BuscarModeloGlb("Rocas");
        GameObject modeloArbolAntiguo = BuscarModelo("Arbol_Antiguo");
        GameObject modeloRocaMusgo = BuscarModelo("Roca_Musgo");
        GameObject modeloArcoRuinas = BuscarModelo("Arco_Ruinas");

        GameObject[] modelos =
        {
            modeloFuenteLarga,
            modeloFuenteMini,
            modeloArbolElfico,
            modeloGazeboElfico,
            modeloRocas,
            modeloArbolAntiguo,
            modeloRocaMusgo,
            modeloArcoRuinas
        };
        string[] nombresModelos =
        {
            "Fuente_Larga.glb",
            "Fuente_Mini.glb",
            "Arbol_Elfico.glb",
            "Gazebo_Elfico.glb",
            "Rocas.glb",
            "Arbol_Antiguo",
            "Roca_Musgo",
            "Arco_Ruinas"
        };
        string faltantes = "";
        for (int i = 0; i < modelos.Length; i++)
        {
            if (modelos[i] == null)
            {
                faltantes += (faltantes.Length == 0 ? "" : ", ") + nombresModelos[i];
            }
        }

        if (faltantes.Length > 0)
        {
            EditorUtility.DisplayDialog(
                "Configurar Zona 2",
                "No se encontraron estos modelos: " + faltantes
                + ". Confirma que glTFast terminó de importar los archivos GLB.",
                "Aceptar");
            return;
        }

        Shader shaderUrp = Shader.Find(ShaderUrpLit);
        if (shaderUrp == null)
        {
            EditorUtility.DisplayDialog(
                "Configurar Zona 2",
                "No se encontró el shader " + ShaderUrpLit + ". No se modificó la escena.",
                "Aceptar");
            return;
        }

        Bounds boundsRepisa;
        Bounds boundsPiso;
        Bounds boundsPisoSuperior;
        if (!ObtenerBoundsRenderer(repisa, out boundsRepisa)
            || !ObtenerBoundsRenderer(pisoZona2, out boundsPiso)
            || !ObtenerBoundsRenderer(pisoSuperior, out boundsPisoSuperior))
        {
            EditorUtility.DisplayDialog(
                "Configurar Zona 2",
                "No se pudieron leer los Renderer.bounds de la repisa o de los pisos.",
                "Aceptar");
            return;
        }

        Vector3 posicionArcoZona2 = ObtenerPosicionArco(
            decoracion,
            "Arco_Ruinas_EntradaZona2",
            new Vector3(0f, 0f, 48f));
        Vector3 posicionArcoZona3 = ObtenerPosicionArco(
            decoracion,
            "Arco_Ruinas_EntradaZona3",
            new Vector3(0f, 2.4f, 96.75f));
        Transform pisoZona3 = BuscarEnEscena(escena, "PisoSombrioZona3");
        Bounds boundsPisoZona3 = new Bounds();
        bool tienePisoZona3 = pisoZona3 != null && ObtenerBoundsRenderer(pisoZona3, out boundsPisoZona3);

        Undo.IncrementCurrentGroup();
        int grupoUndo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Configurar visuales de Zona 2");

        try
        {
            foreach (GameObject modelo in modelos)
            {
                if (modelo == modeloArbolElfico || modelo == modeloGazeboElfico)
                {
                    continue;
                }

                bool esGlb = modelo == modeloFuenteLarga
                    || modelo == modeloFuenteMini
                    || modelo == modeloRocas;
                VerificarMaterialesUrp(modelo, shaderUrp, esGlb);
            }

            Material materialArbolElfico = CrearMaterialArbolElfico();
            Material materialGazeboElfico = CrearMaterialGazeboElfico();

            EliminarDecoracionGenerada(decoracion);

            float sueloZona2 = boundsPiso.max.y;
            float sueloSuperiorZona2 = boundsPisoSuperior.max.y;
            float xFuenteMini = Mathf.Min(4.3f, boundsPisoSuperior.extents.x - 0.8f);
            float anchoFuenteLarga = boundsRepisa.size.x + 0.1f;
            float altoFuenteLarga = (boundsRepisa.max.y - sueloZona2) + 0.05f;
            Vector3 centroFuenteLarga = new Vector3(
                boundsRepisa.center.x,
                sueloZona2,
                boundsRepisa.min.z - 0.55f);

            CrearVisual(
                modeloFuenteLarga,
                decoracion,
                PrefijoVisual + "FuenteLarga",
                new Vector3(anchoFuenteLarga, altoFuenteLarga, 1.35f),
                centroFuenteLarga,
                false,
                true,
                escena,
                false,
                null,
                180f);

            Vector3 posicionArcoEntrada = decoracion.TransformPoint(posicionArcoZona2);
            posicionArcoEntrada.x = boundsPiso.center.x;
            posicionArcoEntrada.y = sueloZona2;

            Vector3 posicionArcoSalida = decoracion.TransformPoint(posicionArcoZona3);
            posicionArcoSalida.x = boundsPisoSuperior.center.x;
            posicionArcoSalida.y = sueloSuperiorZona2;
            if (tienePisoZona3)
            {
                posicionArcoSalida.z = boundsPisoZona3.min.z;
            }

            float anchoMuroAMuro = Mathf.Min(boundsPiso.size.x, 10f);
            CrearArcoRuinas(
                modeloArcoRuinas,
                decoracion,
                "Arco_Ruinas_EntradaZona2",
                posicionArcoEntrada,
                anchoMuroAMuro,
                escena);
            CrearArcoRuinas(
                modeloArcoRuinas,
                decoracion,
                "Arco_Ruinas_EntradaZona3",
                posicionArcoSalida,
                anchoMuroAMuro,
                escena);

            // Gazebo en la parte superior justo donde termina RepisaPlantas y arranca el camino de piedra.
            float zGazebo = boundsRepisa.max.z;
            float zPrimeraParejaArbolesSuperior = Mathf.Lerp(boundsRepisa.max.z, posicionArcoSalida.z, 0.30f);
            float zFuentesMini = (zGazebo + zPrimeraParejaArbolesSuperior) * 0.5f;

            CrearGazeboElfico(
                modeloGazeboElfico,
                materialGazeboElfico,
                decoracion,
                boundsPisoSuperior,
                zGazebo,
                sueloSuperiorZona2,
                escena);

            // Dos Fuente_Mini simétricas adosadas a los muros mirando hacia el centro del sendero (+90° y -90°).
            CrearVisual(
                modeloFuenteMini,
                decoracion,
                PrefijoVisual + "FuenteMiniIzq",
                Vector3.one * 1.3f,
                new Vector3(-xFuenteMini, sueloSuperiorZona2, zFuentesMini),
                true,
                true,
                escena,
                true,
                null,
                90f);
            CrearVisual(
                modeloFuenteMini,
                decoracion,
                PrefijoVisual + "FuenteMiniDer",
                Vector3.one * 1.3f,
                new Vector3(xFuenteMini, sueloSuperiorZona2, zFuentesMini),
                true,
                true,
                escena,
                true,
                null,
                -90f);

            DistribuirBosqueLateral(
                modeloArbolElfico,
                materialArbolElfico,
                modeloArbolAntiguo,
                decoracion,
                boundsPiso,
                boundsRepisa,
                posicionArcoEntrada,
                posicionArcoSalida,
                sueloZona2,
                sueloSuperiorZona2,
                escena);

            CrearCaminoPiedra(
                modeloRocas,
                modeloRocaMusgo,
                decoracion,
                posicionArcoSalida,
                boundsRepisa,
                sueloSuperiorZona2,
                escena);

            EditorSceneManager.MarkSceneDirty(escena);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(escena))
            {
                throw new InvalidOperationException("Unity no pudo guardar SampleScene.");
            }

            Undo.CollapseUndoOperations(grupoUndo);
            Debug.Log("Decoración de Zona 2 configurada con modelos GLB de glTFast; SampleScene guardada.");
        }
        catch (Exception excepcion)
        {
            Undo.RevertAllDownToGroup(grupoUndo);
            Debug.LogException(excepcion);
            EditorUtility.DisplayDialog(
                "No se pudo configurar Zona 2",
                "Se revirtieron los cambios. Revisa la Consola para ver el error.",
                "Aceptar");
        }
    }

    private static GameObject BuscarModelo(string nombre)
    {
        string[] carpetas = { CarpetaModelosZona2, CarpetaModelosBase };
        foreach (string carpeta in carpetas)
        {
            string[] resultados = AssetDatabase.FindAssets(
                nombre + " t:Model",
                new[] { carpeta });

            foreach (string guid in resultados)
            {
                string ruta = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(ruta) == nombre)
                {
                    return AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
                }
            }
        }

        return null;
    }

    private static GameObject BuscarModeloGlb(string nombre)
    {
        string ruta = CarpetaModelosZona2 + "/" + nombre + ".glb";
        GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (modelo == null)
        {
            // Fuerza glTFast a importar el archivo si Unity aún no creó su prefab.
            AssetDatabase.ImportAsset(
                ruta,
                ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            modelo = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        }

        return modelo;
    }

    private static void DistribuirBosqueLateral(
        GameObject arbolElfico,
        Material materialArbolElfico,
        GameObject arbolAntiguo,
        Transform decoracion,
        Bounds boundsPiso,
        Bounds boundsRepisa,
        Vector3 posicionArcoEntrada,
        Vector3 posicionArcoSalida,
        float sueloZona2,
        float sueloSuperior,
        Scene escena)
    {
        const float alturaArbol = 4.8f;
        float limiteMuro = boundsPiso.extents.x - 0.15f;
        float margenCamino = 1.75f;
        float xInicial = Mathf.Min(3.6f, limiteMuro - 1.1f);

        // 1 par simétrico de Arbol_Elfico en el patio inferior (sin rocas ni hongos).
        float zParInferior = Mathf.Lerp(posicionArcoEntrada.z, boundsRepisa.min.z, 0.45f);
        // 2 pares alineados y simétricos en el tramo superior antes del arco final.
        float zParSuperior1 = Mathf.Lerp(boundsRepisa.max.z, posicionArcoSalida.z, 0.30f);
        float zParSuperior2 = Mathf.Lerp(boundsRepisa.max.z, posicionArcoSalida.z, 0.68f);

        GameObject[] modelosPorPar =
        {
            arbolElfico,
            arbolAntiguo,
            arbolElfico
        };
        float[] zPorPar =
        {
            zParInferior,
            zParSuperior1,
            zParSuperior2
        };
        float[] sueloPorPar =
        {
            sueloZona2,
            sueloSuperior,
            sueloSuperior
        };

        int indice = 1;
        for (int par = 0; par < modelosPorPar.Length; par++)
        {
            GameObject modeloPar = modelosPorPar[par];
            bool esArbolElfico = modeloPar == arbolElfico;

            foreach (float lado in new[] { -1f, 1f })
            {
                string nombreArbol = PrefijoVisual + "ArbolLateral" + indice;
                Vector3 baseArbol = new Vector3(lado * xInicial, sueloPorPar[par], zPorPar[par]);

                bool arbolCreado = CrearVisual(
                    modeloPar,
                    decoracion,
                    nombreArbol,
                    new Vector3(alturaArbol, alturaArbol, alturaArbol),
                    baseArbol,
                    true,
                    true,
                    escena,
                    true,
                    esArbolElfico ? materialArbolElfico : null);

                if (arbolCreado)
                {
                    AjustarArbolEntreCaminoYMuro(
                        decoracion,
                        nombreArbol,
                        lado,
                        margenCamino,
                        limiteMuro);
                }

                indice++;
            }
        }
    }

    private static void CrearCaminoPiedra(
        GameObject rocasBosque,
        GameObject rocaMusgo,
        Transform decoracion,
        Vector3 posicionArcoSalida,
        Bounds boundsRepisa,
        float sueloSuperior,
        Scene escena)
    {
        // Semilla fija para que las losas sean orgánicas y reproducibles al reejecutar el menú.
        System.Random rng = new System.Random(202603);

        // 1. Cubre por completo la superficie superior verde de RepisaPlantas (de muro a muro).
        CubrirSuperficieRepisa(
            rocasBosque,
            rocaMusgo,
            decoracion,
            boundsRepisa,
            rng,
            escena);

        // 2. Camino de piedra limpio y ordenado únicamente arriba, hasta el segundo Arco_Ruinas.
        float zInicioSuperior = boundsRepisa.max.z - 0.35f;
        float zFinSuperior = posicionArcoSalida.z;

        if (zFinSuperior > zInicioSuperior + 0.5f)
        {
            ColocarTramoSendero(
                rocasBosque,
                rocaMusgo,
                decoracion,
                "CaminoLosaSup",
                zInicioSuperior,
                zFinSuperior,
                1.45f,
                0.45f,
                sueloSuperior,
                rng,
                escena);
        }
    }

    private static void CubrirSuperficieRepisa(
        GameObject rocasBosque,
        GameObject rocaMusgo,
        Transform decoracion,
        Bounds boundsRepisa,
        System.Random rng,
        Scene escena)
    {
        // Cuadrícula solapada de losas muy aplanadas (Y ≈ 0.05) de muro a muro sobre RepisaPlantas.
        const float pasoX = 1.45f;
        const float pasoZ = 1.30f;
        float minX = boundsRepisa.min.x + 0.45f;
        float maxX = boundsRepisa.max.x - 0.45f;
        float minZ = boundsRepisa.min.z + 0.35f;
        float maxZ = boundsRepisa.max.z - 0.25f;
        float ySuperficie = boundsRepisa.max.y + 0.015f;

        int indice = 1;
        int fila = 0;
        for (float z = minZ; z <= maxZ + 0.05f; z += pasoZ)
        {
            float zActual = Mathf.Min(z, maxZ);
            float desfaseFila = (fila % 2 == 1) ? pasoX * 0.35f : 0f;

            for (float x = minX - desfaseFila; x <= maxX + 0.35f; x += pasoX)
            {
                float xActual = Mathf.Clamp(x, boundsRepisa.min.x + 0.35f, boundsRepisa.max.x - 0.35f);
                GameObject modeloLosa = (indice % 2 == 0) ? rocaMusgo : rocasBosque;
                float ancho = RangoAleatorio(rng, 2.25f, 2.65f);
                float alto = RangoAleatorio(rng, 0.045f, 0.055f);
                float largo = RangoAleatorio(rng, 2.05f, 2.45f);
                float rotacionY = RangoAleatorio(rng, 0f, 360f);

                CrearVisual(
                    modeloLosa,
                    decoracion,
                    PrefijoVisual + "CaminoRepisaBase" + indice,
                    new Vector3(ancho, alto, largo),
                    new Vector3(xActual, ySuperficie, zActual),
                    false,
                    false,
                    escena,
                    false,
                    null,
                    rotacionY);

                indice++;
            }

            fila++;
        }
    }

    private static void ColocarTramoSendero(
        GameObject rocasBosque,
        GameObject rocaMusgo,
        Transform decoracion,
        string prefijoNombre,
        float zInicio,
        float zFin,
        float pasoZ,
        float rangoX,
        float superficieY,
        System.Random rng,
        Scene escena)
    {
        int indice = 1;
        for (float z = zInicio; z <= zFin + 0.05f; z += pasoZ)
        {
            float zActual = Mathf.Min(z, zFin);
            GameObject modeloLosa = (indice % 2 == 0) ? rocaMusgo : rocasBosque;

            float signo = (indice % 2 == 0) ? 1f : -1f;
            float offsetX = signo * RangoAleatorio(rng, rangoX * 0.15f, rangoX);
            float ancho = RangoAleatorio(rng, 1.35f, 1.75f);
            float alto = RangoAleatorio(rng, 0.045f, 0.055f);
            float largo = RangoAleatorio(rng, 1.15f, 1.45f);
            float rotacionY = RangoAleatorio(rng, 0f, 360f);

            CrearVisual(
                modeloLosa,
                decoracion,
                PrefijoVisual + prefijoNombre + indice,
                new Vector3(ancho, alto, largo),
                new Vector3(offsetX, superficieY + 0.02f, zActual),
                false,
                false,
                escena,
                false,
                null,
                rotacionY);

            indice++;
        }
    }

    private static float RangoAleatorio(System.Random rng, float min, float max)
    {
        return min + (float)rng.NextDouble() * (max - min);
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

    private static void VerificarMaterialesUrp(GameObject modelo, Shader shaderUrp, bool normalizarGlb)
    {
        Renderer[] renderers = modelo.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer renderer in renderers)
        {
            foreach (Material material in renderer.sharedMaterials)
            {
                if (material == null)
                {
                    Debug.LogWarning("Hay un material vacío en " + modelo.name + ".", modelo);
                    continue;
                }

                bool cambiarShader = material.shader != shaderUrp;
                if (!cambiarShader && !normalizarGlb)
                {
                    continue;
                }

                Texture texturaBase = ObtenerTextura(material, "_BaseMap", "baseColorTexture");
                if (texturaBase == null)
                {
                    texturaBase = material.mainTexture;
                }
                Color colorBase = ObtenerColorBase(material);
                Texture normal = ObtenerTextura(material, "_BumpMap", "_NormalMap");
                Texture emision = ObtenerTextura(material, "_EmissionMap", "emissiveTexture");
                string propiedadEmision = ObtenerPropiedadEmision(material);
                bool emisionActiva = material.IsKeywordEnabled("_EMISSION");
                bool emisionYaReducida = material.GetTag(MarcaEmisionReducida, false, "") == "0.25";
                Color colorEmision = propiedadEmision == null
                    ? Color.black
                    : material.GetColor(propiedadEmision);
                if (normalizarGlb && !emisionYaReducida)
                {
                    colorEmision *= 0.25f;
                }

                Undo.RecordObject(material, "Verificar material URP de " + modelo.name);
                if (cambiarShader)
                {
                    material.shader = shaderUrp;
                    if (texturaBase != null && material.HasProperty("_BaseMap"))
                    {
                        material.SetTexture("_BaseMap", texturaBase);
                    }
                    if (material.HasProperty("_BaseColor"))
                    {
                        material.SetColor("_BaseColor", colorBase);
                    }
                    if (texturaBase != null && material.HasProperty("baseColorTexture"))
                    {
                        material.SetTexture("baseColorTexture", texturaBase);
                    }
                    if (normal != null && material.HasProperty("_BumpMap"))
                    {
                        material.SetTexture("_BumpMap", normal);
                        material.EnableKeyword("_NORMALMAP");
                    }
                    if (emision != null && material.HasProperty("_EmissionMap"))
                    {
                        material.SetTexture("_EmissionMap", emision);
                    }
                    if (emisionActiva)
                    {
                        material.EnableKeyword("_EMISSION");
                    }
                }

                if (normalizarGlb)
                {
                    if (material.HasProperty("_BaseColor"))
                    {
                        material.SetColor("_BaseColor", Color.white);
                    }
                    else if (material.HasProperty("_Color"))
                    {
                        material.SetColor("_Color", Color.white);
                    }

                    if (material.HasProperty("_Metallic"))
                    {
                        material.SetFloat("_Metallic", 0f);
                    }
                    else if (material.HasProperty("_MetallicFactor"))
                    {
                        material.SetFloat("_MetallicFactor", 0f);
                    }
                    else if (material.HasProperty("metallicFactor"))
                    {
                        material.SetFloat("metallicFactor", 0f);
                    }

                    string propiedadEmisionDestino = ObtenerPropiedadEmision(material);
                    if (propiedadEmision != null && propiedadEmisionDestino != null)
                    {
                        material.SetColor(propiedadEmisionDestino, colorEmision);
                        material.SetOverrideTag(MarcaEmisionReducida, "0.25");
                        if (cambiarShader
                            && (emisionActiva || emision != null || colorEmision.maxColorComponent > 0.0001f))
                        {
                            material.EnableKeyword("_EMISSION");
                        }
                    }
                }

                EditorUtility.SetDirty(material);
            }
        }
    }

    private static Texture ObtenerTextura(Material material, string propiedadPrincipal, string alternativa)
        {
            if (material.HasProperty(propiedadPrincipal))
            {
                return material.GetTexture(propiedadPrincipal);
            }

            return material.HasProperty(alternativa)
                ? material.GetTexture(alternativa)
                : null;
        }

        private static Color ObtenerColorBase(Material material)
        {
            if (material.HasProperty("_BaseColor"))
            {
                return material.GetColor("_BaseColor");
            }

            return material.HasProperty("_Color") ? material.GetColor("_Color") : Color.white;
        }

        private static string ObtenerPropiedadEmision(Material material)
        {
            if (material.HasProperty("_EmissionColor"))
            {
                return "_EmissionColor";
            }

            if (material.HasProperty("_EmissiveColor"))
            {
                return "_EmissiveColor";
            }

            return material.HasProperty("emissiveFactor") ? "emissiveFactor" : null;
        }

        private static void AjustarArbolEntreCaminoYMuro(
            Transform decoracion,
            string nombre,
            float lado,
            float margenCamino,
            float limiteMuro)
        {
            Transform arbol = BuscarHijoDirecto(decoracion, nombre);
            Bounds boundsArbol;
            if (arbol == null || !ObtenerBoundsDeMalla(arbol.gameObject, out boundsArbol))
            {
                return;
            }

            float anchoDisponible = limiteMuro - margenCamino;
            float correccionX = 0f;

            if (boundsArbol.size.x >= anchoDisponible)
            {
                float centroObjetivoX = lado * (margenCamino + anchoDisponible * 0.5f);
                correccionX = centroObjetivoX - boundsArbol.center.x;
            }
            else if (lado < 0f)
            {
                if (boundsArbol.max.x > -margenCamino)
                {
                    correccionX = -margenCamino - boundsArbol.max.x;
                }
                if (boundsArbol.min.x + correccionX < -limiteMuro)
                {
                    correccionX = -limiteMuro - boundsArbol.min.x;
                }
            }
            else if (lado > 0f)
            {
                if (boundsArbol.min.x < margenCamino)
                {
                    correccionX = margenCamino - boundsArbol.min.x;
                }
                if (boundsArbol.max.x + correccionX > limiteMuro)
                {
                    correccionX = limiteMuro - boundsArbol.max.x;
                }
            }

            if (Mathf.Abs(correccionX) > 0.0001f)
            {
                Undo.RecordObject(arbol, "Ajustar árbol entre camino y muro");
                arbol.position += Vector3.right * correccionX;
                EditorUtility.SetDirty(arbol);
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

    private static Vector3 ObtenerPosicionArco(
        Transform decoracion,
        string nombre,
        Vector3 posicionPredeterminada)
    {
        Transform arcoAnterior = BuscarHijoDirecto(decoracion, nombre);
        return arcoAnterior != null ? arcoAnterior.localPosition : posicionPredeterminada;
    }

    private static void EliminarDecoracionGenerada(Transform decoracion)
    {
        // Reemplaza adornos generados, arcos anteriores y elementos sueltos previos,
        // conservando cualquier otro objeto de juego.
        string[] prefijosAReemplazar =
        {
            PrefijoVisual,
            "Arco_Ruinas",
            "Arbol_Antiguo",
            "Arbol_Elfico",
            "Gazebo_Elfico",
            "Roca_Musgo",
            "Rocas",
            "Hongos_Azules",
            "Fuente_"
        };

        for (int i = decoracion.childCount - 1; i >= 0; i--)
        {
            Transform hijo = decoracion.GetChild(i);
            foreach (string prefijo in prefijosAReemplazar)
            {
                if (hijo.name.StartsWith(prefijo, StringComparison.Ordinal))
                {
                    Undo.DestroyObjectImmediate(hijo.gameObject);
                    break;
                }
            }
        }
    }

    private static void CrearArcoRuinas(
        GameObject modeloArco,
        Transform decoracion,
        string nombre,
        Vector3 posicionBase,
        float anchoMuroAMuro,
        Scene escena)
    {
        GameObject instancia = PrefabUtility.InstantiatePrefab(modeloArco, escena) as GameObject;
        if (instancia == null)
        {
            Debug.LogWarning("No se pudo instanciar " + nombre + ".");
            return;
        }

        Undo.RegisterCreatedObjectUndo(instancia, "Crear " + nombre);
        Undo.SetTransformParent(instancia.transform, decoracion, "Agregar " + nombre);
        Undo.RecordObject(instancia.transform, "Ajustar " + nombre);
        instancia.transform.localPosition = Vector3.zero;
        instancia.transform.localScale = Vector3.one;

        Bounds bounds;
        if (!ObtenerBoundsDeMalla(instancia, out bounds)
            || bounds.size.x <= 0.0001f
            || bounds.size.y <= 0.0001f
            || bounds.size.z <= 0.0001f)
        {
            Undo.DestroyObjectImmediate(instancia);
            Debug.LogWarning("El modelo Arco_Ruinas no tiene Bounds válidos para " + nombre + ".", modeloArco);
            return;
        }

        // Asegura que el arco cruce el pasillo en X (de muro a muro) y el paso quede alineado con Z.
        if (bounds.size.z > bounds.size.x * 1.15f)
        {
            instancia.transform.Rotate(0f, 90f, 0f, Space.World);
            ObtenerBoundsDeMalla(instancia, out bounds);
        }

        float escalaBase = anchoMuroAMuro / bounds.size.x;
        float alturaObjetivo = Mathf.Clamp(bounds.size.y * escalaBase, 4.8f, 6.8f);
        float profundidadObjetivo = Mathf.Clamp(bounds.size.z * escalaBase, 1.4f, 2.4f);

        Vector3 factores = new Vector3(
            anchoMuroAMuro / bounds.size.x,
            alturaObjetivo / bounds.size.y,
            profundidadObjetivo / bounds.size.z);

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
            return;
        }

        Vector3 correccion = new Vector3(
            posicionBase.x - bounds.center.x,
            posicionBase.y - bounds.min.y,
            posicionBase.z - bounds.center.z);
        instancia.transform.position += correccion;
        instancia.name = nombre;
        instancia.SetActive(true);
        DesactivarCollidersVisuales(instancia);
        EditorUtility.SetDirty(instancia);

        if (ObtenerBoundsDeMalla(instancia, out bounds))
        {
            Debug.Log(
                nombre + ": ancho " + bounds.size.x.ToString("F2")
                + " m, alto " + bounds.size.y.ToString("F2")
                + " m, z=" + bounds.center.z.ToString("F2") + " m (sin colliders bloqueantes).",
                instancia);
        }
    }

    private static bool CrearVisual(
        GameObject modelo,
        Transform padre,
        string nombre,
        Vector3 tamanoObjetivo,
        Vector3 centroObjetivo,
        bool conservarProporcion,
        bool apoyarEnSuelo,
        Scene escena,
        bool escalarPorAltura = false,
        Material materialReemplazo = null,
        float rotacionY = 0f)
    {
        // Activa temporalmente el padre si es necesario para calcular los Bounds reales.
        bool padreEstabaActivo = padre.gameObject.activeSelf;
        if (!padreEstabaActivo)
        {
            Undo.RecordObject(padre.gameObject, "Preparar padre " + padre.name);
            padre.gameObject.SetActive(true);
        }

        GameObject instancia = null;
        try
        {
            instancia = PrefabUtility.InstantiatePrefab(modelo, escena) as GameObject;
            if (instancia == null)
            {
                Debug.LogWarning("No se pudo instanciar el modelo " + modelo.name + ".");
                return false;
            }

            Undo.RegisterCreatedObjectUndo(instancia, "Crear " + nombre);
            Undo.SetTransformParent(instancia.transform, padre, "Agregar " + nombre);
            Undo.RecordObject(instancia.transform, "Ajustar " + nombre);
            instancia.transform.localPosition = Vector3.zero;
            instancia.transform.localScale = Vector3.one;

            // Combina los Bounds de todas las mallas renderizables del modelo.
            Bounds bounds;
            if (!ObtenerBoundsDeMalla(instancia, out bounds))
            {
                Undo.DestroyObjectImmediate(instancia);
                Debug.LogWarning(
                    "El modelo " + modelo.name + " no tiene una malla y Renderer válidos; no se añadirá este adorno.",
                    modelo);
                return false;
            }

            if (bounds.size.x <= 0.0001f || bounds.size.y <= 0.0001f || bounds.size.z <= 0.0001f)
            {
                Undo.DestroyObjectImmediate(instancia);
                Debug.LogWarning(
                    "El modelo " + modelo.name + " tiene Bounds sin volumen suficiente para escalarlo.",
                    modelo);
                return false;
            }

            Vector3 factores = new Vector3(
                tamanoObjetivo.x / bounds.size.x,
                tamanoObjetivo.y / bounds.size.y,
                tamanoObjetivo.z / bounds.size.z);

            if (conservarProporcion)
            {
                float factor = escalarPorAltura
                    ? factores.y
                    : Mathf.Min(factores.x, Mathf.Min(factores.y, factores.z));
                instancia.transform.localScale *= factor;
            }
            else
            {
                Quaternion rotInv = Quaternion.Inverse(instancia.transform.localRotation);
                Vector3 ejeX = rotInv * Vector3.right;
                Vector3 ejeY = rotInv * Vector3.up;
                Vector3 ejeZ = rotInv * Vector3.forward;
                Vector3 factoresLocales = new Vector3(
                    Mathf.Abs(ejeX.x) * factores.x + Mathf.Abs(ejeY.x) * factores.y + Mathf.Abs(ejeZ.x) * factores.z,
                    Mathf.Abs(ejeX.y) * factores.x + Mathf.Abs(ejeY.y) * factores.y + Mathf.Abs(ejeZ.y) * factores.z,
                    Mathf.Abs(ejeX.z) * factores.x + Mathf.Abs(ejeY.z) * factores.y + Mathf.Abs(ejeZ.z) * factores.z);
                instancia.transform.localScale = Vector3.Scale(
                    instancia.transform.localScale,
                    factoresLocales);
            }

            if (Mathf.Abs(rotacionY) > 0.0001f)
            {
                instancia.transform.Rotate(0f, rotacionY, 0f, Space.World);
            }

            if (!ObtenerBoundsDeMalla(instancia, out bounds))
            {
                Undo.DestroyObjectImmediate(instancia);
                Debug.LogWarning("No se pudieron leer los Bounds de " + modelo.name + ".", modelo);
                return false;
            }

            Vector3 correccion = centroObjetivo - bounds.center;
            if (apoyarEnSuelo)
            {
                correccion.y = centroObjetivo.y - bounds.min.y;
            }
            instancia.transform.position += correccion;
            instancia.name = nombre;
            if (materialReemplazo != null)
            {
                AsignarMaterialAMeshRenderers(instancia, materialReemplazo);
            }
            DesactivarCollidersVisuales(instancia);
            return true;
        }
        finally
        {
            if (!padreEstabaActivo)
            {
                Undo.RecordObject(padre.gameObject, "Restaurar estado de " + padre.name);
                padre.gameObject.SetActive(false);
            }
        }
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

    private static Transform BuscarHijoDirecto(Transform padre, string nombre)
    {
        foreach (Transform hijo in padre)
        {
            if (hijo.name == nombre)
            {
                return hijo;
            }
        }

        return null;
    }

    private static void DesactivarCollidersVisuales(GameObject instancia)
    {
        // Solo desactiva colisiones de la instancia decorativa recién creada.
        Collider[] colliders = instancia.GetComponentsInChildren<Collider>(true);
        foreach (Collider collider in colliders)
        {
            if (collider.enabled)
            {
                Undo.RecordObject(collider, "Quitar colisión decorativa");
                collider.enabled = false;
                EditorUtility.SetDirty(collider);
            }
        }
    }

    private static void CrearGazeboElfico(
        GameObject modeloGazebo,
        Material materialGazebo,
        Transform decoracion,
        Bounds boundsPisoSuperior,
        float zGazebo,
        float sueloSuperior,
        Scene escena)
    {
        const float diametroObjetivo = 3.6f;
        const float alturaObjetivo = 4.2f;

        Vector3 posicionBase = new Vector3(boundsPisoSuperior.center.x, sueloSuperior, zGazebo);
        string nombreGazebo = PrefijoVisual + "GazeboElfico";

        bool creado = CrearVisual(
            modeloGazebo,
            decoracion,
            nombreGazebo,
            new Vector3(diametroObjetivo, alturaObjetivo, diametroObjetivo),
            posicionBase,
            false,
            true,
            escena,
            false,
            materialGazebo,
            0f);

        if (creado)
        {
            Transform gazebo = BuscarHijoDirecto(decoracion, nombreGazebo);
            if (gazebo != null)
            {
                // Elimina o desactiva todos los Collider del gazebo para garantizar paso libre sin tropezar.
                Collider[] colliders = gazebo.GetComponentsInChildren<Collider>(true);
                foreach (Collider collider in colliders)
                {
                    if (!PrefabUtility.IsPartOfPrefabInstance(collider))
                    {
                        Undo.DestroyObjectImmediate(collider);
                    }
                    else if (collider.enabled)
                    {
                        Undo.RecordObject(collider, "Desactivar colisión de Gazebo_Elfico");
                        collider.enabled = false;
                        EditorUtility.SetDirty(collider);
                    }
                }

                Bounds boundsGazebo;
                if (ObtenerBoundsDeMalla(gazebo.gameObject, out boundsGazebo))
                {
                    Debug.Log(
                        "Gazebo_Elfico (superior): diámetro " + boundsGazebo.size.x.ToString("F2") + "x"
                        + boundsGazebo.size.z.ToString("F2") + " m, alto " + boundsGazebo.size.y.ToString("F2")
                        + " m, z=" + boundsGazebo.center.z.ToString("F2")
                        + " m, base y=" + boundsGazebo.min.y.ToString("F2") + " m.",
                        gazebo);
                }
            }
        }
    }

    private static Material CrearMaterialArbolElfico()
    {
        return CrearMaterialGlbCorregido(
            RutaArbolElficoGlb,
            RutaMaterialArbolElfico,
            "Mat_Arbol_Elfico_Fixed",
            0.88f,
            0.12f);
    }

    private static Material CrearMaterialGazeboElfico()
    {
        return CrearMaterialGlbCorregido(
            RutaGazeboElficoGlb,
            RutaMaterialGazeboElfico,
            "Mat_Gazebo_Elfico_Fixed",
            0.85f,
            0.15f);
    }

    private static Material CrearMaterialGlbCorregido(
        string rutaGlb,
        string rutaMaterialSalida,
        string nombreMaterial,
        float roughness,
        float smoothness)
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
        CorregirPropiedadesMaterialGlb(mat, roughness, smoothness);

        if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(rutaMaterialSalida) != null)
        {
            AssetDatabase.DeleteAsset(rutaMaterialSalida);
        }

        AssetDatabase.CreateAsset(mat, rutaMaterialSalida);
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();

        return AssetDatabase.LoadAssetAtPath<Material>(rutaMaterialSalida) ?? mat;
    }

    private static void CorregirPropiedadesMaterialGlb(Material mat, float roughness, float smoothness)
    {
        // Mantiene intactas las texturas base (_BaseMap / baseColorTexture) y normaliza color base.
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

        // Desactiva por completo la emisión para evitar el aspecto lavado.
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

        // Ajusta metallic a 0 y acabado mate.
        if (mat.HasProperty("metallicFactor"))
        {
            mat.SetFloat("metallicFactor", 0f);
        }
        if (mat.HasProperty("_Metallic"))
        {
            mat.SetFloat("_Metallic", 0f);
        }
        if (mat.HasProperty("_MetallicFactor"))
        {
            mat.SetFloat("_MetallicFactor", 0f);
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
}
