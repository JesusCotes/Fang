# UI compacta translúcida de Fang

## Referencia visual

Las maquetas de `Docs/Design-UI-RPG` y `Docs/Design-HUD-combate` definen la apariencia principal. Se priorizan superficies oscuras translúcidas, títulos Libre Baskerville, texto legible y foco dorado. Las barras de ATB permanecen bajo los personajes.

## Fases

### Fase 1 · Base visual

- [x] Crear tema compartido, fuentes TMP y recursos editables.
- [x] Crear prefabs básicos y escena `UICompactFoundationTest`.
- [x] Comprobar la base en Play y conservar `UITest`.

### Fase 2 · Transparencia y blur

- [x] Implementar superficies translúcidas, contraste y foco.
- [x] Incorporar blur compartido mediante una función de renderizado de URP 2D.
- [x] Exponer opacidad, intensidad, activación y escalas tipográficas en el tema.
- [x] Comparar visualmente con la maqueta y comprobar la alternativa sin blur.
- [x] Comparar tiempos de cuadro con blur activo e inactivo en el Editor.
- [ ] Aislar el coste del pase de GPU con Profiler en hardware objetivo.

### Fase 3 · HUD de combate

- [x] Adaptar grupo, acciones, objetivo y combo al HUD compacto.
- [x] Mantener barras bajo personajes, datos individuales y visibilidad durante acciones.
- [x] Conservar cambio de actor listo, selección de objetivos y confirmación con puntero o teclado.
- [x] Comprobar selección y confirmación mediante eventos en Play.
- [x] Validar un encuentro de dos aliados y dos enemigos hasta derrota, con selección y cambio de actor.
- [x] Comprobar clic y confirmación del objetivo en Game View.
- [ ] Validar victoria, mando y tacto reales, y más ubicaciones de posicionamiento.

### Fase 4 · Diálogos y decisiones

- [x] Crear la vista reutilizable uGUI de diálogo, retrato, opciones y foco.
- [x] Conectar `DialogueRunner` e Ink y conservar la entrada de reclutamiento.
- [x] Comprobar una conversación y la selección de una opción en `QuestTest`.
- [x] Comprobar aceptación y rechazo de reclutamiento.
- [ ] Completar pruebas de texto largo y entradas simultáneas.

### Fase 5 · Inventario y libro de misiones

- [x] Crear cuadrícula, detalle y estados vacíos del inventario.
- [x] Crear listado, objetivos y seguimiento de misiones.
- [x] Conectar los datos existentes y la confirmación de carga.
- [x] Comprobar cambio de pestaña y seguimiento mediante eventos en Play.
- [x] Verificar guardado y carga real con una partida aislada.
- [ ] Añadir categorías y uso cuando existan reglas de objetos para ello.

### Fase 6 · Validación e integración

- [x] Comparar capturas de combate, diálogo, inventario y misiones con las referencias visuales.
- [x] Migrar la presentación de las vistas indicadas a uGUI y conservar sus sistemas de datos.
- [x] Revisar compilación y consola después de la integración.
- [x] Revisar Full HD y 16:10 en Game View, teclado y ratón.
- [x] Diferenciar visualmente la pestaña activa del foco de navegación.
- [ ] Probar otras relaciones de aspecto, mapas claros y oscuros, mando y pantalla táctil.
- [ ] Completar regresiones amplias de navegación y combate.

## Configuración y pruebas

- Tema editable en `Assets/Resources/UI/FangTheme/FangUiTheme.asset`. Los campos `Surface Opacity`, `Blur Enabled`, `Blur Radius` y las escalas tipográficas permiten ajustar la presentación.
- Los componentes comunes y las vistas se construyen en ejecución. Los prefabs básicos están en `Assets/Resources/UI/FangTheme/Prefabs`.
- En `QuestTest`, abre el diario con J durante exploración. Cambia entre Misiones y Objetos y cierra con Esc. `JournalNotice.OpenJournal(true)` abre directamente el inventario desde otro control.
- Para combate, inicia un encuentro válido en `BattleIntegrationTest`. Tab cambia el actor listo. Las flechas cambian el objetivo y Enter o espacio confirman. El primer clic selecciona y el segundo confirma. La ficha superior se controla con `Show Enemy Inspection` en `BattleRules`. Las barras enemigas flotantes tienen sus propios ajustes.
- Las capturas y el alcance de las pruebas están en [Validación visual](Validacion-UI/README.md).

Se mantienen la cámara, el zoom, la navegación y las reglas de combate existentes. La validación se hizo en el Editor, sin generar una build.

## Ajustes posteriores de presentación

