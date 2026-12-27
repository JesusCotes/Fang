# Estado del proyecto y ruta al MVP

## Alcance de la revisión

Se revisaron scripts, recursos, configuración de compilación y componentes colocados en las cuatro escenas principales mediante Unity. También se contrastaron las pruebas de juego realizadas durante la integración de combate y UI. Esta revisión describe el estado encontrado en el editor y el repositorio. Aún falta una partida completa en una compilación independiente.

**Estados**

- **Implementado** — existe el sistema y hay evidencia de uso o prueba.
- **Parcial** — existe código o contenido, pero falta integrarlo, equilibrarlo o verificarlo en la ruta final.
- **Pendiente** — no se encontró una implementación de producción en los scripts revisados.

## Inventario

### 1. Navegación y exploración — Implementado / parcial

- Link camina, corre, hace roll, sube escaleras y puede agarrar, empujar y halar objetos.
- Movimiento con Rigidbody2D, detección de obstáculos y orientación cardinal.
- NPC con patrulla y persecución; navegación sobre NavMesh 2D.
- Las cuatro escenas tienen superficies con datos de navegación asignados.
- Pendiente recorrer toda la ruta con controles reales, comprobar esquinas, estrechamientos y accesibilidad tras cambios de puertas.

### 2. Transiciones y mundo — Implementado / parcial

- AreaExit y AreaEntrance conectan Entrance, Corridors, Throne y Room en ambos sentidos.
- SceneManagement carga escenas, coloca al jugador en la entrada correspondiente y bloquea el movimiento durante la transición.
- UIFade ofrece cortina negra de entrada y salida. El grupo acompaña el cambio de mapa.
- Se verificó la limpieza del HUD al interrumpir un combate y la recuperación del seguimiento de cámara al cargar otra escena.
- Los enemigos derrotados pueden recordar su estado durante la sesión mediante un identificador. Los puzles no guardan su estado entre cargas de escena.
- Pendiente definir qué puertas, interruptores y recompensas deben permanecer resueltos durante la partida.

### 3. Interacción y puzles — Implementado / parcial

- Detector por radio y orientación, resaltado del objeto y aviso contextual de tecla.
- Interacciones configurables con UnityEvent y opción de un solo uso.
- Cajas empujables, placas de presión, puertas y señales por identificador. Una puerta puede esperar si el paso está ocupado antes de cerrar.
- Entrance contiene una escalera, una caja, dos puertas, dos placas y una interacción simple.
- Pendiente diseñar una secuencia de puzle con propósito, pistas, solución y recuperación si la caja queda mal ubicada. Verificar persistencia según las reglas elegidas.

### 4. Personajes y animaciones — Implementado / parcial

- Datos de personaje para vida, maná, ataque, defensa, velocidad, habilidades, objetos y movimiento.
- Animación direccional de reposo y movimiento; Link dispone también de recursos para roll, escalada y agarre.
- Perfiles de combate de Link y Magus con cuatro direcciones configuradas para ataque y lanzamiento.
- Los perfiles revisados no tienen clips asignados de daño, curación ni derrota. Hay respuesta visual procedural y uso de sprites de respaldo.
- Pendiente completar o aprobar esas reacciones, revisar transiciones y siluetas y unificar el acabado del arte.

### 5. Grupo de aliados — Parcial

- PartyRoster admite hasta dos compañeros adicionales, con recursos e inventario conservados durante la sesión.
- Seguimiento de la trayectoria de Link, separación, recuperación de rezagados, navegación de obstáculos y reinicio tras combate.
- PartyWorld crea las representaciones por escena y evita duplicados. El combate reutiliza a los aliados existentes.
- PartyRosterSetup está colocado en BattlePositioningTest. No se encontró colocado en las cuatro escenas principales.
- La API de reclutamiento existe. Falta conectar un evento de reclutamiento jugable y decidir quién acompaña a Link al comenzar.

### 6. Combate — Implementado / parcial

- Combate en el lugar del encuentro, sin cambiar a una escena de batalla.
- ATB con velocidad individual, cola de personajes listos, selección de objetivo, ataque normal, defensa, habilidades y objetos.
- Costes de maná, curación, recuperación de maná, veneno, regeneración, aturdimiento, lentitud y prisa.
- Parry con aviso y ventana de respuesta. Un parry exitoso recupera 1 de maná y puede contraatacar.
- Enemigos con estadísticas y habilidades independientes. Encuentros definidos y opción de incorporar enemigos cercanos; formación automática o posiciones predefinidas.
- Posicionamiento con comprobación de obstáculos y presentación de ataques mediante sprites temporales y efectos de impacto.
- Se probaron encuentros múltiples, estados, parry, posicionamiento y regreso a exploración en escenas de prueba.
- En las escenas principales revisadas, Entrance contiene un enemigo; las otras tres no tienen personajes enemigos colocados en la escena. Los grupos explícitos se encontraron en la escena de prueba.
- Pendiente distribuir encuentros reales, equilibrar daño, velocidad y maná, y probar una partida completa con victoria, derrota y reintento.

### 7. UI — Implementado / parcial

- Tarjetas de nombre, HP, MP e iconos de estados basadas en UITest. ATB debajo del personaje con avisos de listo, aturdido y KO.
- Menús de acciones, habilidades, objetos, selección, confirmación y cancelación. Indicador de objetivo independiente de la tarjeta.
- UI enemiga configurable. La tarjeta seleccionada tiene borde y prioridad visual.
- Se probaron varios enemigos y diferentes tamaños de Game View. En formaciones congestionadas quedan superposiciones por resolver.
- Existe PlayerHealthUI, pero no se encontró instalado en las escenas principales revisadas. Falta decidir la HUD de exploración y una presentación de inicio, pausa, opciones y final del MVP.
- Pendiente revisar legibilidad, navegación con mando y accesibilidad. La UI actual usa textos en español incorporados al código.

