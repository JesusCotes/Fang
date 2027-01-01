# Diseño del HUD de combate de Fang

## Estado

Diseño principal aprobado para la futura integración en Unity. La variante compacta translúcida se abre por defecto. La maqueta HTML es interactiva y usa una captura de Entrance como fondo. Los nombres, posiciones, estadísticas y zonas de clic son ilustrativos. El diseño todavía no reemplaza la UI del juego. Ver [plan de integración](../Plan-UI-compacta-translucida.md).

## Abrir la maqueta

Abrir `index.html` en un navegador. Mantener `battle-background.png` en la misma carpeta. Los botones debajo de la vista permiten probar el ATB, el objetivo, un ataque y el parry. Dentro de la vista se pueden probar los menús y la selección.

La opción **Compacto translúcido** permite comparar una segunda distribución sobre la misma captura. Usa texto, iconos pequeños y barras finas anclados a los bordes. El menú de acciones se muestra en una columna. Un fondo oscuro semitransparente con bordes difuminados mejora el contraste de cada zona. Los controles de opacidad y desenfoque permiten comparar valores en la maqueta. El desenfoque va de 0 a 20 px y se aplica detrás del contenido. La variante se puede abrir directamente con `index.html?vista=compacta`.

## Diseño propuesto

- **Grupo** en la esquina inferior izquierda. Una fila por aliado con nombre, símbolo, HP, MP, ATB y estados. La fila activa tiene borde dorado. Un aliado con ATB listo puede seleccionarse para actuar.
- **Acciones** en la esquina inferior derecha. Atacar, Habilidades, Objetos y Defender. Las listas y la confirmación de objetivo usan ese mismo panel. No existe una pestaña de activación del entorno.
- **Objetivo** en la esquina superior derecha. Aparece al inspeccionar o seleccionar un enemigo y muestra nombre, salud según la información disponible y estados. El sprite seleccionado conserva un indicador discreto bajo los pies.
- **Combo** en una pequeña zona superior izquierda.
- **Escena** libre de tarjetas flotantes. El centro queda reservado para personajes, efectos, números de daño y el texto PARRY.
- **Animaciones** con ocultación o atenuación de los paneles según las pruebas. Las señales de parry y de ataque temporizado siguen disponibles. La maqueta muestra la opción de ocultarlos durante el impacto.

## Dirección visual

En la variante compacta se eliminan los fondos y marcos grandes de grupo, objetivo y acciones. La selección activa se indica con color y un pequeño rombo. Se conserva una sombra de texto para facilitar la lectura sobre el mapa. Conviene validar contraste en zonas iluminadas y fondos con muchos detalles antes de integrarla.

Paneles azul oscuro, borde dorado apagado y texto crema. HP verde, MP azul y ATB dorado. Libre Baskerville para encabezados y nombres, con tipografía de sistema para números y acciones. Las marcas de estado se representan con iconos y texto accesible al consultar el detalle. Los símbolos de la maqueta son provisionales.

La distribución usa anclajes a las esquinas y márgenes de área segura. La maqueta parte de 16:9. Antes de fijar tamaños finales, revisar legibilidad en resoluciones pequeñas, pantallas estrechas y con más aliados. Si el grupo crece, evaluar paginación o filas más compactas.

## Interacción

1. Al llenarse el ATB, se habilita la fila del aliado. Pulsar su fila cambia el actor y conserva las cargas de los demás.
2. Atacar o elegir una habilidad ofensiva abre la selección de objetivos compatibles. Se ocultan el grupo y el combo para despejar la escena. El objetivo actual se marca con un anillo y una flecha.
3. Un primer clic o toque selecciona el objetivo. Un segundo clic o toque sobre ese mismo objetivo confirma. Las flechas del teclado o la cruceta y el stick del control cambian el objetivo resaltado y reinician la confirmación por puntero. Espacio o el botón principal del control confirma. Escape o el botón secundario vuelve al menú.
4. El puntero y el teclado comparten un único objetivo resaltado. Pasar el cursor por encima no cambia la selección. El botón Confirmar siempre ejecuta la acción sobre el objetivo resaltado.
5. Las habilidades de área indican el conjunto afectado. El entorno solo se activa al seleccionarlo como objetivo compatible de un ataque o habilidad.
6. Solo se muestran los botones **Confirmar** y **Volver** durante la selección. Una poción dirigida a aliados permite apuntar a un aliado en la escena. Volver cancela la selección.

## Alcance y restricciones

- Mantener el zoom estándar de la cámara y los límites visibles del mapa.
- Mantener la navegación, la formación, el ATB, el parry y los sistemas de combate existentes.
- Evitar que los paneles tapen personajes. Revisar áreas seguras con el posicionamiento de combate antes de mover actores.
- Los paneles fijos pueden cubrir parte del escenario. Validar especialmente pasillos angostos y pantallas de baja resolución.
- Esta propuesta es visual. La captura y la interacción HTML no validan la integración real con Unity.

## Ruta de integración

1. Revisar la maqueta y decidir tamaños, opacidad durante acciones y cantidad máxima de filas visibles.
2. Crear una escena de prueba de UI con varios aliados y enemigos. Comparar escenarios amplios y estrechos.
3. Adaptar `WorldBattleHud` para la distribución fija y conservar la lógica de `BattleManager` y `BattleTimeGauge`.
4. Conectar indicadores de HP, MP, ATB, estados y selección. Mantener el foco al actualizar pulsos de estado.
5. Validar cursor, tacto, teclado, cambio de actor, habilidades, objetos, objetivos múltiples, entorno y parry.
6. Integrar gradualmente en el combate real cuando la escena de prueba esté aprobada.

## Contexto para continuar en otro chat

Proyecto Unity 2D RPG Fang. El combate ya dispone de ATB, varios aliados y enemigos, selección por teclado/cursor/tacto, estados, parry y objetivos del entorno. La UI actual coloca tarjetas sobre personajes y barras bajo sus pies. Se quiere sustituir esa distribución por el HUD fijo descrito aquí. Trabajar en una escena de prueba antes de reemplazar el HUD de producción. Consultar los archivos actuales porque el proyecto contiene cambios previos del usuario.

Archivos principales para revisar

- `Assets/Sources/Scripts/Systems/Combat/WorldBattleHud.cs`
- `Assets/Sources/Scripts/Systems/Combat/BattleManager.cs`
- `Assets/Sources/Scripts/Systems/Combat/BattleTimeGauge.cs`
- `Assets/Sources/Scripts/Systems/Combat/BattleActorCardView.cs`
- `Assets/Resources/UI/BattleActorCard.prefab`

Petición sugerida para el nuevo chat

> Revisa `Docs/Design-HUD-combate/README.md` y abre `index.html` en esa carpeta. Vamos a implementar la propuesta en una escena de prueba de Unity. Verifica el MCP, revisa el código actual y plantea los pasos antes de sustituir la UI de producción. Conserva la cámara y las mecánicas existentes.
