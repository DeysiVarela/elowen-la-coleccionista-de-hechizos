using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SetupZona3BibliotecaBuilder
{
    private const string CarpetaBiblioteca = "Assets/Art/Environment/Zona3_Biblioteca";

    private const string RutaCupulaGlb = CarpetaBiblioteca + "/Cupula_Biblioteca.glb";
    private const string RutaColumnaGlb = CarpetaBiblioteca + "/Columna_Elfica.glb";
    private const string RutaEstanteriaGlb = CarpetaBiblioteca + "/Estanteria_Biblioteca.glb";
    private const string RutaLibrosVelasGlb = CarpetaBiblioteca + "/Libros_Velas_Biblioteca.glb";
    private const string RutaLibroFlotanteGlb = CarpetaBiblioteca + "/Libro_Flotante.glb";
    private const string RutaGuardianGlb = CarpetaBiblioteca + "/Guardian_Biblioteca.glb";

    private const string RutaTexSueloBiblioteca = CarpetaBiblioteca + "/Tex_Suelo_Biblioteca_Losas.png";
    private const string RutaMatSueloBiblioteca = CarpetaBiblioteca + "/Mat_Suelo_Biblioteca_Losas.mat";
    private const string RutaTexAlfombra = CarpetaBiblioteca + "/Tex_Alfombra_Biblioteca.png";
    private const string RutaMatAlfombra = CarpetaBiblioteca + "/Mat_Alfombra_Biblioteca.mat";

    private const string RutaMatCupula = CarpetaBiblioteca + "/Mat_Cupula_Biblioteca_Fixed.mat";
    private const string RutaMatColumna = CarpetaBiblioteca + "/Mat_Columna_Elfica_Fixed.mat";
    private const string RutaMatEstanteria = CarpetaBiblioteca + "/Mat_Estanteria_Biblioteca_Fixed.mat";
    private const string RutaMatLibrosVelas = CarpetaBiblioteca + "/Mat_Libros_Velas_Fixed.mat";
    private const string RutaMatLibroFlotante = CarpetaBiblioteca + "/Mat_Libro_Flotante_Fixed.mat";
    private const string RutaMatGuardian = CarpetaBiblioteca + "/Mat_Guardian_Biblioteca_Fixed.mat";

    public static void ConstruirBibliotecaElfica(
        Transform padreBiblioteca,
        Bounds boundsPisoZona3,
        float zBarrera,
        float sueloY,
        Transform metaAtril,
        Transform senderoLuz,
        Material matDoradoIndicador,
        Scene escena)
    {
        GameObject modeloCupula = CargarGlb(RutaCupulaGlb);
        GameObject modeloColumna = CargarGlb(RutaColumnaGlb);
        GameObject modeloEstanteria = CargarGlb(RutaEstanteriaGlb);
        GameObject modeloLibrosVelas = CargarGlb(RutaLibrosVelasGlb);
        GameObject modeloLibroFlotante = CargarGlb(RutaLibroFlotanteGlb);
        GameObject modeloGuardian = CargarGlb(RutaGuardianGlb);

        string[] nombres =
        {
            "Cupula_Biblioteca.glb",
            "Columna_Elfica.glb",
            "Estanteria_Biblioteca.glb",
            "Libros_Velas_Biblioteca.glb",
            "Libro_Flotante.glb",
            "Guardian_Biblioteca.glb"
        };
        GameObject[] modelos =
        {
            modeloCupula,
            modeloColumna,
            modeloEstanteria,
            modeloLibrosVelas,
            modeloLibroFlotante,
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
            throw new InvalidOperationException(
                "Faltan modelos en " + CarpetaBiblioteca + ": " + faltantes + ".");
        }

        float centroX = boundsPisoZona3.center.x;
        float zFinSala = boundsPisoZona3.max.z;
        Vector3 posAtril = metaAtril != null
            ? metaAtril.position
            : new Vector3(centroX, sueloY, 130.5f);

        // 1. Materiales de Subzona 3B.
        Material matSueloBiblioteca = CrearMaterialSueloBiblioteca(boundsPisoZona3.size.x, zFinSala - zBarrera);
        Material matAlfombra = CrearMaterialAlfombraBiblioteca();
        Material matCupula = CrearMaterialGlb(RutaCupulaGlb, RutaMatCupula, "Mat_Cupula_Biblioteca_Fixed", 0.15f, 0.55f, 0.45f, true, "#DCEEFF", 0.15f);
        Material matColumna = CrearMaterialGlb(RutaColumnaGlb, RutaMatColumna, "Mat_Columna_Elfica_Fixed", 0f, 0.75f, 0.25f, true, "#4FA8B8", 0.65f);
        Material matEstanteria = CrearMaterialGlb(RutaEstanteriaGlb, RutaMatEstanteria, "Mat_Estanteria_Biblioteca_Fixed", 0f, 0.82f, 0.18f, false, null, 0f);
        Material matLibrosVelas = CrearMaterialGlb(RutaLibrosVelasGlb, RutaMatLibrosVelas, "Mat_Libros_Velas_Fixed", 0f, 0.80f, 0.20f, true, "#8A531C", 0.75f);
        Material matLibroFlotante = CrearMaterialGlb(RutaLibroFlotanteGlb, RutaMatLibroFlotante, "Mat_Libro_Flotante_Fixed", 0.05f, 0.65f, 0.35f, true, "#7AC7E8", 0.85f);
        Material matGuardian = CrearMaterialGlb(RutaGuardianGlb, RutaMatGuardian, "Mat_Guardian_Biblioteca_Fixed", 0f, 0.85f, 0.15f, false, null, 0f);

        // 2. Suelo de losas claras exclusivamente en Subzona 3B (sin collider extra; conserva PisoSombrioZona3).
        CrearSueloLosasBiblioteca(padreBiblioteca, matSueloBiblioteca, boundsPisoZona3, zBarrera, sueloY);

        // 3. Alfombra real azul/púrpura con bordes dorados (reemplaza el bloque naranja de SenderoLuz).
        ConfigurarAlfombraReal(padreBiblioteca, senderoLuz, matAlfombra, centroX, sueloY, zBarrera, posAtril.z);

        // 4. Cúpula de Cristal Celestial sobre la rotonda final (sin colliders).
        ColocarCupulaCelestial(modeloCupula, matCupula, padreBiblioteca, centroX, sueloY, posAtril.z - 0.8f, boundsPisoZona3.size.x, escena);

        // 5. Columnas Élficas simétricas (con CapsuleCollider sólido).
        ColocarColumnasElficas(modeloColumna, matColumna, padreBiblioteca, centroX, sueloY, escena);

        // 6. Estanterías en semicírculo / herradura (con BoxCollider sólido).
        ColocarEstanteriasHerradura(modeloEstanteria, matEstanteria, padreBiblioteca, centroX, sueloY, escena);

        // 7. Pilas de Libros con Velas + luces cálidas ámbar + luz cenital celeste desde la cúpula.
        ColocarLibrosVelasYLuces(modeloLibrosVelas, matLibrosVelas, padreBiblioteca, centroX, sueloY, posAtril, escena);

        // 8. 10 Libros Mágicos Flotantes con LibroFlotanteAnim y destellos dorados/celestes (sin colliders).
        ColocarLibrosFlotantes(modeloLibroFlotante, matLibroFlotante, padreBiblioteca, centroX, sueloY, posAtril.z, escena);

        // 9. Guardián de la Biblioteca (Archivista Valerius) junto al atril.
        ColocarGuardianBiblioteca(modeloGuardian, matGuardian, matDoradoIndicador, padreBiblioteca, posAtril, sueloY, escena);
    }

    private static void CrearSueloLosasBiblioteca(
        Transform padre,
        Material matSuelo,
        Bounds boundsPisoZona3,
        float zBarrera,
        float sueloY)
    {
        float largo = Mathf.Max(2f, boundsPisoZona3.max.z - zBarrera);
        GameObject sueloObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Undo.RegisterCreatedObjectUndo(sueloObj, "Crear Suelo_Biblioteca_Losas");
        Undo.SetTransformParent(sueloObj.transform, padre, "Agregar Suelo_Biblioteca_Losas");
        sueloObj.name = "Suelo_Biblioteca_Losas";
        sueloObj.transform.position = new Vector3(
            boundsPisoZona3.center.x,
            sueloY + 0.004f,
            zBarrera + largo * 0.5f);
        sueloObj.transform.localScale = new Vector3(boundsPisoZona3.size.x - 0.05f, 0.016f, largo);

        Collider col = sueloObj.GetComponent<Collider>();
        if (col != null)
        {
            Undo.DestroyObjectImmediate(col);
        }

        MeshRenderer rend = sueloObj.GetComponent<MeshRenderer>();
        if (rend != null)
        {
            rend.sharedMaterial = matSuelo;
            EditorUtility.SetDirty(rend);
        }
    }

    private static void ConfigurarAlfombraReal(
        Transform padre,
        Transform senderoLuz,
        Material matAlfombra,
        float centroX,
        float sueloY,
        float zBarrera,
        float zAtril)
    {
        float zInicio = zBarrera + 0.35f;
        float zFin = zAtril + 0.6f;
        float largo = Mathf.Max(2f, zFin - zInicio);

        if (senderoLuz != null)
        {
            Undo.RecordObject(senderoLuz.gameObject, "Activar alfombra real en SenderoLuz");
            Undo.RecordObject(senderoLuz, "Ajustar geometría de alfombra real");
            senderoLuz.gameObject.SetActive(true);
            senderoLuz.position = new Vector3(centroX, sueloY + 0.02f, zInicio + largo * 0.5f);
            senderoLuz.localScale = new Vector3(2.8f, 0.024f, largo);

            MeshRenderer rend = senderoLuz.GetComponent<MeshRenderer>();
            if (rend != null)
            {
                Undo.RecordObject(rend, "Aplicar Mat_Alfombra_Biblioteca a SenderoLuz");
                rend.sharedMaterial = matAlfombra;
                EditorUtility.SetDirty(rend);
            }

            Collider col = senderoLuz.GetComponent<Collider>();
            if (col != null && col.enabled)
            {
                Undo.RecordObject(col, "Desactivar collider de alfombra");
                col.enabled = false;
                EditorUtility.SetDirty(col);
            }
            return;
        }

        GameObject alfombra = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Undo.RegisterCreatedObjectUndo(alfombra, "Crear Alfombra_Biblioteca");
        Undo.SetTransformParent(alfombra.transform, padre, "Agregar Alfombra_Biblioteca");
        alfombra.name = "Alfombra_Biblioteca";
        alfombra.transform.position = new Vector3(centroX, sueloY + 0.02f, zInicio + largo * 0.5f);
        alfombra.transform.localScale = new Vector3(2.8f, 0.024f, largo);
        Collider colAlf = alfombra.GetComponent<Collider>();
        if (colAlf != null) Undo.DestroyObjectImmediate(colAlf);
        MeshRenderer rendAlf = alfombra.GetComponent<MeshRenderer>();
        if (rendAlf != null) rendAlf.sharedMaterial = matAlfombra;
    }

    private static void ColocarCupulaCelestial(
        GameObject modeloCupula,
        Material matCupula,
        Transform padre,
        float centroX,
        float sueloY,
        float zCentroRotonda,
        float anchoSala,
        Scene escena)
    {
        GameObject cupula = PrefabUtility.InstantiatePrefab(modeloCupula, escena) as GameObject;
        if (cupula == null) return;

        Undo.RegisterCreatedObjectUndo(cupula, "Crear Cupula_Biblioteca");
        Undo.SetTransformParent(cupula.transform, padre, "Agregar Cupula_Biblioteca");
        cupula.name = "Cupula_Biblioteca";
        cupula.transform.localPosition = Vector3.zero;
        cupula.transform.localRotation = Quaternion.identity;
        cupula.transform.localScale = Vector3.one;

        Bounds bounds;
        if (!ObtenerBoundsDeMalla(cupula, out bounds)
            || bounds.size.x <= 0.0001f
            || bounds.size.y <= 0.0001f
            || bounds.size.z <= 0.0001f)
        {
            Undo.DestroyObjectImmediate(cupula);
            return;
        }

        float anchoObjetivo = Mathf.Max(9.6f, anchoSala - 0.2f);
        float largoObjetivo = 11.8f;
        float altoObjetivo = 8.4f;

        Vector3 factores = new Vector3(
            anchoObjetivo / bounds.size.x,
            altoObjetivo / bounds.size.y,
            largoObjetivo / bounds.size.z);
        cupula.transform.localScale = Vector3.Scale(cupula.transform.localScale, factores);

        if (ObtenerBoundsDeMalla(cupula, out bounds))
        {
            // Asienta la base de la cúpula suavemente a ras del piso para evitar escalones bruscos.
            Vector3 corr = new Vector3(
                centroX - bounds.center.x,
                (sueloY - 0.04f) - bounds.min.y,
                zCentroRotonda - bounds.center.z);
            cupula.transform.position += corr;
        }

        AsignarMaterial(cupula, matCupula);

        // Limpia colliders autogenerados previos y agrega MeshCollider cóncavo (convex = false)
        // para pisar la plataforma/escalones y chocar con columnas sin bloquear los arcos abiertos.
        LimpiarColliders(cupula);
        MeshFilter[] filtrosCupula = cupula.GetComponentsInChildren<MeshFilter>(true);
        foreach (MeshFilter mf in filtrosCupula)
        {
            if (mf == null || mf.sharedMesh == null) continue;
            MeshCollider mc = mf.gameObject.GetComponent<MeshCollider>();
            if (mc == null)
            {
                mc = Undo.AddComponent<MeshCollider>(mf.gameObject);
            }
            mc.sharedMesh = mf.sharedMesh;
            mc.convex = false;
            mc.enabled = true;
            EditorUtility.SetDirty(mc);
        }

        // Asegura stepOffset suficiente en el CharacterController de Elowen para subir suavemente la base.
        foreach (GameObject raiz in escena.GetRootGameObjects())
        {
            CharacterController[] controllers = raiz.GetComponentsInChildren<CharacterController>(true);
            foreach (CharacterController cc in controllers)
            {
                if (cc != null && cc.stepOffset < 0.45f)
                {
                    Undo.RecordObject(cc, "Ajustar stepOffset del jugador para la cúpula");
                    cc.stepOffset = 0.45f;
                    EditorUtility.SetDirty(cc);
                }
            }
        }

        EditorUtility.SetDirty(cupula);
    }

    private static void ColocarColumnasElficas(
        GameObject modeloColumna,
        Material matColumna,
        Transform padre,
        float centroX,
        float sueloY,
        Scene escena)
    {
        float[] zPares = { 122.8f, 127.6f, 132.4f };
        float[] xDist = { 3.55f, 3.85f, 3.85f };
        float[] alturas = { 5.2f, 5.4f, 5.4f };

        int idx = 1;
        for (int p = 0; p < zPares.Length; p++)
        {
            foreach (float lado in new[] { -1f, 1f })
            {
                string nombre = "Columna_Elfica_" + idx;
                Vector3 basePos = new Vector3(centroX + lado * xDist[p], sueloY, zPares[p]);
                GameObject nodo = new GameObject(nombre);
                Undo.RegisterCreatedObjectUndo(nodo, "Crear " + nombre);
                Undo.SetTransformParent(nodo.transform, padre, "Agregar " + nombre);
                nodo.transform.position = basePos;

                GameObject visual = InstanciarPorAltura(
                    modeloColumna,
                    nodo.transform,
                    nombre + "_Visual",
                    alturas[p],
                    basePos,
                    lado < 0f ? 90f : -90f,
                    matColumna,
                    escena);

                if (visual != null)
                {
                    Bounds b;
                    CapsuleCollider col = nodo.AddComponent<CapsuleCollider>();
                    col.isTrigger = false;
                    if (ObtenerBoundsDeMalla(visual, out b))
                    {
                        col.radius = Mathf.Clamp(Mathf.Min(b.size.x, b.size.z) * 0.38f, 0.35f, 0.65f);
                        col.height = Mathf.Max(b.size.y, col.radius * 2f);
                        col.center = new Vector3(0f, col.height * 0.5f, 0f);
                    }
                    else
                    {
                        col.radius = 0.45f;
                        col.height = alturas[p];
                        col.center = new Vector3(0f, alturas[p] * 0.5f, 0f);
                    }
                    EditorUtility.SetDirty(col);
                }

                idx++;
            }
        }
    }

    private static void ColocarEstanteriasHerradura(
        GameObject modeloEstanteria,
        Material matEstanteria,
        Transform padre,
        float centroX,
        float sueloY,
        Scene escena)
    {
        // Semicírculo / herradura a los laterales y detrás del atril, dejando libre el acceso frontal.
        Vector3[] posiciones =
        {
            new Vector3(centroX - 4.35f, sueloY, 125.2f),
            new Vector3(centroX + 4.35f, sueloY, 125.2f),
            new Vector3(centroX - 4.35f, sueloY, 130.0f),
            new Vector3(centroX + 4.35f, sueloY, 130.0f),
            new Vector3(centroX - 2.60f, sueloY, 134.1f),
            new Vector3(centroX, sueloY, 134.8f),
            new Vector3(centroX + 2.60f, sueloY, 134.1f)
        };
        float[] rotacionesY = { 90f, -90f, 90f, -90f, 148f, 180f, -148f };

        for (int i = 0; i < posiciones.Length; i++)
        {
            string nombre = "Estanteria_Biblioteca_" + (i + 1);
            GameObject nodo = new GameObject(nombre);
            Undo.RegisterCreatedObjectUndo(nodo, "Crear " + nombre);
            Undo.SetTransformParent(nodo.transform, padre, "Agregar " + nombre);
            nodo.transform.position = posiciones[i];
            nodo.transform.rotation = Quaternion.Euler(0f, rotacionesY[i], 0f);

            GameObject visual = InstanciarPorAltura(
                modeloEstanteria,
                nodo.transform,
                nombre + "_Visual",
                3.7f,
                posiciones[i],
                rotacionesY[i],
                matEstanteria,
                escena);

            if (visual != null)
            {
                Bounds b;
                BoxCollider col = nodo.AddComponent<BoxCollider>();
                col.isTrigger = false;
                if (ObtenerBoundsDeMalla(visual, out b))
                {
                    col.size = new Vector3(
                        Mathf.Clamp(b.size.x, 0.7f, 2.8f),
                        b.size.y,
                        Mathf.Clamp(b.size.z, 0.6f, 2.8f));
                    col.center = new Vector3(0f, b.size.y * 0.5f, 0f);
                }
                else
                {
                    col.size = new Vector3(2.2f, 3.7f, 0.8f);
                    col.center = new Vector3(0f, 1.85f, 0f);
                }
                EditorUtility.SetDirty(col);
            }
        }
    }

    private static void ColocarLibrosVelasYLuces(
        GameObject modeloLibrosVelas,
        Material matLibrosVelas,
        Transform padre,
        float centroX,
        float sueloY,
        Vector3 posAtril,
        Scene escena)
    {
        Vector3[] posiciones =
        {
            new Vector3(centroX - 3.15f, sueloY, 125.2f),
            new Vector3(centroX + 3.15f, sueloY, 125.2f),
            new Vector3(centroX - 3.15f, sueloY, 130.0f),
            new Vector3(centroX + 3.15f, sueloY, 130.0f),
            new Vector3(centroX - 1.55f, sueloY, posAtril.z + 1.8f),
            new Vector3(centroX + 1.55f, sueloY, posAtril.z + 1.8f)
        };
        float[] alturas = { 0.85f, 0.82f, 0.90f, 0.86f, 0.78f, 0.80f };
        float[] rotaciones = { 25f, -35f, 65f, -70f, 140f, -135f };

        Color colorVela;
        if (!ColorUtility.TryParseHtmlString("#FFAE42", out colorVela))
        {
            colorVela = new Color(1f, 0.682f, 0.259f, 1f);
        }

        for (int i = 0; i < posiciones.Length; i++)
        {
            string nombre = "Libros_Velas_" + (i + 1);
            GameObject visual = InstanciarPorAltura(
                modeloLibrosVelas,
                padre,
                nombre,
                alturas[i],
                posiciones[i],
                rotaciones[i],
                matLibrosVelas,
                escena);

            if (visual != null)
            {
                GameObject luzObj = new GameObject("LuzVela_" + (i + 1));
                Undo.RegisterCreatedObjectUndo(luzObj, "Crear luz de vela");
                Undo.SetTransformParent(luzObj.transform, padre, "Agregar luz de vela");
                luzObj.transform.position = posiciones[i] + Vector3.up * (alturas[i] + 0.22f);

                Light luz = luzObj.AddComponent<Light>();
                luz.type = LightType.Point;
                luz.color = colorVela;
                luz.intensity = 2.0f;
                luz.range = 4.2f;
            }
        }

        // Luz cenital celeste suave descendiendo desde el centro de la cúpula hacia el libro/atril.
        GameObject cenitalObj = new GameObject("LuzCenitalCupula");
        Undo.RegisterCreatedObjectUndo(cenitalObj, "Crear LuzCenitalCupula");
        Undo.SetTransformParent(cenitalObj.transform, padre, "Agregar LuzCenitalCupula");
        cenitalObj.transform.position = new Vector3(posAtril.x, sueloY + 7.2f, posAtril.z);
        cenitalObj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        Light luzCenital = cenitalObj.AddComponent<Light>();
        luzCenital.type = LightType.Spot;
        luzCenital.color = new Color(0.72f, 0.88f, 1f, 1f);
        luzCenital.intensity = 1.8f;
        luzCenital.range = 13f;
        luzCenital.spotAngle = 58f;
    }

    private static void ColocarLibrosFlotantes(
        GameObject modeloLibroFlotante,
        Material matLibroFlotante,
        Transform padre,
        float centroX,
        float sueloY,
        float zAtril,
        Scene escena)
    {
        System.Random rng = new System.Random(20260315);
        Material matParticula = AssetDatabase.GetBuiltinExtraResource<Material>("Default-ParticleSystem.mat")
            ?? AssetDatabase.GetBuiltinExtraResource<Material>("Default-Particle.mat");

        // 10 libros mágicos flotantes entre y = 2.4m y 5.4m sobre el suelo, sin obstruir paso ni cámara.
        Vector3[] offsets =
        {
            new Vector3(-2.6f, 2.6f, 123.8f),
            new Vector3( 2.6f, 3.1f, 124.4f),
            new Vector3(-3.0f, 4.1f, 127.0f),
            new Vector3( 3.0f, 3.6f, 127.8f),
            new Vector3(-1.8f, 4.8f, 129.4f),
            new Vector3( 1.9f, 5.2f, 130.0f),
            new Vector3(-2.9f, 3.3f, 132.0f),
            new Vector3( 2.8f, 4.4f, 132.4f),
            new Vector3(-1.1f, 5.4f, zAtril + 2.8f),
            new Vector3( 1.2f, 4.6f, zAtril + 2.5f)
        };

        for (int i = 0; i < offsets.Length; i++)
        {
            string nombre = "Libro_Flotante_" + (i + 1);
            Vector3 pos = new Vector3(centroX + offsets[i].x, sueloY + offsets[i].y, offsets[i].z);
            float tamano = 0.55f + (float)rng.NextDouble() * 0.25f;
            float rotY = (float)rng.NextDouble() * 360f;

            GameObject libro = InstanciarPorAltura(
                modeloLibroFlotante,
                padre,
                nombre,
                tamano,
                pos,
                rotY,
                matLibroFlotante,
                escena);

            if (libro != null)
            {
                LibroFlotanteAnim anim = libro.AddComponent<LibroFlotanteAnim>();
                anim.velocidadFlotacion = 1.1f + (float)rng.NextDouble() * 0.7f;
                anim.amplitud = 0.20f + (float)rng.NextDouble() * 0.18f;
                anim.desfase = (float)rng.NextDouble() * Mathf.PI * 2f;
                anim.velocidadGiroY = (i % 2 == 0 ? 1f : -1f) * (15f + (float)rng.NextDouble() * 18f);
                anim.anguloInclinacion = 6f + (float)rng.NextDouble() * 6f;

                // Sutiles partículas de destellos dorados/celestes.
                GameObject destellosObj = new GameObject("DestellosLibro_" + (i + 1));
                Undo.RegisterCreatedObjectUndo(destellosObj, "Crear destellos libro flotante");
                Undo.SetTransformParent(destellosObj.transform, libro.transform, "Agregar destellos libro");
                destellosObj.transform.localPosition = Vector3.zero;

                ParticleSystem ps = destellosObj.AddComponent<ParticleSystem>();
                ParticleSystem.MainModule main = ps.main;
                main.playOnAwake = true;
                main.loop = true;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.35f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(1f, 0.92f, 0.55f, 0.9f),
                    new Color(0.55f, 0.88f, 1f, 0.9f));
                main.maxParticles = 24;

                ParticleSystem.EmissionModule emission = ps.emission;
                emission.rateOverTime = 6f;

                ParticleSystem.ShapeModule shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.35f;

                ParticleSystemRenderer rendPs = destellosObj.GetComponent<ParticleSystemRenderer>();
                if (rendPs != null && matParticula != null)
                {
                    rendPs.sharedMaterial = matParticula;
                }

                EditorUtility.SetDirty(anim);
            }
        }
    }

    private static void ColocarGuardianBiblioteca(
        GameObject modeloGuardian,
        Material matGuardian,
        Material matDoradoIndicador,
        Transform padreBiblioteca,
        Vector3 posAtril,
        float sueloY,
        Scene escena)
    {
        Vector3 posBaseGuardian = new Vector3(posAtril.x - 2.1f, sueloY, posAtril.z - 0.8f);

        GameObject guardianRoot = new GameObject("Guardian_Biblioteca_NPC");
        Undo.RegisterCreatedObjectUndo(guardianRoot, "Crear Guardian_Biblioteca_NPC");
        Undo.SetTransformParent(guardianRoot.transform, padreBiblioteca, "Agregar Guardian_Biblioteca_NPC");
        guardianRoot.transform.position = posBaseGuardian;
        guardianRoot.transform.rotation = Quaternion.LookRotation(new Vector3(0.25f, 0f, -1f), Vector3.up);

        GameObject visual = InstanciarPorAltura(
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

        CapsuleCollider colSolido = guardianRoot.AddComponent<CapsuleCollider>();
        colSolido.isTrigger = false;
        colSolido.radius = 0.42f;
        colSolido.height = 1.95f;
        colSolido.center = new Vector3(0f, 0.975f, 0f);

        SphereCollider colInteraccion = guardianRoot.AddComponent<SphereCollider>();
        colInteraccion.isTrigger = true;
        colInteraccion.radius = 3.0f;
        colInteraccion.center = new Vector3(0f, 1.0f, 0f);

        GameObject indicador = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Undo.RegisterCreatedObjectUndo(indicador, "Crear indicador dorado del Guardián");
        Undo.SetTransformParent(indicador.transform, guardianRoot.transform, "Agregar indicador del Guardián");
        indicador.name = "IndicadorInteraccion";
        indicador.transform.localPosition = new Vector3(0f, 2.35f, 0f);
        indicador.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
        indicador.transform.localScale = Vector3.one * 0.18f;
        Collider colIndicador = indicador.GetComponent<Collider>();
        if (colIndicador != null) Undo.DestroyObjectImmediate(colIndicador);
        MeshRenderer rendIndicador = indicador.GetComponent<MeshRenderer>();
        if (rendIndicador != null && matDoradoIndicador != null) rendIndicador.sharedMaterial = matDoradoIndicador;

        Light luzIndicador = indicador.AddComponent<Light>();
        luzIndicador.type = LightType.Point;
        luzIndicador.color = new Color(1f, 0.851f, 0.4f, 1f);
        luzIndicador.intensity = 1.8f;
        luzIndicador.range = 3.5f;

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
        if (rendPs != null && matParticula != null) rendPs.sharedMaterial = matParticula;

        GuardianBibliotecaNPC npc = guardianRoot.AddComponent<GuardianBibliotecaNPC>();
        npc.raizVisual = visual != null ? visual.transform : null;
        npc.indicadorInteractuar = indicador.transform;
        npc.efectoRecompensaDorada = psRecompensa;
        EditorUtility.SetDirty(npc);
    }

    private static Material CrearMaterialSueloBiblioteca(float ancho, float largo)
    {
        const int tam = 256;
        Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, true);
        Color[] pix = new Color[tam * tam];
        Color losaClara = new Color(0.902f, 0.890f, 0.863f, 1f);
        Color losaMedia = new Color(0.824f, 0.812f, 0.784f, 1f);
        Color junta = new Color(0.640f, 0.620f, 0.590f, 1f);

        for (int y = 0; y < tam; y++)
        {
            for (int x = 0; x < tam; x++)
            {
                int fila = y / 64;
                int xDesfasado = (x + (fila % 2) * 32) % tam;
                bool esJunta = (y % 64) < 3 || (xDesfasado % 64) < 3;
                float n = Mathf.PerlinNoise((float)x / 32f + 2.1f, (float)y / 32f + 5.3f);
                pix[y * tam + x] = esJunta ? junta : Color.Lerp(losaMedia, losaClara, n);
            }
        }
        tex.SetPixels(pix);
        tex.Apply();
        byte[] bytes = tex.EncodeToPNG();
        UnityEngine.Object.DestroyImmediate(tex);

        File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), RutaTexSueloBiblioteca), bytes);
        AssetDatabase.ImportAsset(RutaTexSueloBiblioteca, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        TextureImporter imp = AssetImporter.GetAtPath(RutaTexSueloBiblioteca) as TextureImporter;
        if (imp != null)
        {
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.anisoLevel = 4;
            imp.SaveAndReimport();
        }
        Texture2D texAsset = AssetDatabase.LoadAssetAtPath<Texture2D>(RutaTexSueloBiblioteca);

        Shader shaderUrp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(shaderUrp);
        mat.name = "Mat_Suelo_Biblioteca_Losas";
        Vector2 tiling = new Vector2(Mathf.Max(1f, Mathf.Round(ancho / 2.2f)), Mathf.Max(1f, Mathf.Round(largo / 2.2f)));
        if (texAsset != null)
        {
            if (mat.HasProperty("_BaseMap")) { mat.SetTexture("_BaseMap", texAsset); mat.SetTextureScale("_BaseMap", tiling); }
            if (mat.HasProperty("_MainTex")) { mat.SetTexture("_MainTex", texAsset); mat.SetTextureScale("_MainTex", tiling); }
        }
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.22f);
        mat.DisableKeyword("_EMISSION");

        GuardarMaterial(mat, RutaMatSueloBiblioteca);
        return AssetDatabase.LoadAssetAtPath<Material>(RutaMatSueloBiblioteca) ?? mat;
    }

    private static Material CrearMaterialAlfombraBiblioteca()
    {
        const int tam = 256;
        Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, true);
        Color[] pix = new Color[tam * tam];
        Color azulReal = new Color(0.110f, 0.169f, 0.435f, 1f);     // #1C2B6F
        Color purpuraProfundo = new Color(0.196f, 0.102f, 0.369f, 1f); // #321A5E
        Color dorado = new Color(0.898f, 0.725f, 0.298f, 1f);       // #E5B94C

        for (int y = 0; y < tam; y++)
        {
            for (int x = 0; x < tam; x++)
            {
                float u = (float)x / tam;
                float distBorde = Mathf.Min(u, 1f - u);
                float tela = Mathf.PerlinNoise(x * 0.15f, y * 0.15f);
                Color c;
                if (distBorde < 0.045f || (distBorde > 0.075f && distBorde < 0.105f))
                {
                    c = dorado;
                }
                else if (distBorde < 0.18f)
                {
                    c = Color.Lerp(purpuraProfundo, azulReal, tela * 0.35f);
                }
                else
                {
                    c = Color.Lerp(azulReal, purpuraProfundo, tela * 0.45f);
                }
                pix[y * tam + x] = c;
            }
        }
        tex.SetPixels(pix);
        tex.Apply();
        byte[] bytes = tex.EncodeToPNG();
        UnityEngine.Object.DestroyImmediate(tex);

        File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), RutaTexAlfombra), bytes);
        AssetDatabase.ImportAsset(RutaTexAlfombra, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        TextureImporter imp = AssetImporter.GetAtPath(RutaTexAlfombra) as TextureImporter;
        if (imp != null)
        {
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.anisoLevel = 4;
            imp.SaveAndReimport();
        }
        Texture2D texAsset = AssetDatabase.LoadAssetAtPath<Texture2D>(RutaTexAlfombra);

        Shader shaderUrp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(shaderUrp);
        mat.name = "Mat_Alfombra_Biblioteca";
        if (texAsset != null)
        {
            if (mat.HasProperty("_BaseMap")) { mat.SetTexture("_BaseMap", texAsset); mat.SetTextureScale("_BaseMap", new Vector2(1f, 4f)); }
            if (mat.HasProperty("_MainTex")) { mat.SetTexture("_MainTex", texAsset); mat.SetTextureScale("_MainTex", new Vector2(1f, 4f)); }
        }
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.05f);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.15f);
        mat.DisableKeyword("_EMISSION");

        GuardarMaterial(mat, RutaMatAlfombra);
        return AssetDatabase.LoadAssetAtPath<Material>(RutaMatAlfombra) ?? mat;
    }

    private static Material CrearMaterialGlb(
        string rutaGlb,
        string rutaSalida,
        string nombreMat,
        float metallic,
        float roughness,
        float smoothness,
        bool emitir,
        string hexEmision,
        float intensidadEmision)
    {
        UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(rutaGlb);
        Material originalMat = null;
        foreach (UnityEngine.Object sub in subAssets)
        {
            if (sub is Material m) { originalMat = m; break; }
        }
        if (originalMat == null)
        {
            throw new InvalidOperationException("No se encontró material embebido en " + rutaGlb);
        }

        Material mat = new Material(originalMat);
        mat.name = nombreMat;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("baseColorFactor")) mat.SetColor("baseColorFactor", Color.white);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);

        if (emitir && !string.IsNullOrEmpty(hexEmision))
        {
            Color colEm;
            if (!ColorUtility.TryParseHtmlString(hexEmision, out colEm)) colEm = Color.cyan;
            Color hdr = new Color(colEm.r * intensidadEmision, colEm.g * intensidadEmision, colEm.b * intensidadEmision, 1f);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", hdr);
            if (mat.HasProperty("_EmissiveColor")) mat.SetColor("_EmissiveColor", hdr);
            if (mat.HasProperty("emissiveFactor")) mat.SetColor("emissiveFactor", hdr);
        }
        else
        {
            mat.DisableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);
            if (mat.HasProperty("_EmissiveColor")) mat.SetColor("_EmissiveColor", Color.black);
            if (mat.HasProperty("emissiveFactor")) mat.SetColor("emissiveFactor", Color.black);
        }

        if (mat.HasProperty("metallicFactor")) mat.SetFloat("metallicFactor", metallic);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_MetallicFactor")) mat.SetFloat("_MetallicFactor", metallic);
        if (mat.HasProperty("roughnessFactor")) mat.SetFloat("roughnessFactor", roughness);
        if (mat.HasProperty("_RoughnessFactor")) mat.SetFloat("_RoughnessFactor", roughness);
        if (mat.HasProperty("_Roughness")) mat.SetFloat("_Roughness", roughness);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

        GuardarMaterial(mat, rutaSalida);
        return AssetDatabase.LoadAssetAtPath<Material>(rutaSalida) ?? mat;
    }

    private static void GuardarMaterial(Material mat, string rutaSalida)
    {
        if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(rutaSalida) != null)
        {
            AssetDatabase.DeleteAsset(rutaSalida);
        }
        AssetDatabase.CreateAsset(mat, rutaSalida);
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
    }

    private static GameObject CargarGlb(string ruta)
    {
        GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (modelo == null)
        {
            AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            modelo = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        }
        return modelo;
    }

    private static GameObject InstanciarPorAltura(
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
        if (instancia == null) return null;

        Undo.RegisterCreatedObjectUndo(instancia, "Crear " + nombre);
        Undo.SetTransformParent(instancia.transform, padre, "Agregar " + nombre);
        instancia.name = nombre;
        instancia.transform.localPosition = Vector3.zero;
        instancia.transform.localScale = Vector3.one;

        Bounds bounds;
        if (!ObtenerBoundsDeMalla(instancia, out bounds) || bounds.size.y <= 0.0001f)
        {
            Undo.DestroyObjectImmediate(instancia);
            return null;
        }

        instancia.transform.localScale *= (alturaObjetivo / bounds.size.y);
        if (Mathf.Abs(rotacionY) > 0.0001f)
        {
            instancia.transform.Rotate(0f, rotacionY, 0f, Space.World);
        }

        if (ObtenerBoundsDeMalla(instancia, out bounds))
        {
            Vector3 corr = new Vector3(
                posicionBase.x - bounds.center.x,
                posicionBase.y - bounds.min.y,
                posicionBase.z - bounds.center.z);
            instancia.transform.position += corr;
        }

        if (materialReemplazo != null) AsignarMaterial(instancia, materialReemplazo);
        LimpiarColliders(instancia);
        EditorUtility.SetDirty(instancia);
        return instancia;
    }

    private static void AsignarMaterial(GameObject instancia, Material material)
    {
        MeshRenderer[] renderers = instancia.GetComponentsInChildren<MeshRenderer>(true);
        foreach (MeshRenderer renderer in renderers)
        {
            int count = Math.Max(1, renderer.sharedMaterials.Length);
            Material[] mats = new Material[count];
            for (int i = 0; i < count; i++) mats[i] = material;
            Undo.RecordObject(renderer, "Asignar material a " + instancia.name);
            renderer.sharedMaterials = mats;
            EditorUtility.SetDirty(renderer);
        }
    }

    private static void LimpiarColliders(GameObject instancia)
    {
        Collider[] cols = instancia.GetComponentsInChildren<Collider>(true);
        foreach (Collider col in cols)
        {
            if (!PrefabUtility.IsPartOfPrefabInstance(col))
            {
                Undo.DestroyObjectImmediate(col);
            }
            else if (col.enabled)
            {
                Undo.RecordObject(col, "Desactivar colisión visual");
                col.enabled = false;
                EditorUtility.SetDirty(col);
            }
        }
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
