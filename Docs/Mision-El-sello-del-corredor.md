# El sello del corredor

## Visión

Misión principal para Link en `Entrance` → `Corridors` → `Throne` → `Room`. Duración objetivo de 15 a 25 minutos en una primera partida, pendiente de medir con jugadores. La misión amplía la actual «Ruta del corredor» y conserva sus sistemas de entrada, combate y recompensa.

La salida del recinto está sellada. La Exploradora cree que Magus protege el mecanismo que mantiene cerrada la sala. Link debe recuperar la llave de acceso, reactivar dos mecanismos del corredor y vencer a los guardianes antes de reclamar el sello.

## 1. Entrance — El encargo

1. La Exploradora señala el acceso cerrado. Link habla con ella con E y acepta el encargo. El diario se activa con J.
2. La llave está fuera de la ruta directa, junto a unos restos visibles desde el camino. Un mensaje de inspección cercano dice «El guardia escondió la llave junto a la escalera». El jugador busca y recoge la llave con E.
3. Una patrulla sencilla protege el regreso. Se puede rodear si el espacio lo permite. Si hay combate, sirve para practicar ataque, defensa y parry.
4. Link vuelve al acceso norte, abre la puerta con E y entra a `Corridors`. Sin llave aparece un aviso claro. La puerta queda abierta al regresar.

Diálogo propuesto de la Exploradora

> «El corredor se cerró cuando Magus regresó al trono. La llave está junto a la escalera. Después tendrás que liberar las rejas desde dentro. ¿Te encargas?»

Opciones «Acepto» y «Volveré después». Rechazar permite hablar de nuevo.

## 2. Corridors — Las dos rejas

1. La primera reja se ve desde el acceso. Una placa iluminada y una caja muestran la relación entre ambos elementos. Link mantiene X para agarrar la caja y la empuja o hala hasta la placa.
2. La primera reja se abre y permanece abierta. Un aviso y el cambio visual confirman el resultado. La placa registra `placa_corredor`.
3. Más adelante hay una escalera y un paso estrecho. Un ramal corto lleva a una segunda caja y una segunda placa. Una inscripción señala «El segundo contrapeso libera el paso al trono». El jugador mueve la segunda caja hasta su placa para abrir la reja final.
4. El Eco patrulla después de la primera reja. Su derrota es obligatoria para terminar la misión. El jugador puede resolver la segunda placa antes o después de combatir al Eco.
5. La salida hacia `Throne` exige ambas placas y la derrota del Eco. Si falta algo, el aviso enumera los objetivos pendientes.

Las cajas deben poder recuperarse desde ambos lados. Reservar espacio para girar y halar, y evitar rincones sin salida. Las placas solo admiten cajas y cada reja queda abierta tras activarse. Las escaleras y el movimiento entre obstáculos aportan la dificultad física. El roll puede ayudar a desplazarse, sin exigirlo para completar la misión.

## 3. Throne — El guardián del sello

1. Al entrar, una inscripción avisa que el sello está bajo la custodia de Magus. Hay espacio libre para prepararse y abrir el diario.
2. Un encuentro de dos guardianes reutiliza los datos del Eco con identificadores de aparición distintos. La prioridad de objetivos y el uso de habilidades aportan variedad. Se colocan juntos para iniciar un combate de grupo mediante `BattleEncounterGroup`.
3. Magus espera cerca del trono en un encuentro separado. El jugador puede vencer primero a los guardianes para reducir la presión. Magus sirve de prueba final de guardia, parry y gestión de maná.
4. La salida a `Room` exige la derrota de los guardianes y de Magus. No colocar ambos encuentros tan cerca que se unan accidentalmente. Tras vencer, mostrar «El sello del trono se ha debilitado. La sala está abierta».

Propuesta de equilibrio inicial — conservar las estadísticas actuales de Eco y Magus, probar primero dos ecos en grupo y ajustar tras una partida manual. No aumentar simultáneamente vida, daño y velocidad. El cristal inicial permite recuperar una partida tras la derrota.

## 4. Room — La recompensa

1. Una marca dorada guía a Link hasta el pedestal. Al entrar en la zona se completa `meta_corredor`.
2. El diario entrega una `Insignia del corredor` y activa `ruta_corredor_completa`. Mostrar «Misión completada» y el aviso de recompensa una sola vez.
3. El jugador puede regresar a las escenas anteriores. El estado de puertas, cajas, encuentros y recompensa debe conservarse. El pedestal no entrega otra insignia al volver a pisarlo.

