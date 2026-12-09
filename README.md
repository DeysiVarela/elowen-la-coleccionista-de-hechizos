# Elowen, la Coleccionista de Hechizos

Videojuego 3D de exploración, plataformas y puzzles mágicos desarrollado en **Unity 6 (URP)** como proyecto final del curso de Videojuegos.

## Historia

Elowen es una elfa maga longeva apasionada por coleccionar hechizos antiguos. Al adentrarse en una torre cubierta por el bosque, deberá dominar tres magias elementales —**Hielo**, **Plantas** y **Luz**— para cruzar el río helado, escalar el santuario del bosque, purificar el Bosque de Cenizas y llegar a la Biblioteca Élfica para reclamar el **Tomo del Alba Élfica**.

## Mecánicas y Hechizos

Cada hechizo cuenta con su propio modelo 3D animado, efectos visuales, iluminación proyectada y sonido procedural distintivo:

- **Hielo (azul):** congela el río de la Zona 1 para invocar un puente de hielo transitable sobre el agua en movimiento.
- **Plantas (verde):** hace brotar enredaderas escalables sobre la fuente élfica de la Zona 2 para alcanzar el nivel superior.
- **Luz (dorado):** purifica los tres Cristales de Corrupción del Bosque de Cenizas en la Zona 3, debilitando progresivamente la Barrera de Llamas Moradas hasta extinguirla y revelar el paso a la Biblioteca Élfica.

## Recorrido del Nivel (Completo)

1. **Menú Principal e Introducción Narrativa (`MenuPrincipal.unity`):**
   - Ilustración original de fantasía a pantalla completa con animación suave (efecto Ken Burns), viñeta atmosférica y partículas mágicas doradas/cian.
   - Botones estilizados con borde dorado y animación hover (`JUGAR`, `SALIR`), acompañados de una introducción narrativa animada y música celta procedural exclusiva del menú.
2. **Zona 1 — Entrada y Río Helado:**
   - Exploración inicial con el modelo 3D animado de Elowen, río animado con corriente y espuma, zona de reaparición al caer al agua (`KillZone`), recolección del **Hechizo de Hielo** y creación del **Puente de Hielo**.
   - **Torre Antigua con Portal Mágico Bidireccional:** paso mágico con velo luminoso y partículas contenidas que teletransporta suavemente a Elowen hacia la Zona 2 (y permite regresar desde el muro divisorio).
3. **Zona 2 — Santuario del Bosque Élfico:**
   - Corredor delimitado por arcos de ruinas, árboles élficos con balanceo suave por viento, fuente de cascadas animadas con espuma, gazebo élfico, camino empedrado y fuentes laterales.
   - Recolección del **Hechizo de Plantas** para hacer crecer las enredaderas y ascender hacia el acceso de la Zona 3.
4. **Zona 3 — Bosque de Cenizas y Biblioteca Élfica:**
   - **Subzona 3A (Oscuridad):** suelo de cenizas agrietadas, árboles marchitos, pilares y raíces corruptas, atmósfera sonora tensa con fade in/out automático, **3 Cristales de Corrupción** y la **Barrera de Llamas Moradas** animada con fuego vivo.
   - **Subzona 3B (Biblioteca Élfica):** cúpula de mármol y oro con colisión pisable, columnas élficas, estanterías en semicírculo, alfombra real, velas cálidas, libros mágicos flotantes y el NPC **Archivista Valerius** con diálogo interactivo y recompensa final del **Tomo del Alba Élfica**, además del atril con el Grimorio y pantalla de victoria.

## Características Implementadas (Versión Final)

- **Menú Principal renovado:** ilustración 16:9, partículas UI, botones con hover, introducción narrativa y tema musical celta procedural + SFX de interfaz.
- **Personaje y controles:** movimiento en tercera persona con `CharacterController`, salto, carrera, animaciones y colisiones sólidas en todo el entorno.
- **3 Zonas completas con ambientación PBR:** materiales ajustados para URP, viento procedural en árboles (`VientoArboles.cs`) y corriente + espuma en ríos y fuentes (`AguaAnimada.cs`).
- **Sistema completo de hechizos y purificación:** modelos 3D rotatorios con núcleo brillante, luz puntual, estelas, partículas y audio procedural (`SpellAudioController.cs`).
- **Audio ambiental dinámico:** música de menú independiente, audio general de exploración y atmósfera oscura exclusiva de la Subzona 3A (`Zona3AmbienteAudio.cs`).
- **Diálogo y cierre de nivel:** interacción con el Guardián de la Biblioteca (`GuardianBibliotecaNPC.cs`), partículas de recompensa y pantalla de victoria.

## Controles

- **WASD:** moverse
- **Shift:** correr
- **Espacio:** saltar
- **Mouse:** mover la cámara
- **Clic izquierdo:** lanzar el hechizo activo (puente de hielo, enredaderas o purificación de cristales de luz)
- **E / Clic:** interactuar con el Guardián de la Biblioteca (Archivista Valerius)
- **Esc:** liberar el cursor

## Escenas Principales

- `Assets/Scenes/MenuPrincipal.unity` — Menú principal e introducción narrativa.
- `Assets/Scenes/SampleScene.unity` — Nivel completo jugable (Zonas 1, 2 y 3).

## Créditos

- **Desarrollo, diseño de nivel y programación:** Deysi Rivas Varela.
- **Personaje y animaciones:** Mixamo (Adobe) y modelos 3D personalizados integrados en Unity 6 (URP).
- **Audio y música:** Suno (uso no comercial) y síntesis procedural en Unity (`MenuManager.cs`, `SpellAudioController.cs`, `Zona3AmbienteAudio.cs`).
