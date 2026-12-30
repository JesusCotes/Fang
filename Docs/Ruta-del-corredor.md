# Ruta del corredor

La misión se juega en las escenas reales, en el orden `Entrance` → `Corridors` → `Throne` → `Room`.

## Recorrido

1. En `Entrance`, habla con la Exploradora con E y acepta el encargo. Recoge la llave cercana con E. La puerta del extremo norte abre el acceso al corredor con E.
2. En `Corridors`, mantén X mientras miras la caja y usa la dirección de movimiento para empujarla o halarla hasta la placa. Las rejas quedan abiertas al activar la placa. Derrota al eco del corredor.
3. En `Throne`, derrota a Magus. La salida hacia `Room` requiere los objetivos anteriores.
4. En `Room`, camina hasta la marca dorada para completar la misión y recibir la insignia.

J abre el diario con la descripción, los objetivos y el inventario. Las salidas de regreso conservan sus conexiones originales.

Los combates contra el eco y Magus se pueden completar en cualquier orden. La salida hacia `Room` requiere ambos. Si falta uno, el aviso indica cuál queda pendiente y el diario marca el combate ya completado.

## Configuración

Los objetos añadidos están agrupados bajo `Ruta del corredor` en cada escena. Los identificadores principales son `ruta_corredor`, `llave_guardia`, `puerta_guardia`, `placa_corredor`, `Corridors/eco`, `Throne/Magus` y `meta_corredor`.

La salida de entrada exige la bandera de la puerta y la salida del corredor exige la bandera del puzle. La salida del trono comprueba el progreso de la misión. Los accesos sin condiciones siguen funcionando como antes.

El antiguo Magus de `Entrance` queda desactivado y el encuentro de la ruta está en `Throne`. La apariencia del eco reutiliza el prefab de Magus con un color distinto y sus propios datos de combate. Los sprites de la ruta están en `Assets/Resources/UI/Icons`.

## Herramientas de edición

- `Tools/Fang/Route Art/Generate Missing Assets` crea únicamente los PNG ausentes. Conserva los existentes y no abre ni guarda escenas.
- `Tools/Fang/Route Art/Regenerate Existing Sprites` sobrescribe los cuatro PNG tras confirmar. Conserva sus referencias e importación. Los objetos que usen esos sprites mostrarán el arte actualizado.
- `Tools/Fang/Route Art/Assign Item Icons` configura los iconos de las definiciones de llave e insignia. Guarda solo esos recursos cuando cambian.
- `Tools/Fang/Build Corridor Route in Game Scenes` es una herramienta de montaje inicial. Crea objetos y configura la misión en las cuatro escenas, que guarda explícitamente. Rechaza una ruta ya existente para evitar duplicados. Para cambios cotidianos se editan los objetos y recursos desde el Inspector.

El material `IndicadoresRuta.mat` se mantiene como recurso compartido. La herramienta de montaje lo referencia junto con los sprites, el diálogo y las definiciones de misión. `QuestGiverMarker` controla en ejecución la visibilidad y animación del indicador mediante el identificador de misión.

## Verificación

En Unity se recorrió la ruta con MCP, usando interacción y daño programáticos. Se comprobó que la puerta rechaza la apertura sin llave, que la placa abre las rejas, que las dos victorias avanzan el diario y que la llegada entrega una sola insignia. También se comprobó el regreso a escenas anteriores y la carga de una ranura temporal.

Se verificaron rutas completas de NavMesh hacia los objetivos. Queda pendiente una pasada manual con teclado para valorar el agarre de la caja, la visibilidad y el alcance de las interacciones.

Se probaron ambos órdenes de los combates y la restauración de una partida temporal con Magus completado y el eco pendiente.