### 8. Escenarios y contenido — Parcial

- Entrance, Corridors, Throne y Room están habilitadas en la lista de escenas de compilación.
- Cada mapa tiene tilemaps, cámara, luces 2D y navegación. Las conexiones configuradas forman una ruta de ida y vuelta.
- Entrance concentra los ejemplos de interacción y el encuentro encontrado. Las otras escenas tienen infraestructura, con contenido jugable por poblar.
- Pendiente establecer objetivo, recorrido, ritmo, recompensas y cierre. Revisar límites del mapa, colisiones, entradas y salidas en una partida real.

### 9. Cámara — Implementado / parcial

- Cinemachine sigue a Link en exploración y al grupo en combate. Se recupera el seguimiento al finalizar o interrumpir el combate.
- Al cambiar de escena se ajusta el seguimiento tras colocar al jugador. Se mantiene el acercamiento estándar acordado.
- Pendiente comprobar encuadre en toda la ruta y con grupos grandes, pantallas estrechas y límites del mapa.

### 10. Iluminación y postproceso — Parcial

- URP 2D, luces por escena y un perfil global compartido en los cuatro mapas.
- El perfil contiene Bloom, aberración cromática, grano, balance de blancos, Lift/Gamma/Gain, viñeta, destello de lente y tonemapping.
- Pendiente revisar intensidad y consistencia artística, claridad de personajes y texto, coste gráfico y rendimiento en el equipo objetivo.

### 11. Audio — Parcial

- Hay dos archivos musicales y tres efectos de sonido en Resources. Las cuatro escenas tienen una fuente con la misma música configurada para reproducirse en bucle.
- No se encontró un gestor de audio ni llamadas de reproducción de efectos desde los sistemas de juego revisados.
- Pendiente integrar sonidos de pasos, interacción, puertas, ataques y parry; definir continuidad musical y controles de volumen.
- Confirmar permisos de uso de música y arte antes de distribuir una compilación.

### 12. Managers y arquitectura — Implementado / parcial

- GameManager coordina estados de exploración y batalla. BattleManager controla combate y su presentación.
- SceneManagement coordina transiciones; CameraController, UIFade y PartyWorld cubren cámara, cortina y grupo.
- PuzzleSignalBus desacopla placas y puertas. GameEventsManager e InputManager ofrecen eventos de entrada.
- Se usa entrada clásica y el paquete Input System con ambos habilitados.
- Pendiente revisar ciclo de vida de objetos persistentes, duplicados y bloqueo de entrada. Definir una fuente única para guardar estado si se incorpora guardado.

### 13. Progresión, narrativa y guardado — Pendiente

- No se encontró un sistema completo de diálogos, misiones, progreso narrativo, experiencia o guardado en disco.
- Existe el estado Dialogue y un evento para abrir un registro de misiones. No se encontró el flujo completo conectado.
- Para el MVP basta un objetivo claro, una recompensa o cambio de estado y una pantalla de final. Un punto de control sencillo puede ser suficiente.

### 14. Pruebas y distribución — Parcial

- BattleLab, BattleAbilitiesTest, BattleIntegrationTest y BattlePositioningTest sirven para validar mecánicas. UITest sirve de referencia visual.
- Se hicieron pruebas en Play Mode con selección, varios enemigos, estados, resoluciones y limpieza de interfaz.
- No se encontraron pruebas NUnit o UnityTest propias en Assets. Las escenas de prueba están fuera de la lista principal de compilación.
- Pendiente crear una compilación de escritorio, probarla desde cero y registrar errores, rendimiento y controles. Añadir pruebas automatizadas para reglas de combate y transiciones críticas.

## Ruta propuesta al MVP

### 1. Definir una partida corta

Objetivo sugerido: una aventura de 10–15 minutos que comience en Entrance, atraviese un puzle y los pasillos, llegue al trono y termine en Room. Definir qué ocurre al ganar y al perder. Crear una pantalla de inicio y una de final.

**Criterio de salida** — una persona nueva entiende su objetivo y puede reconocer que terminó.

### 2. Completar el recorrido

Colocar los encuentros, un aliado reclutable y una recompensa. Diseñar una batalla normal, una de grupo y un enfrentamiento final. Revisar los puzles y decidir qué estados se conservan al regresar.

**Criterio de salida** — hay una ruta completa sin bloqueos ni contenido de prueba obligatorio.

### 3. Pulir la experiencia

Resolver las superposiciones de UI pendientes. Ajustar estadísticas, tiempos ATB y costes de maná. Completar reacciones y sonidos, revisar luces y añadir instrucciones breves en contexto.

**Criterio de salida** — el jugador reconoce objetivos, estados y respuestas con facilidad.

### 4. Cerrar el estado de partida

Definir un punto de control y restauración de escena, posición, grupo, recursos y progreso de puzles. Si el MVP no tendrá guardado en disco, comunicar que la partida se juega en una sesión y ofrecer reinicio fiable.

**Criterio de salida** — perder o reiniciar nunca deja al jugador bloqueado.

### 5. Validar la entrega

Probar en una compilación independiente el recorrido completo, ida y vuelta, victoria, derrota, reintento, UI y audio. Revisar rendimiento y registrar problemas reproducibles.

**Criterio de salida** — compilación jugable de principio a fin sin errores bloqueantes.

## Fuera del MVP recomendado

Árboles extensos de habilidades, equipo y economía complejos, varias regiones, misiones secundarias, guardado en múltiples ranuras, doblaje y soporte amplio de plataformas pueden esperar. La prioridad es una ruta breve y bien terminada.
