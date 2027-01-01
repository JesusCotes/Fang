# Validación de la UI compacta

Comparación visual con las maquetas HTML de combate y RPG, en Unity Editor. Se revisaron tipografía, transparencia, contraste, foco y espacio ocupado por la interfaz.

## Capturas

### Revisión de fidelidad de los prefabs

| Referencia compacta | Comprobación en Unity |
|---|---|
| [Conversación y decisiones](../Design-UI-RPG/app.js) | [Decisiones](revision-guardia.png) y [diálogo](revision-dialogo.png) con el retrato de la maqueta y la historia Ink de QuestTest |
| [Ventanas de exploración](../Design-UI-RPG/style.css) | [Inventario](revision-inventario.png) con objetos añadidos en Play y [misiones](revision-misiones.png) tras aceptar el encargo |
| [HUD](../Design-HUD-combate/index.html) | [Acciones](revision-hud.png), [habilidades](revision-habilidades.png), [objetos](revision-objetos.png) y [objetivo](revision-objetivo.png) |

En Entrance se preparó un turno sin ejecutar el posicionamiento. El contador FPS se ocultó temporalmente para las capturas. La barra ATB bajo el personaje se conserva por decisión del proyecto. Las categorías, el equipo y el uso de consumibles en exploración siguen siendo ejemplos de la maqueta. La captura revision-combate.png documenta el salto de línea del combo antes de corregirlo en revision-hud.png.

- [Referencia compartida y captura de Unity](comparativa-combate.png) compara la maqueta compacta con el HUD en ejecución.
- [Combate ajustado](combate-ajustado.png) muestra el resultado con dos aliados y dos enemigos en `BattleIntegrationTest`.

- [Combate con varios participantes](combate-multiple.png) muestra dos aliados y dos enemigos tras preparar sus posiciones en Play.
- [Objetivo](objetivo-multiple.png) muestra el resaltado y los controles de confirmación.
- [Diálogo](dialogo.png), [inventario](inventario.png) y [misiones](misiones.png) muestran datos de prueba.
- [Reclutamiento](reclutamiento.png) muestra la conversación de Magus.
- [Foco de pestañas](foco-pestanas.png) muestra la pestaña activa en dorado y el foco en otra pestaña en azul.
- [Vista previa anterior de combate](combate-vista-previa.png) se conserva como referencia.

## Resultados

- La revisión visual añadió iconos de línea, etiquetas de estado y barras de HP, MP y ATB en el grupo. El combo usa rombos y el menú conserva una columna compacta.
- La inspección del enemigo se controla con `Show Enemy Inspection` en `BattleRules`. Las barras flotantes enemigas y su aguante tienen ajustes independientes.
- El ATB permanece también bajo los personajes, según el diseño acordado para el juego. La captura usa datos y posiciones reales del encuentro de prueba, por lo que difiere de los valores ilustrativos de la maqueta.

- En `BattleIntegrationTest` se inició un encuentro real de dos aliados y dos enemigos. Se ejecutaron 14 acciones de prueba mediante los métodos de selección, se cambió de actor listo una vez y el encuentro terminó en derrota. Se verificaron el resaltado del segundo objetivo y la ocultación del HUD durante las acciones.
- La primera ubicación de prueba no encontró una formación válida. El encuentro se repitió desde posiciones controladas durante Play. El posicionamiento original requiere una revisión independiente.
- Se probaron clics reales sobre Atacar y sobre el enemigo, incluida la confirmación con el segundo clic. También se comprobaron J, flecha izquierda, Enter y Esc en el diario, y Enter para abrir la selección de objetivo.
- En `RecruitmentTest` se comprobó rechazar y aceptar la incorporación mediante los eventos de los botones. La prueba usó una intervención temporal para impedir encuentros automáticos.
- En `Entrance` se guardó y cargó una partida mediante el diario, usando un archivo aislado de prueba. Se comprobó la cancelación de la confirmación y la restauración de escena y jugador. Se eliminó el archivo temporal creado.
- Se revisaron Full HD y la opción 16:10 de Game View. Esta última estaba configurada en baja resolución por el Editor.
- La consola no registró errores durante las pruebas finales. No se generó una build.

## Rendimiento

Se tomaron cuatro bloques alternos con blur activo e inactivo en el Editor, sobre la pantalla de derrota. Cada bloque usó 45 muestras después del calentamiento. Las medianas de tiempo de cuadro GPU informadas por `FrameTimingManager` fueron 0,09 y 0,09 ms con blur, 0,09 y 0,11 ms sin blur. Las medianas CPU fueron 16,11 y 16,39 ms con blur, 16,95 y 16,77 ms sin blur.

Estas lecturas corresponden al cuadro completo en el Editor, con la tasa de cuadros limitada. No aíslan el coste del pase de blur. Falta una captura GPU del pase en hardware objetivo para decidir su presupuesto.

## Pendiente

- Probar mando y pantalla táctil en dispositivos reales.
- Revisar más relaciones de aspecto, mapas claros y textos de diálogo largos.
- Repetir las pruebas de posicionamiento desde distintas ubicaciones y validar una victoria completa con varios participantes.

## Resoluciones y entrada táctil simulada

En Play Mode de Entrance, con el modo táctil de FangUiTheme activado, se probaron 960×540, 1024×768, 1280×720, 1920×1080 y 2340×1080. En ese orden, Atacar midió 44, 44, 44, 66 y 73 píxeles de alto. Son píxeles de pantalla, no unidades físicas.

Se comprobó el primer impacto del EventSystem en el centro de los botones y se enviaron eventos de puntero. Pasaron el acceso Diario, pestañas de inventario y misiones, selección y cierre, avance de diálogo y decisión, Atacar y volver, paginación de habilidades, objetos y botón de parry. Se preparó el turno por código y se recreó el HUD para cada resolución. No se midió el tiempo de reacción del parry ni se probó un dispositivo físico, rotación o recortes de pantalla reales.

La captura qa-combate960.png muestra la alineación corregida antes de ocultar el contador de FPS en combate.
