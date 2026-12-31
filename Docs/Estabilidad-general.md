# Estabilidad general del prototipo

## Primera revisión

En Unity Editor se comprobó lo siguiente sin generar una build.

- La validación de reglas de combate de la fase 9 pasó con 9 comprobaciones correctas.
- Las validaciones de diálogo, misión y consolidación de misiones pasaron.
- Se solicitaron transiciones mediante `SceneManagement` entre `Entrance`, `Corridors`, `Throne` y `Room`, y de regreso. Al comprobar cada llegada, la transición había terminado y el fade estaba despejado.
- Con una ranura temporal aislada se guardó en `Entrance`, se cambió a `Corridors` y se cargó el guardado. Se recuperaron la escena, la posición, el grupo y la bandera guardada.
- Se simuló un archivo principal corrupto en otra ranura temporal. La carga recuperó la copia anterior. El siguiente guardado conservó esa copia y el archivo principal volvió a cargar correctamente.

Las transiciones se invocaron por código y las pruebas de guardado usaron datos controlados. Estas comprobaciones no cubren la navegación física ni la selección de UI con controles reales.

## Pendientes de la revisión integrada

- Recorrer la ruta con controles reales, incluyendo puertas, caja, selección de objetivos, victoria y derrota.
- Repetir entradas y salidas de combate junto a cambios de escena y carga, observando cámara, seguimiento de aliados y bloqueo de entrada.
- Registrar errores reproducibles y corregir los que bloqueen el recorrido. Evaluar la duración y el rendimiento en el editor.
- Revisar las advertencias de API obsoleta de Unity cuando se actualicen los puntos afectados. Durante la compilación se observaron advertencias en combate y su validador.

## Punto 1 — Recorrido integrado en Play Mode

Se completó `Entrance → Corridors → Throne → Room` en una sesión de prueba con ayuda de MCP. Se verificó la misión completada y una sola insignia en el inventario. La consola terminó sin errores ni advertencias en esa sesión.

- Con teclado y ratón se probaron el diálogo y sus opciones, el diario, la recogida de la llave, la apertura de la puerta, la selección y confirmación de ataques, habilidades y objetos, y el botón de continuar tras la victoria.
- Para preparar posiciones se trasladó a Link mediante MCP. Las salidas se activaron por contacto físico. La caja se movió con su velocidad y comprobación de colisiones hasta activar la placa. Queda pendiente recorrer la ruta completa manteniendo las teclas de movimiento y agarre.
- Se redujo o pausó temporalmente el reloj durante los turnos para operar la UI. Se usó una ranura aislada y se restauró la vida de Link tras una derrota de la prueba. El ritmo y la dificultad requieren una partida a velocidad normal.
- Se ganó contra el eco y Magus mediante la UI. No se verificó la participación de aliados en este recorrido.

Se detuvo Play Mode al finalizar y se restituyó la escala temporal. La prueba no modificó la partida real.

## Punto 2 — Estabilidad del combate

En Play Mode se ejecutaron seis ciclos controlados de entrada, resultado y carga en `Entrance`, con una ranura temporal aislada.

- Tres victorias llegaron al estado `Won` y regresaron a exploración mediante `ContinueAfterVictory`.
- Tres derrotas llegaron al estado `Lost` y recuperaron el guardado mediante `LoadLast`.
- Después de cada carga Link recuperó 10 puntos de vida. Al terminar, el combate estaba en `Start`, Link en exploración, sin HUD de combate activo y con escala temporal 1.
- La consola no registró errores ni advertencias durante la prueba. Se detuvo Play Mode al finalizar.

Los resultados se provocaron aplicando daño a los participantes de la secuencia y ejecutando la comprobación de fin de combate. Esto verifica el ciclo de estados y recuperación, pero no sustituye una partida completa con acciones y controles reales. La prueba inicial también mostró que un enemigo puede iniciar combate de nuevo si el punto de guardado queda dentro de su zona de detección. Se ajustó el punto de guardado temporal para continuar la prueba. Queda pendiente comprobar ese caso con controles reales y con aliados.

## Punto 3 — Navegación e interacción

Se probó en Play Mode con una ranura aislada y sin generar una build.

