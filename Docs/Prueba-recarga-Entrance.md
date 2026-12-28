# Prueba de recarga en Entrance

Se realizaron dos recargas en Play Mode mediante una ranura temporal del editor. No se modificó el archivo de partida del jugador.

## Preparación

1. Se desactivó temporalmente a Magus para preparar el guardado.
2. Se reclutó a Magus como aliado y se añadieron dos llaves al inventario mediante código.
3. Se inició `ruta_corredor` y se registró su primer objetivo.
4. Se guardó a Link en `(-5.52, -1.21)` con 9 de vida y 3 de maná.
5. Se modificó la posición, la vida, el maná, el inventario, la misión y el grupo en memoria.
6. Se solicitó la carga mediante `SaveService.LoadLast()`.

## Primera recarga

La operación pasó de 0 a 0,9 y terminó con `isDone=True`. Se registraron la descarga de la escena anterior, los `Awake` de Link y Magus, el evento `sceneLoaded` y la restauración. La carga completa tardó aproximadamente 1,5 segundos según las marcas del registro.

Se restauraron 9 de vida, 3 de maná, dos llaves, un aliado y la etapa 1 de la misión. Después Magus inició un combate y Link fue reposicionado por el sistema de batalla.

## Segunda recarga

Se solicitó la carga desde combate y se desactivó a Magus al recibir `sceneLoaded`. Link terminó en `(-5.52, -1.21)`, en exploración, con los mismos recursos, misión y un único seguidor. La traza detallada de esta pasada está en `Docs/Prueba-recarga-Entrance-traza.txt`.

## Resultado

No se reprodujo el bloqueo en estas dos pasadas. El progreso 0,9 fue transitorio y la operación finalizó. No se probó una derrota real ni una escena distinta. La prueba no determina la causa de los bloqueos anteriores.
