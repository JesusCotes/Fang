# Validación de la fase 5 — Guardado y derrota

## Alcance de la prueba

Se usó Unity Editor, la escena `Entrance` y una ranura temporal distinta de la partida del jugador. Se comprobó también un recorrido `Entrance` → `Corridors` → carga de `Entrance`. Los cambios de estado se realizaron por código para reproducir los casos con precisión. No se guardaron cambios de escena durante Play Mode.

## Comprobado en Play Mode

| Caso | Resultado |
| --- | --- |
| Guardar y cargar | Se recuperaron escena, posición, vida y maná de Link. |
| Grupo | Se recuperó un aliado sin duplicarlo. Se verificaron también sus valores de vida y maná. |
| Inventario y misión | Se recuperaron dos llaves, la bandera de prueba y el progreso de la misión. |
| Mundo | Se recuperaron la posición de la caja, la puerta permanente y el identificador del enemigo derrotado. |
| Derrota | Se aplicó daño letal por código y se recorrió la secuencia real de derrota. Se invocó el evento del botón «Cargar partida» y se volvió a exploración. |
| Victoria | Se aplicó daño letal al enemigo y se recorrió la secuencia de victoria. Su derrota persistió tras cargar. |
| Punto de guardado | Se invocó la interacción del cristal por código. |
| Transición | Se abrió `Corridors` mediante el controlador de transición y se cargó el guardado de `Entrance`. |
| Carga durante activación | Se activaron caja y puerta al recibir `sceneLoaded`. Se reprodujo y corrigió un fallo de identificación del mundo. Se repitió con un guardado anterior y uno nuevo. |

## Corrección

Las claves de cajas y puertas dependían de índices absolutos de jerarquía. Al destruir otros objetos durante la entrada, los índices podían cambiar. Ahora se usa el nombre y el ordinal entre hermanos del mismo nombre, con lectura de las claves anteriores cuando coinciden. Se reaplica el estado de los objetos activos después de cargar la escena. Si se reordenan o eliminan hermanos del mismo nombre, las claves todavía pueden cambiar. Conviene usar identificadores persistentes explícitos al ampliar el sistema.

## Límites y pendientes

- No se reprodujo el bloqueo de Unity durante estas pasadas. Esto no demuestra la causa del bloqueo anterior ni garantiza que no vuelva a ocurrir.
- Los clics y la proximidad al cristal no se probaron con entrada física. La derrota y victoria se simularon aplicando daño directamente.
- Quedan por probar una partida desde el menú inicial, ausencia o corrupción del archivo, recuperación desde `.bak`, y una build ejecutable. La carga actual no recupera automáticamente desde `.bak`.
- Las puertas de llave dependen de identificadores de puerta y banderas de narrativa. Los puzles temporales recalculan sus señales. Los objetos sin soporte específico no se guardan automáticamente.

La traza de la pasada final está en `Docs/Fase5-traza-corregida.txt`. La traza previa a la corrección está en `Docs/Fase5-traza-antes-correccion.txt`.