- En `Entrance`, E recogió la llave y abrió la puerta. Se verificaron el inventario, la bandera de apertura y el estado del movimiento.
- El roll recorrió aproximadamente 2,12 unidades en espacio libre. Frente a un obstáculo se detuvo tras 0,42 unidades y volvió al estado normal.
- Se comprobó el enganche desde la base de la escalera y el montaje desde arriba. Al soltarla, el cuerpo volvió a `Dynamic` y el movimiento dejó de estar ocupado.
- En `Corridors`, el movimiento controlado de la caja activó la placa y abrió las rejas. Se invocó el agarre y se aplicó velocidad con las comprobaciones de obstáculos del objeto.
- Se reclutó un aliado temporal. El reclutamiento duplicado fue rechazado. Al desplazar a Link unas 3 unidades, el aliado avanzó y terminó a 1,40 unidades. Tras regresar a `Entrance` había un solo seguidor. La colisión física entre sus cuerpos estaba ignorada y su capa no estaba en la máscara de obstáculos de Link.
- Con el aliado y Link a ambos lados de las rejas cerradas, la ruta se consideró bloqueada y la recuperación fue rechazada. Con las rejas abiertas y un aliado fuera de vista a 16 unidades, la recuperación lo situó a 1,40 unidades de Link.
- La consola no mostró errores ni advertencias al comprobarla. Se detuvo Play Mode.

Se usaron posiciones y movimientos controlados para varias pruebas. Las pulsaciones breves permitieron comprobar la entrada direccional, pero la carrera sostenida, el recorrido completo de la escalera y el agarre mantenido con teclado quedan pendientes. No se modificaron scripts ni escenas para esta prueba.

## Punto 4 — Transiciones y persistencia entre escenas

Se verificó la ruta `Corridors → Throne → Room → Throne → Corridors → Entrance` en Play Mode, con una ranura aislada. Las transiciones se solicitaron mediante `SceneManagement`.

- En cada llegada se observó el fade negro y luego despejado, la posición de entrada correcta y la cámara siguiendo a Link. El tamaño ortográfico fue 5,97 en las cuatro escenas.
- El control quedó desbloqueado tras cada transición. Al finalizar había un jugador, un `GameManager`, un `SceneManagement`, un `UIFade` y un aliado.
- La llave no reapareció, la puerta de entrada permaneció abierta y su collider quedó desactivado. En `Corridors` se conservaron la caja sobre la placa, las rejas abiertas y el eco derrotado.
- Tras mover la caja y cargar el guardado aislado, se recuperaron su posición guardada, la placa y las rejas, el eco derrotado, las banderas, la llave y el aliado con 8 de vida y 4 de maná.
- Se detectó que el diario y las interacciones podían aceptar entradas durante el fade. Se añadieron comprobaciones en `JournalNotice`, `InteractionDetector` y `DialogueRunner`. Una prueba con entradas reales registró J y E durante la transición sin abrir el diario ni recoger la llave. El objetivo de interacción se mantuvo despejado.

La prueba provocó la derrota del eco y ajustó la posición de la caja por código. También solicitó las transiciones directamente, por lo que la activación física y las condiciones de acceso de cada salida no se volvieron a recorrer en este punto. Se eliminó la sonda temporal, se recompiló y se detuvo Play Mode. La compilación conserva advertencias de API obsoleta en combate y su validador.

## Punto 5 — UI, selección y controles

En `BattlePositioningTest` se probó el HUD con tres enemigos mediante teclado y ratón. Al principio las flechas no cambiaban el objetivo y el menú no tenía foco inicial.

- Se añadió foco inicial a los botones disponibles del HUD y un color visible para el botón seleccionado. Las flechas permiten recorrer las acciones y Enter abre el menú elegido.
- En selección de objetivo, izquierda y derecha cambian el personaje resaltado. Enter confirma y Escape regresa a las acciones. Los botones de objetivo siguen disponibles con el ratón.
- Se comprobó la apertura y cierre de habilidades con teclado, el cambio de objetivo en ambos sentidos y la confirmación de un ataque. Se usó una ranura aislada y se pausó temporalmente el reloj para operar el menú.
- La compilación terminó sin errores y la consola no mostró errores al finalizar. Se restauró la escala temporal a 1, se detuvo Play Mode y se dejó abierta `Entrance`.

Queda pendiente probar un mando físico y revisar la navegación por teclado del diario. El diario admite apertura y cierre con teclado, mientras que sus pestañas, listas y confirmación de carga se operan con ratón. La prueba visual del HUD usó una escala temporal de la vista Game para ver el cuadro completo.

### Selección directa en combate

Durante la elección de objetivo se puede pulsar sobre un personaje válido o su tarjeta. La selección se resalta y la acción se ejecuta al confirmar. También se mantienen las flechas, los botones del HUD y la cancelación.

Se probó con ratón sobre varios enemigos, un aliado y las tarjetas de aliados. Se alternó con el teclado y se confirmó una poción sobre Magus. La compilación no mostró errores. La entrada táctil utiliza el mismo selector con una tolerancia adicional para sprites pequeños y queda pendiente de prueba en un dispositivo físico. La selección directa del entorno aún requiere una prueba específica. La exploración no cambia.