- Se afinó el HUD de combate frente a la captura de referencia. La comparación está en [Validación visual](Validacion-UI/comparativa-combate.png).
- Diálogos y decisiones usan opciones de línea con rombo y subrayado, con retrato y altura adaptada al texto.
- Inventario y misiones usan pestañas compactas, títulos de sección dorados y cantidades separadas del nombre de cada objeto.
- Las ventanas de exploración se ajustan al área segura disponible.
- En Play se revisaron las vistas de [inventario](Validacion-UI/inventario-compacto.png), [misiones](Validacion-UI/misiones-compactas.png) y [decisiones](Validacion-UI/decisiones-compactas.png) con datos temporales en Entrance. La prueba directa de las vistas deja visibles avisos de exploración y usa una inicial cuando falta el retrato.

## Edición manual

### HUD de combate

Abre `Assets/Resources/UI/FangTheme/Prefabs/BattleHUD.prefab` en Prefab Mode. El gestor lo instancia automáticamente al iniciar el encuentro. Conserva su ruta y sus referencias.

- En Acciones, edita los cuatro botones principales, sus iconos y sus textos. El orden de Main Actions en WorldBattleHud determina la función de cada botón.
- En Grupo, edita Ficha de aliado. Se clona una vez por aliado. Row Spacing en Compact Group controla la separación vertical. La altura del grupo crece a partir de la altura de una ficha.
- Inspección y Combo del grupo admiten cambios de posición y tamaño. Los valores de ejemplo se sustituyen durante la partida.
- En textos con FangUiStyle activo, usa Base Font Size. Desactiva el componente para personalizar directamente la fuente TMP. Los cuatro botones principales usan TMP directo.
- Los demás paneles están en la misma carpeta y se asignan desde WorldBattleHud en BattleHUD. Para editarlos abre cada prefab fuera de Play. Conserva los campos de FangCombatPanel y el orden de Buttons.
- BattleAbilities y BattleItems contienen cuatro filas seguidas de Anterior, Volver y Siguiente. El juego rellena nombres, costes y cantidades. Las flechas de página se ocultan cuando hay una sola página.
- BattleTarget contiene Confirmar y Volver. BattleWaiting muestra la espera y BattleResult incluye el botón de victoria o derrota.
- BattleATB, BattleStamina y BattleElement se instancian por participante. El RectTransform raíz aporta un desplazamiento relativo al personaje. Conserva el anclaje centrado. El combate controla los colores de estado y el porcentaje de relleno.
- BattleParry comparte el aviso de parry y golpe doble. Ready controla el color de la ventana activa. El impacto sobre el personaje se configura aparte en BattleRules.

En Entrance se preparó un turno temporal en Play para comprobar [habilidades](Validacion-UI/habilidades-prefab.png), paginación, [objetos](Validacion-UI/objetos-prefab.png), [confirmación](Validacion-UI/confirmacion-prefab.png), regreso, [aviso de parry](Validacion-UI/parry-activo.png), golpe doble y presentación de victoria. Los avisos y el resultado se activaron directamente para revisar la interfaz.

### Exploración

Abre los prefabs en `Assets/Resources/UI/FangTheme/Prefabs` fuera de Play. Los cambios en una instancia durante Play se pierden al salir. Conserva las rutas y las referencias del Inspector. Los nombres de los hijos se pueden cambiar.

- [DialoguePanel](Validacion-UI/dialogo-prefab.png) y [DialogueChoices](Validacion-UI/decisiones-prefab.png) tienen diseños independientes. Edita el retrato y la cabecera en ambos. El componente FangConversationPanel permite ajustar la altura máxima del texto, el número de respuestas visibles y la separación. Option es la plantilla de cada respuesta.
- [InventoryPanel](Validacion-UI/inventario-prefab.png) y [QuestJournal](Validacion-UI/misiones-prefab.png) usan FangJournalPanel. Entry es la plantilla de casilla o fila. Columns y Spacing controlan la distribución. Ajusta el ancho de la casilla si cambias el número de columnas. Objective es la plantilla de objetivo de misión. El botón de carga solo aparece con una partida guardada.
- QuestTracker y JournalNotice controlan el seguimiento en pantalla y los avisos temporales.
- El juego rellena los nombres, cantidades, retratos, descripciones y estados. Las plantillas se duplican según los datos disponibles.

En Project selecciona `Assets/Resources/UI/FangTheme/FangUiTheme.asset` para editar fuentes, escalas, colores, opacidad y desenfoque. En cada texto con FangUiStyle activo puedes modificar Base Font Size.

Dentro de `Assets/Sources/Scripts/UI`, edita `FangDialogueView.cs` para conversación y decisiones, `FangJournalView.cs` para diario e inventario, `FangBattleGroupView.cs` para grupo e inspección y `FangUiFit.cs` para el área segura de exploración. Las acciones y el combo están en `Assets/Sources/Scripts/Systems/Combat/WorldBattleHud.cs`.