## Objetivos para Unity

Ampliar `Assets/Resources/Quests/RutaCorredor.asset` si se desea sustituir la ruta actual. Conservar `questId = ruta_corredor` y los identificadores existentes evita duplicar la misión. Si se necesita una versión independiente, crear otro `QuestDefinition` con otro ID y revisar todas las condiciones de salida y el diálogo.

| Orden | Tipo | Target ID | Descripción del diario |
| --- | --- | --- | --- |
| 1 | Collect | `llave_guardia` | Busca la llave junto a la escalera. |
| 2 | Unlock | `puerta_guardia` | Abre la puerta de la entrada. |
| 3 | SolvePuzzle | `placa_corredor` | Activa la primera placa. |
| 4 | SolvePuzzle | `placa_segunda` | Activa el segundo contrapeso. |
| 5 | Defeat | `Corridors/eco` | Derrota al Eco del corredor. |
| 6 | Defeat | `Throne/guardian_1` | Derrota al primer guardián. |
| 7 | Defeat | `Throne/guardian_2` | Derrota al segundo guardián. |
| 8 | Defeat | `Throne/Magus` | Derrota a Magus. |
| 9 | Reach | `meta_corredor` | Llega al pedestal de la sala. |

Asignar el mismo `parallelGroup = despejar_corredor` a los objetivos 3 y 4, y otro grupo común `combates_finales` a los objetivos 5 a 8. Así el diario acepta eventos en cualquier orden dentro de cada grupo. Los eventos de derrota y puzle se registran por identificador. Las restricciones físicas y de salida deben seguir impidiendo acceder a la sala antes de tiempo.

## Montaje recomendado

- Reutilizar `DialogueInteractable`, el diálogo Ink de la Exploradora, `WorldItemPickup`, `KeyDoorInteractable`, `Door`, `PushableObject`, `PressurePlate` y `QuestPuzzleCompletion`. Cada placa lleva señal propia, ID de puzle propio y una puerta con `openOnce` activo.
- Configurar la segunda placa con señal `ruta_segunda_placa` y `puzzleId = placa_segunda`. Vincular la segunda puerta a esa señal. Configurar `acceptsCharacters = false` y revisar la máscara de detección de cajas.
- Colocar los dos guardianes bajo un `BattleEncounterGroup` y asignar un `Encounter Id` único a cada enemigo. Revisar su formación, la separación del jefe y las rutas de navegación.
- Mantener el bloqueo por `requiredQuestId` en la salida de `Throne` y actualizar `requiredQuestStage` al inicio de Reach, que en esta propuesta es 8. El acceso desde `Corridors` debe comprobar las dos placas y la derrota del Eco. Revisar `AreaExit` antes de elegir entre una comprobación del diario y las banderas existentes.
- Para los avisos de inspección, usar diálogos breves o interacciones existentes. Comprobar en el editor si la interacción disponible basta para mostrar texto. El diseño no requiere un sistema nuevo de pistas.
- Evitar que el Magus reclutable de `Entrance` y el jefe representen al mismo personaje simultáneamente. Para esta versión de la historia, retirar o desactivar el reclutable de entrada si sigue presente. No es necesario un aliado para ganar.
- Conservar la recompensa `InsigniaCorredor` y la bandera de finalización en la definición. Actualizar el catálogo de guardado si se crean recursos nuevos. Revisar el texto de Ink y compilarlo después de editarlo.

## Pruebas de aceptación

1. Rechazar y aceptar el encargo después. Intentar abrir sin llave y comprobar el aviso.
2. Resolver las dos placas en distinto orden si la geometría lo permite. Verificar que un personaje sobre ellas no las active y que ninguna caja quede atrapada.
3. Vencer al Eco antes y después de activar la segunda placa. Comprobar el diario y los avisos de salida.
4. Vencer al grupo y al jefe. Verificar que no se incorporen enemigos de otro encuentro por accidente y que la salida permanezca cerrada mientras falten objetivos.
5. Guardar en un punto accesible, perder un combate y cargar. Revisar recursos, puertas, cajas, enemigos y progreso recuperados desde el guardado.
6. Llegar al pedestal, regresar y volver a entrar. Confirmar una sola recompensa y una misión completada.
7. Recorrer la misión con teclado en una build independiente. Registrar duración, vida y maná restantes, claridad de pistas y posibles bloqueos. Ajustar después del primer recorrido humano.

Esta propuesta describe contenido y montaje. La segunda placa, los guardianes y las nuevas posiciones requieren colocación y validación en Unity.