## Punto 6 — Cámara y encuadre

Se revisaron las configuraciones de `Entrance`, `Corridors`, `Throne` y `Room`. Las cuatro tienen lente ortográfica de 5,97, una cámara virtual con seguimiento y un Confiner 2D asignado. Los desplazamientos del compositor varían en `Throne` y `Room` según la escena.

- En Play Mode se solicitaron las transiciones de ida y vuelta entre las cuatro escenas. En cada llegada se observó una cámara virtual activa, lente de 5,97 y seguimiento de Link al estar en exploración.
- En `Entrance` se desplazó a Link por código hasta un extremo del Confiner. Las cuatro esquinas del encuadre quedaron dentro de su forma en esa muestra. Link quedó cerca del borde derecho de pantalla.
- En un combate de prueba se verificó el seguimiento del grupo y la vuelta a Link tras restaurar exploración. Se observó un combate iniciado al llegar a `Throne` durante la prueba de retorno.
- Para comprobar el grupo con la lente de las escenas principales, se ajustó temporalmente la lente de la escena de prueba de 7,99 a 5,97 durante Play Mode. Los límites de los cinco sprites quedaron dentro de la pantalla en la muestra tomada.

No se modificó la cámara ni el zoom de las escenas principales. Las transiciones se solicitaron por código y el encuadre del grupo se midió en un instante. Queda pendiente revisar visualmente todos los bordes y el recorrido completo durante ataques a distintas relaciones de aspecto. La prueba terminó sin errores de consola, con escala temporal 1 y `Entrance` abierta.

## Punto 7 — Guardado y recuperación

Los guardados nuevos incluyen una suma SHA-256 del contenido para detectar alteraciones accidentales. Se mantiene la lectura del JSON anterior. Antes de cargar se validan recursos, posiciones y entradas de las colecciones. Si el archivo principal está dañado, un guardado nuevo conserva la copia existente.

- En ranuras temporales se alteró el contenido de un archivo JSON válido. La comprobación rechazó el contenido.
- Se guardó sobre un archivo principal corrupto, tanto con contenido alterado como con sintaxis inválida. En ambos casos la copia anterior se conservó.
- Se cargó la copia tras dañar el principal y se recuperaron los 10 puntos de vida guardados. También se verificó la lectura de un guardado en formato anterior.
- Tras guardar en `Entrance` y pasar a `Corridors`, se cargó la partida. Regresaron Link con 8 de vida y 5 de maná, Magus con 8 de vida y 4 de maná, la llave y la bandera de prueba.
- Con ambos archivos corruptos, la carga fue rechazada antes de modificar la sesión. El único error esperado de consola correspondió a esa prueba.

Se detuvo Play Mode y se eliminaron los archivos temporales creados por estas pruebas. La partida real no se utilizó. La comprobación se realizó en el editor de Windows.

## Punto 8 — Rendimiento y optimización

Se tomaron muestras con `ProfilerRecorder` y tiempos de fotograma en el editor de Windows. El muestreo fue desde el editor y puede incluir trabajo ajeno al juego.

| Escenario | Tiempo medio | Percentil 95 |
| --- | ---: | ---: |
| `Entrance`, exploración en reposo | 18,68 ms | 18,93 ms |
| Combate de cinco participantes, antes del ajuste y con reloj pausado | 18,92 ms | 19,11 ms |
| Mismo escenario tras el ajuste, con reloj pausado | 21,38 ms | 19,36 ms |
| Combate tras el ajuste, con reloj activo | 20,43 ms | 18,92 ms |

Se evitó desactivar y reactivar las barras de aguante en cada fotograma cuando su visibilidad no cambia. La comprobación de disponibilidad de ataques combinados dejó de construir etiquetas de texto en cada fotograma. Se verificaron la selección de objetivos y el menú de habilidades tras recompilar.

En seis transiciones entre las escenas principales, el tiempo total fue de 1,7 a 2,7 s por transición, incluido el fade. La memoria total registrada por Unity alcanzó unos 1051 MB durante esa prueba. El contador de asignaciones por fotograma también incluyó actividad del editor, por lo que no permite atribuir todo ese consumo al juego.

Las muestras no demuestran una mejora de FPS ni descartan fugas en sesiones largas. Queda pendiente medir en el dispositivo objetivo y revisar CPU, GPU y memoria con una captura dedicada del Profiler. No se generó una build. La consola terminó sin errores y quedó abierta `Entrance`.
