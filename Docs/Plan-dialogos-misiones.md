# Diálogos y misiones en Fang

Referencia de diseño: tutorial Unity + Ink y su proyecto de ejemplo
https://github.com/shapedbyrainstudios/quest-system

## Fases

1. **Diálogo base**. Instalar Ink, conectar IInteractable, bloquear el movimiento durante la conversación y mostrar texto y decisiones. Probar con GuardiaEntrada.ink en una escena independiente.
2. **Estado narrativo**. Consolidar identificadores, condiciones y acciones. Validar etiquetas y prevenir efectos repetidos. La primera versión incluye flags y estados básicos de misión en memoria.
3. **Misiones**. Definir objetivos y recompensas mediante datos, registrar progreso desde eventos de combate e interacción, crear diario y seguimiento. Evitar completar o entregar recompensas dos veces.
4. **Inventario de exploración**. Unificar cantidades y objetos de misión con el inventario de combate existente, preservando los recursos individuales de los aliados.
5. **Guardado y derrota**. Guardar estado de mundo, grupo, inventario y misiones en puntos de control. Restaurar la última partida al morir y comprobar transiciones de escenas.
6. **Integración y pruebas**. Incorporar NPC a Entrance, Corridors, Throne y Room; probar decisiones, retorno a escenas, carga y recuperación tras derrota.

## Uso inicial

El menú Tools/Fang/Crear escena de diálogo de prueba crea una copia de Entrance y añade un guardia de prueba. Abrir la escena generada y pulsar Play. Acercarse al guardia, mirar hacia él y pulsar E. E, Espacio o Enter avanzan el texto. Las opciones se eligen con el ratón o las teclas numéricas. Esc cierra la conversación.

El panel actual es provisional y utiliza IMGUI. El estado narrativo vive durante la sesión y se reinicia al volver a iniciar Play. Todavía no se guarda en disco. Las etiquetas admitidas son `flag:id`, `quest:start:id` y `quest:complete:id`. La función Ink `has_flag(id)` consulta las flags.

## Prueba de misiones y llaves

Abrir `Assets/Scenes/QuestTest.unity` y pulsar Play. Hablar con el guardia con E y aceptar el encargo. Tomar la llave con E, abrir la puerta con E y volver a hablar con el guardia. J abre el diario, con las pestañas Misiones y Objetos. J o Esc lo cierran.

Los objetos de exploración usan `WorldItemDefinition` y `WorldItemPickup`. Cada recogida necesita un `pickupId` único. Una puerta con llave usa `Door` con Key Controlled y `KeyDoorInteractable`. El campo Consume Key permite consumirla al abrir. Las puertas de señales mantienen su configuración anterior.

Las definiciones de misión se guardan en `Assets/Resources/Quests`. Los objetivos se completan en orden. Collect consulta el inventario, Unlock identifica la puerta y Talk se comunica desde una etiqueta Ink `talk:id`. Los identificadores deben coincidir con los objetos y eventos.

La misión de prueba cubre recogida, apertura y conversación. El inventario de exploración y el diario permanecen durante la sesión. El guardado en disco queda para una fase posterior.

## Consolidación de la fase 3

La escena `Assets/Scenes/QuestConsolidationTest.unity` añade una exploradora y una misión con placa, derrota de Magus y llegada a una zona. Habla con la exploradora, pisa la placa de misión, derrota a Magus y visita la marca. La insignia se entrega al completar. Abre el diario con J y selecciona «Seguir misión» para cambiar el objetivo mostrado en pantalla.

Los objetivos adicionales son Defeat, SolvePuzzle y Reach. Para enemigos, Encounter Id identifica cada aparición y Quest Target Id permite agrupar enemigos del mismo tipo. Para puzles, coloca `QuestPuzzleCompletion` junto a la señal que confirma la solución. Para zonas, usa `QuestArea` con un collider marcado Is Trigger y un Area Id. Los eventos únicos se recuerdan durante la sesión y las recompensas se entregan una vez.

En la definición de misión se configuran objetos de recompensa y flags de finalización. Ink puede consultar `quest_state(id)` con 0 para inactiva, 1 para activa y 2 para completada, además de `has_flag(id)`. El guardado en disco sigue pendiente.
