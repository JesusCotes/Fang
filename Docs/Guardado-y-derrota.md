# Guardado y derrota

## Uso

- En `Entrance` hay un cristal de guardado cerca del punto inicial de Link. Acércate, oriéntate hacia él y pulsa E.
- Desde el diario (J) se puede cargar la última partida con confirmación.
- Al perder un combate, «Cargar partida» recupera el último guardado. Si todavía no hay uno, se mantiene «Reintentar» en el combate.
- El archivo se guarda en `Application.persistentDataPath` como `fang-save.json`. Se utiliza una sola ranura y se conserva una copia `.bak` al sobrescribir.

## Estado incluido

Se guardan la escena y posición de Link, la vida, el maná y los objetos de combate de cada miembro, los aliados reclutados, el inventario de exploración, las banderas, las misiones y sus objetivos. También se conservan los enemigos derrotados con identificador, las puertas de apertura permanente y las posiciones de cajas empujables.

Los puzles temporales vuelven a evaluar sus señales al cargar. Los enemigos sin `Encounter Id` pueden reaparecer. Los objetos recogibles y las puertas de llave necesitan identificadores únicos para conservar su estado.

## Preparación de escenas

El prefab `Assets/Prefabs/SaveCheckpoint.prefab` se puede colocar en otras escenas. Su collider es un disparador y utiliza la capa Interactable. El catálogo de guardado relaciona los GUID de assets con personajes y objetos. Después de crear assets nuevos, ejecuta Tools > Fang > Guardado > Actualizar catálogo. También se actualiza al generar una build.

Las escenas que se quieran cargar deben estar incluidas en la lista de escenas de Build Profiles. Para probar la carga sin modificar esa lista, usa `Entrance`. Si quieres cargar desde `SaveCheckpointTest`, inclúyela temporalmente en la lista y retírala antes de generar la build.

## Prueba

Abre `Assets/Scenes/Entrance.unity`. Guarda en el cristal y carga desde el diario. Verifica que vuelvan la posición y los recursos guardados. Para comprobar la derrota, guarda primero y pierde un combate. Las comprobaciones automatizadas del editor pueden usar una ranura temporal separada.
