# Estado del prototipo funcional

## Alcance

RPG 2D en Unity. El prototipo integra exploración, combate en el mundo, grupo, interacción, transiciones, progreso y guardado. La ruta de prueba conecta `Entrance`, `Corridors`, `Throne` y `Room`. Este inventario describe sistemas disponibles y su configuración actual. La ruta sirve para validar la integración; las decisiones de narrativa y producción de contenido se planifican por separado.

## Sistemas disponibles

| Categoría | Disponible en el prototipo | Pendiente de revisión o ampliación |
| --- | --- | --- |
| Navegación | Caminar, correr, roll con colisiones, escaleras, agarre y empuje/halado de cajas. Navegación de NPC y obstáculos en 2D. | Recorrido manual sostenido por esquinas, escaleras y pasos estrechos. Movimiento de exploración con cursor y táctil queda pendiente. |
| Interacción | Detección por proximidad y orientación, resaltado, aviso, interacción con E, puertas con llave, placas, cajas y puertas por señales. | Alcance y claridad de cada interacción en toda la ruta. |
| Escenarios | Cuatro mapas conectados en ambos sentidos, tilemaps, colisiones, navegación, puntos de entrada/salida y fundidos. Ruta funcional de ejemplo. | Distribución de más encuentros, contenido de cada mapa y revisión visual de límites. |
| Cámara | Cinemachine 2D, seguimiento de Link y del grupo en combate, Confiner y zoom ortográfico 5,97 en los cuatro mapas. | Revisar grupos y pasillos adicionales, relaciones de aspecto y encuadre durante acciones. Las zonas de combate por escenario quedan para después. |
| Combate | Encuentro en el lugar, ATB individual y cola de listos, aliados y enemigos múltiples, ataque básico, defensa, parry, habilidades, objetos y selección de objetivos. IA enemiga con elección entre ataque y habilidades disponibles. | Afinar dificultad y decisiones de IA con juego manual. Validar más formaciones y obstáculos. |
| Reglas de combate | Ataque básico recupera 1 MP al causar daño. Parry exitoso recupera 1 MP. Estados temporales, efectos periódicos, recursos, habilidades de grupo, combo compartido y reacciones elementales disponibles en las reglas y datos correspondientes. Aguante de grupo desactivado en la configuración global revisada. | Evaluar balance, costes, tiempos y qué reglas se habilitan en cada encuentro. Los recursos de prueba cubren opciones que no necesariamente se usan todas en la ruta. |
| Formación | Cálculo previo de posiciones y rutas del grupo, búsqueda local de alternativas, comprobación visual y obstáculos. `BattleEncounterGroup` admite grupos definidos, incorporación cercana y posiciones opcionales. | La búsqueda es limitada y puede cancelar si no obtiene un plan o falla el movimiento. Zonas reutilizables por escenario y formaciones por cantidad quedan previstas para más adelante. |
| UI de combate | Tarjetas, vida, maná y estados, barras ATB bajo los personajes, menús, selección resaltada, teclado y ratón. Selección táctil prevista por el mismo selector. UI enemiga configurable y desactivada en las reglas globales revisadas. | Revisar los datos que se muestran, tamaño, legibilidad y superposiciones. Táctil físico y mando pendientes de validación. |
| Grupo | Hasta dos aliados además de Link. Reclutamiento por interacción o diálogo, prevención de duplicados, seguimiento, recuperación y persistencia entre mapas. El combate reutiliza los personajes del mundo. | Revisar colocación y configuración final de cada reclutable. |
| Diálogo y misiones | Ink, decisiones, banderas, condiciones, objetivos de conversación, recogida, apertura, derrota, puzle y llegada. Diario con misiones e inventario, seguimiento y recompensas. | Contenido y presentación definitivos se definen aparte. |
| Guardado | Punto de guardado, una ranura en disco con copia de respaldo, recuperación ante archivo dañado, escena, posición, recursos, grupo, inventario, misiones y objetos de mundo compatibles. Carga desde diario o derrota. | Comprobar identificadores únicos al añadir objetos. Los puzles temporales recalculan sus señales. |
| Animación y efectos | Movimiento direccional, acciones, ataques, lanzamientos, efectos y presentación de impactos. | Revisar transiciones y completar o aprobar reacciones de daño, curación y derrota. |
| Iluminación y postproceso | URP 2D, luces de escena y perfiles de postproceso compartidos. | Ajustar intensidad y claridad visual en la ruta completa. |
| Audio | Recursos musicales y efectos de muestra. | Integración consistente de efectos, mezcla, continuidad musical, controles de volumen y permisos de distribución por revisar. |
| Gestores | GameManager, BattleManager, SceneManagement, cámara, fade, grupo, señales, progreso y guardado coordinan los sistemas. | Vigilar duplicados y ciclo de vida al añadir mapas o gestores. |

## Evidencia de validación

- Los registros de `Estabilidad-general.md`, `Balance-fase-9.md` y `Ruta-del-corredor.md` documentan pruebas en el editor de transiciones, combate, puzles, misiones, guardado, derrota y UI. Varias prepararon posiciones, estados o entradas por código.
- La ruta de ejemplo tiene recursos en los cuatro mapas incluidos en Build Profiles. La revisión actual comprobó esas referencias y la lente de las cuatro escenas mediante MCP.
- Se comprobó en Play Mode la formación de Link, un aliado y un enemigo con posiciones iniciales simuladas en Entrance. Los tres quedaron visibles, el combate llegó a los turnos y la lente mantuvo 5,97.
- Se verificaron reclutamiento y recursos del aliado mediante pruebas controladas. `Entrance` contiene un reclutable de Magus y también un Magus con datos de enemigo. Conviene decidir la colocación definitiva de ambos al cerrar el contenido.
- Las pruebas del editor cubren casos concretos. Queda pendiente una pasada manual completa a velocidad normal y una validación de entrega cuando se decida generar una build.
- Durante la inspección con escenas de vista previa aparecieron avisos de luces globales duplicadas. Cada mapa inspeccionado contiene una luz global activa. Conviene comprobar si los avisos se reproducen al jugar con una sola escena cargada.

## Criterios de cierre propuestos

1. Recorrer la ruta completa con controles reales, reclutar, resolver la caja y las puertas, combatir y volver por las transiciones.
2. Revisar selección, datos y superposiciones de UI con varios participantes y distintas relaciones de aspecto.
3. Verificar victoria, derrota, carga, recursos y seguimiento del grupo sin bloqueos.
4. Ajustar balance, visibilidad, sonido y reacciones que afecten la claridad. Registrar fallos y corregir los bloqueantes.
5. Definir la entrega del prototipo después de estas comprobaciones. La prueba en una build independiente queda pendiente hasta que se autorice esa etapa.

Las zonas de combate personalizadas por escenario quedan para una fase posterior. El posicionamiento automático y las posiciones opcionales existentes permiten continuar las pruebas actuales.
