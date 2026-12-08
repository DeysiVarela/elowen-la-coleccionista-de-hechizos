using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class DecoradorNivelEditor
{
    private const string RutaModelos = "Assets/Art/Environment/";
    private const string PrefijoGenerado = "DecoradorNivel_";

    private sealed class ReferenciasNivel
    {
        public Transform nivel;
        public Transform pisoInicio;
        public Transform pisoFinal;
        public Transform agua;
        public Transform paredIzquierda;
        public Transform paredDerecha;
        public Transform hechizoHielo;
        public SphereCollider hechizoCollider;
        public Transform player;
        public Transform spawnPoint;
        public Transform torre;
        public Transform meta;
    }

    private sealed class ReparacionMaterial
    {
        public Material material;
        public Texture2D textura;
        public bool usarEmision;
    }

    [MenuItem("Herramientas/Decorar Nivel Elowen")]
    private static void DecorarNivel()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog(
                "Decorar nivel",
                "Ejecuta esta herramienta en modo Edición, no durante el juego.",
                "Aceptar");
            return;
        }

        Scene escena = SceneManager.GetActiveScene();
        ReferenciasNivel referencias = BuscarReferencias(escena);
        string errorReferencias = ValidarReferencias(referencias);

        if (!string.IsNullOrEmpty(errorReferencias))
        {
            EditorUtility.DisplayDialog("No se pudo decorar el nivel", errorReferencias, "Aceptar");
            return;
        }

        GameObject arbol = CargarModelo("Arbol_Antiguo.fbx");
        GameObject hongos = CargarModelo("Hongos_Azules.fbx");
        GameObject roca = CargarModelo("Roca_Musgo.fbx");
        GameObject pedestal = CargarModelo("Pedestal_Runico.fbx");

        if (arbol == null || hongos == null || roca == null || pedestal == null)
        {
            return;
        }

        List<ReparacionMaterial> reparaciones;
        string errorMateriales = PrepararReparacionesMateriales(out reparaciones);
        if (!string.IsNullOrEmpty(errorMateriales))
        {
            EditorUtility.DisplayDialog("No se pudieron reparar los materiales", errorMateriales, "Aceptar");
            return;
        }

        List<Transform> anteriores = BuscarDecoracionAnterior(referencias.nivel);

        Undo.IncrementCurrentGroup();
        int grupoUndo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Decorar nivel de Elowen");

        try
        {
            foreach (Transform objeto in anteriores)
            {
                Undo.DestroyObjectImmediate(objeto.gameObject);
            }

            // Repara primero los materiales para que las instancias nuevas ya tengan sus texturas.
            AplicarReparacionesMateriales(reparaciones);

            GameObject contenedor = new GameObject("Decoracion_Ambiental");
            Undo.RegisterCreatedObjectUndo(contenedor, "Crear contenedor de decoración");
            Undo.SetTransformParent(
                contenedor.transform,
                referencias.nivel,
                "Agregar decoración a Nivel");

            System.Random azar = new System.Random(2026);
            System.Random azarArboles = new System.Random(2026);
            // Conserva los valores aleatorios que ya usaban rocas y hongos con ocho árboles.
            for (int i = 0; i < 16; i++)
            {
                azar.NextDouble();
            }

            Bounds suelo = CombinarBounds(
                ObtenerBounds(referencias.pisoInicio),
                ObtenerBounds(referencias.pisoFinal));
            Bounds paredIzquierda = ObtenerBounds(referencias.paredIzquierda);
            Bounds paredDerecha = ObtenerBounds(referencias.paredDerecha);
            Bounds rio = ObtenerBounds(referencias.agua);
            Transform referenciaFinal = referencias.torre != null
                ? referencias.torre
                : referencias.meta;
            Bounds boundsFinal = ObtenerBounds(referenciaFinal);
            float superficieSuelo = ObtenerBounds(referencias.pisoInicio).max.y;
            Transform puntoInicio = referencias.spawnPoint != null
                ? referencias.spawnPoint
                : referencias.player;
            Vector3 posicionPedestal = CalcularPosicionPedestal(
                ObtenerBounds(referencias.pisoInicio),
                rio,
                puntoInicio.position,
                superficieSuelo);

            if (referencias.torre == null)
            {
                Debug.LogWarning(
                    "No se encontró Torre_Antigua. Se usará Meta como referencia para la decoración final.");
            }

            GameObject instanciaPedestal = ColocarPedestal(
                pedestal,
                contenedor.transform,
                posicionPedestal,
                referencias.player != null ? referencias.player.position : puntoInicio.position,
                superficieSuelo);
            MoverHechizoSobrePedestal(
                referencias,
                instanciaPedestal,
                superficieSuelo);

            float[] posicionesZArboles = ObtenerPosicionesZArboles(
                suelo,
                paredIzquierda,
                paredDerecha,
                rio);
            List<Transform> arbolesColocados = ColocarArboles(
                arbol,
                contenedor.transform,
                suelo,
                paredIzquierda,
                paredDerecha,
                superficieSuelo,
                posicionesZArboles,
                azarArboles);
            ColocarRocas(
                roca,
                contenedor.transform,
                suelo,
                rio,
                boundsFinal,
                superficieSuelo,
                azar);
            ColocarHongos(
                hongos,
                contenedor.transform,
                suelo,
                rio,
                paredIzquierda,
                paredDerecha,
                boundsFinal,
                referenciaFinal,
                posicionPedestal,
                instanciaPedestal,
                superficieSuelo,
                arbolesColocados,
                azar);

            AssetDatabase.SaveAssets();
            Undo.CollapseUndoOperations(grupoUndo);
            EditorSceneManager.MarkSceneDirty(escena);
            Debug.Log("Decoración creada: 12 árboles, 6 rocas, 8 grupos de hongos y 1 pedestal.");
        }
        catch (Exception excepcion)
        {
            Undo.RevertAllDownToGroup(grupoUndo);
            Debug.LogException(excepcion);
            EditorUtility.DisplayDialog(
                "Error al decorar el nivel",
                "Se canceló la operación y se revirtió lo creado. Revisa la Consola para más detalles.",
                "Aceptar");
        }
    }

    private static ReferenciasNivel BuscarReferencias(Scene escena)
    {
        ReferenciasNivel referencias = new ReferenciasNivel();
        referencias.nivel = BuscarEnEscena(escena, null, "Nivel");
        referencias.pisoInicio = BuscarEnEscena(escena, referencias.nivel, "Piso_Inicio");
        referencias.pisoFinal = BuscarEnEscena(escena, referencias.nivel, "Piso_Final");
        referencias.agua = BuscarEnEscena(escena, referencias.nivel, "Agua");
        referencias.paredIzquierda = BuscarEnEscena(escena, referencias.nivel, "Pared_Izq");
        referencias.paredDerecha = BuscarEnEscena(escena, referencias.nivel, "Pared_Der");
        referencias.hechizoHielo = BuscarEnEscena(escena, referencias.nivel, "HechizoHielo");
        referencias.hechizoCollider = referencias.hechizoHielo != null
            ? referencias.hechizoHielo.GetComponent<SphereCollider>()
            : null;
        referencias.player = BuscarEnEscena(escena, referencias.nivel, "Player");
        referencias.spawnPoint = BuscarEnEscena(escena, referencias.nivel, "SpawnPoint");
        referencias.torre = BuscarEnEscena(escena, referencias.nivel, "Torre_Antigua");
        referencias.meta = BuscarEnEscena(escena, referencias.nivel, "Meta");
        return referencias;
    }

    private static Transform BuscarEnEscena(Scene escena, Transform preferido, string nombre)
    {
        if (preferido != null)
        {
            Transform hijo = BuscarDescendiente(preferido, nombre);
            if (hijo != null)
            {
                return hijo;
            }
        }

        // Algunos objetos de SampleScene están fuera de Nivel; se buscan también en la escena activa.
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

    private static string ValidarReferencias(ReferenciasNivel referencias)
    {
        if (referencias.nivel == null)
        {
            return "No se encontró el objeto padre 'Nivel' en la escena activa.";
        }

        List<string> faltantes = new List<string>();
        AgregarSiFalta(faltantes, referencias.pisoInicio, "Piso_Inicio");
        AgregarSiFalta(faltantes, referencias.pisoFinal, "Piso_Final");
        AgregarSiFalta(faltantes, referencias.agua, "Agua");
        AgregarSiFalta(faltantes, referencias.paredIzquierda, "Pared_Izq");
        AgregarSiFalta(faltantes, referencias.paredDerecha, "Pared_Der");
        AgregarSiFalta(faltantes, referencias.hechizoHielo, "HechizoHielo");
        if (referencias.hechizoCollider == null)
        {
            faltantes.Add("SphereCollider en HechizoHielo");
        }
        if (referencias.player == null && referencias.spawnPoint == null)
        {
            faltantes.Add("Player o SpawnPoint");
        }

        if (referencias.torre == null)
        {
            AgregarSiFalta(faltantes, referencias.meta, "Meta (referencia alternativa a Torre_Antigua)");
        }

        if (faltantes.Count > 0)
        {
            return "Faltan estos objetos en la jerarquía de la escena activa: "
                + string.Join(", ", faltantes.ToArray())
                + ". No se creó ningún objeto.";
        }

        return null;
    }

    private static void AgregarSiFalta(List<string> faltantes, Transform objeto, string nombre)
    {
        if (objeto == null)
        {
            faltantes.Add(nombre);
        }
    }

    private static GameObject CargarModelo(string nombreArchivo)
    {
        string ruta = RutaModelos + nombreArchivo;
        GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);

        if (modelo == null)
        {
            Debug.LogError("No se encontró el modelo requerido: " + ruta);
            EditorUtility.DisplayDialog(
                "Falta un modelo",
                "No se encontró el archivo:\n" + ruta,
                "Aceptar");
        }

        return modelo;
    }

    private static string PrepararReparacionesMateriales(out List<ReparacionMaterial> reparaciones)
    {
        reparaciones = new List<ReparacionMaterial>();

        string carpetaArbol = RutaModelos + "Arbol_Antiguo/";
        string carpetaHongos = RutaModelos + "Hongos_Azules/";
        string carpetaRoca = RutaModelos + "Roca_Musgo/";
        string carpetaPedestal = RutaModelos + "Pedestal_Runico/";

        string error = AgregarReparacionMaterial(
            reparaciones,
            carpetaArbol + "tripo_node_223db0b7-858d-4f30-a6cc-19f5ae3c69c2_material.002.mat",
            carpetaArbol + "Árbol_antiguo_basecolor.jpg",
            false);
        if (!string.IsNullOrEmpty(error)) return error;

        error = AgregarReparacionMaterial(
            reparaciones,
            carpetaHongos + "tripo_mat_4f036cce.mat",
            carpetaHongos + "Hongos_Azules_basecolor.jpg",
            true);
        if (!string.IsNullOrEmpty(error)) return error;

        error = AgregarReparacionMaterial(
            reparaciones,
            carpetaRoca + "tripo_mat_211c4e42.mat",
            carpetaRoca + "Roca_Musgo_basecolor.jpg",
            false);
        if (!string.IsNullOrEmpty(error)) return error;

        return AgregarReparacionMaterial(
            reparaciones,
            carpetaPedestal + "tripo_mat_51d5a41e.mat",
            carpetaPedestal + "Pedestal_Runico_basecolor.jpg",
            true);
    }

    private static string AgregarReparacionMaterial(
        List<ReparacionMaterial> reparaciones,
        string rutaMaterial,
        string rutaTextura,
        bool usarEmision)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(rutaMaterial);
        Texture2D textura = AssetDatabase.LoadAssetAtPath<Texture2D>(rutaTextura);

        if (material == null)
        {
            return "No se encontró el material:\n" + rutaMaterial;
        }

        if (textura == null)
        {
            return "No se encontró la textura de color:\n" + rutaTextura;
        }

        if (!material.HasProperty("_BaseMap"))
        {
            return "El shader del material no tiene la propiedad URP _BaseMap:\n" + rutaMaterial;
        }

        if (usarEmision &&
            (!material.HasProperty("_EmissionMap") || !material.HasProperty("_EmissionColor")))
        {
            return "El shader del material no permite emisión URP:\n" + rutaMaterial;
        }

        ReparacionMaterial reparacion = new ReparacionMaterial();
        reparacion.material = material;
        reparacion.textura = textura;
        reparacion.usarEmision = usarEmision;
        reparaciones.Add(reparacion);
        return null;
    }

    private static void AplicarReparacionesMateriales(List<ReparacionMaterial> reparaciones)
    {
        Color cianSuave = new Color(30f / 255f, 144f / 255f, 255f / 255f) * 0.5f;

        foreach (ReparacionMaterial reparacion in reparaciones)
        {
            Material material = reparacion.material;
            Undo.RecordObject(material, "Reparar material " + material.name);
            // La textura base aporta el color del modelo y también sirve como máscara de emisión.
            material.SetTexture("_BaseMap", reparacion.textura);

            if (reparacion.usarEmision)
            {
                material.SetTexture("_EmissionMap", reparacion.textura);
                material.SetColor("_EmissionColor", cianSuave);
                material.EnableKeyword("_EMISSION");
            }

            EditorUtility.SetDirty(material);
        }
    }

    private static List<Transform> BuscarDecoracionAnterior(Transform nivel)
    {
        List<Transform> resultado = new List<Transform>();
        BuscarDecoracionAnteriorEnHijos(nivel, resultado);
        return resultado;
    }

    private static void BuscarDecoracionAnteriorEnHijos(Transform padre, List<Transform> resultado)
    {
        for (int i = 0; i < padre.childCount; i++)
        {
            Transform hijo = padre.GetChild(i);

            if (EsDecoracionAnterior(hijo.name))
            {
                resultado.Add(hijo);
                continue;
            }

            if (!EsObjetoProtegido(hijo.name))
            {
                BuscarDecoracionAnteriorEnHijos(hijo, resultado);
            }
        }
    }

    private static bool EsDecoracionAnterior(string nombre)
    {
        return nombre == "Decoracion_Ambiental"
            || nombre.StartsWith(PrefijoGenerado, StringComparison.Ordinal)
            || nombre.StartsWith("Arbol_Antiguo", StringComparison.Ordinal)
            || nombre.StartsWith("Hongos_Azules", StringComparison.Ordinal)
            || nombre.StartsWith("Roca_Musgo", StringComparison.Ordinal)
            || nombre.StartsWith("Pedestal_Runico", StringComparison.Ordinal);
    }

    private static bool EsObjetoProtegido(string nombre)
    {
        return nombre == "Meta"
            || nombre == "HechizoHielo"
            || nombre == "PuenteHielo"
            || nombre == "KillZone"
            || nombre == "Torre_Antigua"
            || nombre == "Player"
            || nombre == "SpawnPoint";
    }

    private static Vector3 CalcularPosicionPedestal(
        Bounds pisoInicio,
        Bounds rio,
        Vector3 puntoInicio,
        float superficieSuelo)
    {
        // El grimorio queda a mitad de camino entre el inicio y la orilla más cercana del río.
        float bordeInicialRio = puntoInicio.z <= rio.center.z ? rio.min.z : rio.max.z;
        Vector3 posicion = new Vector3(
            pisoInicio.center.x,
            superficieSuelo,
            (puntoInicio.z + bordeInicialRio) * 0.5f);
        return posicion;
    }

    private static GameObject ColocarPedestal(
        GameObject modelo,
        Transform contenedor,
        Vector3 posicion,
        Vector3 jugador,
        float superficieSuelo)
    {
        Vector3 direccion = jugador - posicion;
        direccion.y = 0f;
        float yaw = direccion.sqrMagnitude > 0.001f
            ? Quaternion.LookRotation(direccion).eulerAngles.y
            : modelo.transform.eulerAngles.y;

        return CrearInstancia(
            modelo,
            contenedor,
            "Pedestal_Runico",
            posicion,
            RotacionConYaw(modelo, yaw),
            Vector3.one * 1.5f,
            superficieSuelo);
    }

    private static void MoverHechizoSobrePedestal(
        ReferenciasNivel referencias,
        GameObject pedestal,
        float superficieSuelo)
    {
        Bounds boundsPedestal = ObtenerBounds(pedestal.transform);
        Vector3 posicion = pedestal.transform.position;
        posicion.y = Mathf.Max(superficieSuelo, boundsPedestal.max.y + 0.15f);

        Undo.RecordObject(referencias.hechizoHielo, "Colocar HechizoHielo sobre el pedestal");
        referencias.hechizoHielo.position = posicion;
        EditorUtility.SetDirty(referencias.hechizoHielo);

        Undo.RecordObject(referencias.hechizoCollider, "Configurar recogida del grimorio");
        // El hechizo se recoge al entrar en su zona, aunque el collider no toque el pedestal.
        referencias.hechizoCollider.isTrigger = true;
        referencias.hechizoCollider.radius = 2f;
        EditorUtility.SetDirty(referencias.hechizoCollider);
    }

    private static List<Transform> ColocarArboles(
        GameObject modelo,
        Transform contenedor,
        Bounds suelo,
        Bounds izquierda,
        Bounds derecha,
        float superficieSuelo,
        float[] posicionesZ,
        System.Random azar)
    {
        // Usa las caras interiores de las paredes y deja las raíces dentro del piso.
        float xIzquierda = Mathf.Clamp(
            izquierda.max.x + 0.25f,
            suelo.min.x + 0.25f,
            suelo.center.x - 0.25f);
        float xDerecha = Mathf.Clamp(
            derecha.min.x - 0.25f,
            suelo.center.x + 0.25f,
            suelo.max.x - 0.25f);
        List<Transform> arbolesColocados = new List<Transform>();

        for (int i = 0; i < 6; i++)
        {
            GameObject arbolIzquierdo = CrearInstancia(
                modelo,
                contenedor,
                "Arbol_Antiguo_Izq_" + (i + 1).ToString("00"),
                new Vector3(xIzquierda, superficieSuelo, posicionesZ[i]),
                RotacionAleatoria(modelo, azar),
                Vector3.one * NumeroAleatorio(azar, 4.5f, 5.8f),
                superficieSuelo);
            GameObject arbolDerecho = CrearInstancia(
                modelo,
                contenedor,
                "Arbol_Antiguo_Der_" + (i + 1).ToString("00"),
                new Vector3(xDerecha, superficieSuelo, posicionesZ[i]),
                RotacionAleatoria(modelo, azar),
                Vector3.one * NumeroAleatorio(azar, 4.5f, 5.8f),
                superficieSuelo);

            arbolesColocados.Add(arbolIzquierdo.transform);
            arbolesColocados.Add(arbolDerecho.transform);
        }

        return arbolesColocados;
    }

    private static float[] ObtenerPosicionesZArboles(
        Bounds suelo,
        Bounds izquierda,
        Bounds derecha,
        Bounds rio)
    {
        float inicio = Mathf.Max(suelo.min.z + 1f, izquierda.min.z + 1f, derecha.min.z + 1f);
        float final = Mathf.Min(suelo.max.z - 1f, izquierda.max.z - 1f, derecha.max.z - 1f);
        float antesRio = rio.min.z - 0.35f;
        float despuesRio = rio.max.z + 0.35f;

        if (antesRio - inicio < 2f || final - despuesRio < 2f)
        {
            throw new InvalidOperationException(
                "No hay espacio suficiente para distribuir los árboles junto a las paredes y fuera del río.");
        }

        return new[]
        {
            inicio,
            Mathf.Lerp(inicio, antesRio, 0.5f),
            antesRio,
            despuesRio,
            Mathf.Lerp(despuesRio, final, 0.5f),
            final
        };
    }

    private static void ColocarRocas(
        GameObject modelo,
        Transform contenedor,
        Bounds suelo,
        Bounds rio,
        Bounds referenciaFinal,
        float superficieSuelo,
        System.Random azar)
    {
        float xIzquierda = Mathf.Max(suelo.min.x + 0.75f, -5f);
        float xDerecha = Mathf.Min(suelo.max.x - 0.75f, 5f);
        float zAntesRio = Mathf.Clamp(rio.min.z - 0.8f, suelo.min.z, suelo.max.z);
        float zDespuesRio = Mathf.Clamp(rio.max.z + 0.8f, suelo.min.z, suelo.max.z);
        float zTorre = Mathf.Clamp(referenciaFinal.center.z, suelo.min.z, suelo.max.z);

        Vector3[] posiciones =
        {
            new Vector3(xIzquierda, superficieSuelo, zAntesRio),
            new Vector3(xDerecha, superficieSuelo, zAntesRio),
            new Vector3(xIzquierda, superficieSuelo, zDespuesRio),
            new Vector3(xDerecha, superficieSuelo, zDespuesRio),
            new Vector3(xIzquierda, superficieSuelo, zTorre),
            new Vector3(xDerecha, superficieSuelo, zTorre)
        };

        for (int i = 0; i < posiciones.Length; i++)
        {
            GameObject instancia = CrearInstancia(
                modelo,
                contenedor,
                "Roca_Musgo_" + (i + 1).ToString("00"),
                posiciones[i],
                RotacionAleatoria(modelo, azar),
                Vector3.one * NumeroAleatorio(azar, 1.8f, 3f),
                superficieSuelo);

            if (i < 4)
            {
                AjustarRocaFueraDelRio(instancia, suelo, rio);
            }
        }
    }

    private static void AjustarRocaFueraDelRio(GameObject roca, Bounds suelo, Bounds rio)
    {
        Bounds boundsRoca = ObtenerBounds(roca.transform);
        float margenRio = 0.2f;
        float limiteMinimo = suelo.min.z + 0.5f;
        float limiteMaximo = suelo.max.z - 0.5f;

        if (roca.transform.position.z < rio.center.z)
        {
            limiteMaximo = Mathf.Min(limiteMaximo, rio.min.z - margenRio);
        }
        else
        {
            limiteMinimo = Mathf.Max(limiteMinimo, rio.max.z + margenRio);
        }

        if (boundsRoca.size.z > limiteMaximo - limiteMinimo)
        {
            throw new InvalidOperationException(
                "Una roca es demasiado grande para mantenerse en la orilla del río.");
        }

        float desplazamiento = 0f;
        if (boundsRoca.min.z < limiteMinimo)
        {
            desplazamiento = limiteMinimo - boundsRoca.min.z;
        }
        else if (boundsRoca.max.z > limiteMaximo)
        {
            desplazamiento = limiteMaximo - boundsRoca.max.z;
        }

        if (Mathf.Abs(desplazamiento) > 0.001f)
        {
            Undo.RecordObject(roca.transform, "Separar roca del río");
            roca.transform.position += Vector3.forward * desplazamiento;
            boundsRoca = ObtenerBounds(roca.transform);
        }

        if (boundsRoca.min.z < rio.min.z - margenRio - 0.01f &&
            boundsRoca.max.z > rio.min.z - margenRio + 0.01f)
        {
            throw new InvalidOperationException("No se pudo mantener una roca fuera del río.");
        }

        if (boundsRoca.min.z < rio.max.z + margenRio - 0.01f &&
            boundsRoca.max.z > rio.max.z + margenRio + 0.01f)
        {
            throw new InvalidOperationException("No se pudo mantener una roca fuera del río.");
        }
    }

    private static void ColocarHongos(
        GameObject modelo,
        Transform contenedor,
        Bounds suelo,
        Bounds rio,
        Bounds paredIzquierda,
        Bounds paredDerecha,
        Bounds referenciaFinal,
        Transform referenciaFinalTransform,
        Vector3 posicionPedestal,
        GameObject instanciaPedestal,
        float superficieSuelo,
        List<Transform> arbolesColocados,
        System.Random azar)
    {
        float xIzquierda = Mathf.Max(suelo.min.x + 0.8f, -4.1f);
        float xDerecha = Mathf.Min(suelo.max.x - 0.8f, 4.1f);
        float zAntesRio = Mathf.Clamp(rio.min.z - 1.5f, suelo.min.z + 0.5f, suelo.max.z - 0.5f);
        float zDespuesRio = Mathf.Clamp(rio.max.z + 1.5f, suelo.min.z + 0.5f, suelo.max.z - 0.5f);

        Vector3 direccionAdelante = Vector3.ProjectOnPlane(
            referenciaFinalTransform.forward,
            Vector3.up).normalized;
        if (direccionAdelante.sqrMagnitude < 0.001f)
        {
            direccionAdelante = Vector3.forward;
        }
        Vector3 direccionDerecha = Vector3.ProjectOnPlane(
            referenciaFinalTransform.right,
            Vector3.up).normalized;
        if (direccionDerecha.sqrMagnitude < 0.001f)
        {
            direccionDerecha = Vector3.right;
        }

        float radioAdelante = Mathf.Abs(direccionAdelante.x) * referenciaFinal.extents.x
            + Mathf.Abs(direccionAdelante.z) * referenciaFinal.extents.z;
        float radioDerecha = Mathf.Abs(direccionDerecha.x) * referenciaFinal.extents.x
            + Mathf.Abs(direccionDerecha.z) * referenciaFinal.extents.z;
        Vector3 centroEntrada = referenciaFinal.center
            - direccionAdelante * (radioAdelante + 1.5f);
        float distanciaLateralEntrada = radioDerecha + 1.25f;

        // Estas referencias mantienen sin cambios las posiciones originales de esos dos grupos.
        float inicioArboles = Mathf.Max(
            suelo.min.z + 1f,
            paredIzquierda.min.z + 1f,
            paredDerecha.min.z + 1f);
        float zFrenteArboles = Mathf.Lerp(inicioArboles, rio.min.z - 3f, 0.34f);
        float xFrenteArbolIzquierdo = paredIzquierda.center.x + 2f;
        float xFrenteArbolDerecho = paredDerecha.center.x - 2f;

        Vector3[] posiciones =
        {
            new Vector3(xIzquierda, superficieSuelo, zAntesRio),
            new Vector3(xDerecha, superficieSuelo, zDespuesRio),
            new Vector3(xFrenteArbolIzquierdo, superficieSuelo, zFrenteArboles),
            new Vector3(xFrenteArbolDerecho, superficieSuelo, zFrenteArboles),
            new Vector3(posicionPedestal.x - 2.5f, superficieSuelo, posicionPedestal.z + 0.8f),
            new Vector3(posicionPedestal.x + 2.5f, superficieSuelo, posicionPedestal.z + 0.8f),
            centroEntrada - direccionDerecha * distanciaLateralEntrada
                + Vector3.up * superficieSuelo,
            centroEntrada + direccionDerecha * distanciaLateralEntrada
                + Vector3.up * superficieSuelo
        };

        List<Bounds> boundsHongos = new List<Bounds>();
        Bounds boundsPedestal = ObtenerBounds(instanciaPedestal.transform);
        for (int i = 0; i < posiciones.Length; i++)
        {
            GameObject hongo = CrearInstancia(
                modelo,
                contenedor,
                "Hongos_Azules_" + (i + 1).ToString("00"),
                posiciones[i],
                RotacionAleatoria(modelo, azar),
                Vector3.one * NumeroAleatorio(azar, 1.2f, 2f),
                superficieSuelo);

            if (!MoverHongoAUnLugarVisible(
                hongo,
                posiciones[i],
                suelo,
                rio,
                superficieSuelo,
                arbolesColocados,
                boundsPedestal,
                boundsHongos))
            {
                throw new InvalidOperationException(
                    "No se encontró una posición sobre el piso y fuera del río para "
                    + hongo.name
                    + ".");
            }

            boundsHongos.Add(ObtenerBounds(hongo.transform));
        }
    }

    private static bool MoverHongoAUnLugarVisible(
        GameObject hongo,
        Vector3 posicionInicial,
        Bounds suelo,
        Bounds rio,
        float superficieSuelo,
        List<Transform> arbolesColocados,
        Bounds boundsPedestal,
        List<Bounds> boundsHongos)
    {
        // Prueba primero ubicaciones cercanas y amplía la búsqueda si hace falta.
        List<Vector2> desplazamientos = new List<Vector2>();
        desplazamientos.Add(Vector2.zero);

        for (float distancia = 0.75f; distancia <= 9f; distancia += 0.75f)
        {
            desplazamientos.Add(new Vector2(distancia, 0f));
            desplazamientos.Add(new Vector2(-distancia, 0f));
            desplazamientos.Add(new Vector2(0f, distancia));
            desplazamientos.Add(new Vector2(0f, -distancia));
            desplazamientos.Add(new Vector2(distancia, distancia));
            desplazamientos.Add(new Vector2(-distancia, distancia));
            desplazamientos.Add(new Vector2(distancia, -distancia));
            desplazamientos.Add(new Vector2(-distancia, -distancia));
        }

        Vector3 primeraPosicionSinTroncos = Vector3.zero;
        Vector3 primeraPosicionSegura = Vector3.zero;
        bool encontroPosicionSinTroncos = false;
        bool encontroPosicionSegura = false;
        Undo.RecordObject(hongo.transform, "Buscar espacio visible para hongos");

        foreach (Vector2 desplazamiento in desplazamientos)
        {
            Vector3 candidato = new Vector3(
                Mathf.Clamp(posicionInicial.x + desplazamiento.x, suelo.min.x + 0.5f, suelo.max.x - 0.5f),
                superficieSuelo,
                Mathf.Clamp(posicionInicial.z + desplazamiento.y, suelo.min.z + 0.5f, suelo.max.z - 0.5f));

            hongo.transform.position = candidato;

            Bounds boundsHongo = ObtenerBounds(hongo.transform);
            if (boundsHongo.min.x < suelo.min.x ||
                boundsHongo.max.x > suelo.max.x ||
                boundsHongo.min.z < suelo.min.z ||
                boundsHongo.max.z > suelo.max.z)
            {
                continue;
            }

            if (SeSuperponeEnXZ(boundsHongo, rio, 0.05f))
            {
                continue;
            }

            bool juntoAlTronco = false;
            foreach (Transform arbol in arbolesColocados)
            {
                // Se evita el tronco, pero no se bloquea toda la zona por el tamaño de la copa.
                if (Mathf.Abs(candidato.x - arbol.position.x) < 0.75f &&
                    Mathf.Abs(candidato.z - arbol.position.z) < 0.75f)
                {
                    juntoAlTronco = true;
                    break;
                }
            }

            if (juntoAlTronco ||
                SeSuperponeEnXZ(boundsHongo, boundsPedestal, 0.25f))
            {
                continue;
            }

            bool seSuperponeConHongo = false;
            foreach (Bounds boundsExistente in boundsHongos)
            {
                if (SeSuperponeEnXZ(boundsHongo, boundsExistente, 0.25f))
                {
                    seSuperponeConHongo = true;
                    break;
                }
            }

            bool seSuperponeConPedestal = SeSuperponeEnXZ(boundsHongo, boundsPedestal, 0.25f);
            if (!juntoAlTronco && !encontroPosicionSinTroncos)
            {
                primeraPosicionSinTroncos = candidato;
                encontroPosicionSinTroncos = true;
            }

            if (!encontroPosicionSegura)
            {
                primeraPosicionSegura = candidato;
                encontroPosicionSegura = true;
            }

            if (!juntoAlTronco && !seSuperponeConPedestal && !seSuperponeConHongo)
            {
                return true;
            }
        }

        // Si las zonas decorativas se solapan, prioriza no cubrir el paso ni el río.
        if (encontroPosicionSinTroncos)
        {
            hongo.transform.position = primeraPosicionSinTroncos;
            return true;
        }

        if (encontroPosicionSegura)
        {
            hongo.transform.position = primeraPosicionSegura;
            return true;
        }

        return false;
    }

    private static bool SeSuperponeEnXZ(Bounds primero, Bounds segundo, float margen)
    {
        bool seSuperponeX = primero.min.x < segundo.max.x + margen
            && primero.max.x > segundo.min.x - margen;
        bool seSuperponeZ = primero.min.z < segundo.max.z + margen
            && primero.max.z > segundo.min.z - margen;
        return seSuperponeX && seSuperponeZ;
    }

    private static GameObject CrearInstancia(
        GameObject modelo,
        Transform nivel,
        string nombre,
        Vector3 posicion,
        Quaternion rotacion,
        Vector3 escala,
        float superficieSuelo)
    {
        GameObject instancia = PrefabUtility.InstantiatePrefab(
            modelo,
            nivel.gameObject.scene) as GameObject;

        if (instancia == null)
        {
            throw new InvalidOperationException("No se pudo crear una instancia de " + modelo.name + ".");
        }

        Undo.RegisterCreatedObjectUndo(instancia, "Crear " + nombre);
        Undo.SetTransformParent(instancia.transform, nivel, "Agregar " + nombre + " a Nivel");
        instancia.name = PrefijoGenerado + nombre;

        Undo.RecordObject(instancia.transform, "Posicionar " + nombre);
        instancia.transform.position = posicion;
        instancia.transform.rotation = rotacion;
        instancia.transform.localScale = escala;

        DesactivarColliders(instancia);

        Bounds boundsModelo;
        if (ObtenerBounds(instancia.transform, out boundsModelo))
        {
            Undo.RecordObject(instancia.transform, "Apoyar " + nombre + " en el suelo");
            Vector3 posicionAjustada = instancia.transform.position;
            posicionAjustada.y += superficieSuelo - boundsModelo.min.y;
            instancia.transform.position = posicionAjustada;
        }

        return instancia;
    }

    private static void DesactivarColliders(GameObject instancia)
    {
        Collider[] colliders = instancia.GetComponentsInChildren<Collider>(true);

        foreach (Collider colisionador in colliders)
        {
            Undo.RecordObject(colisionador, "Desactivar colisionador decorativo");
            colisionador.enabled = false;
        }
    }

    private static Bounds ObtenerBounds(Transform objeto)
    {
        Bounds bounds;
        if (ObtenerBounds(objeto, out bounds))
        {
            return bounds;
        }

        throw new InvalidOperationException("El objeto '" + objeto.name + "' no tiene Renderer ni Collider.");
    }

    private static bool ObtenerBounds(Transform objeto, out Bounds bounds)
    {
        Renderer[] renderers = objeto.GetComponentsInChildren<Renderer>(true);
        if (CombinarBounds(renderers, out bounds))
        {
            return true;
        }

        Collider[] colliders = objeto.GetComponentsInChildren<Collider>(true);
        if (colliders.Length > 0)
        {
            bounds = colliders[0].bounds;
            for (int i = 1; i < colliders.Length; i++)
            {
                bounds.Encapsulate(colliders[i].bounds);
            }

            return true;
        }

        bounds = new Bounds(objeto.position, Vector3.zero);
        return false;
    }

    private static bool CombinarBounds(Renderer[] renderers, out Bounds bounds)
    {
        if (renderers.Length == 0)
        {
            bounds = new Bounds();
            return false;
        }

        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        return true;
    }

    private static Bounds CombinarBounds(Bounds primero, Bounds segundo)
    {
        primero.Encapsulate(segundo);
        return primero;
    }

    private static float NumeroAleatorio(System.Random azar, float minimo, float maximo)
    {
        return (float)(minimo + azar.NextDouble() * (maximo - minimo));
    }

    private static Quaternion RotacionAleatoria(GameObject prefab, System.Random azar)
    {
        Vector3 rotacionOriginal = prefab.transform.eulerAngles;
        float rotacionY = NumeroAleatorio(azar, 0f, 360f);

        return Quaternion.Euler(rotacionOriginal.x, rotacionY, rotacionOriginal.z);
    }

    private static Quaternion RotacionConYaw(GameObject prefab, float rotacionY)
    {
        Vector3 rotacionOriginal = prefab.transform.eulerAngles;
        return Quaternion.Euler(rotacionOriginal.x, rotacionY, rotacionOriginal.z);
    }
}
