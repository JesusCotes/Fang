# Fang | Plan de narrativa y misiones del MVP

Propuesta de diseño y desarrollo. Actualiza el recorrido de [El sello del corredor](Mision-El-sello-del-corredor.md). La [ruta jugable actual](Ruta-del-corredor.md) sirve de referencia para las pruebas de regresión. Las escenas, diálogos y recursos de producción siguen intactos.

## La experiencia que queremos probar

El jugador ve una puerta con una campana grabada durante los primeros minutos. Mucho después, en el trono, oye sonar esa misma campana. Queremos que sepa adónde volver incluso antes de abrir el diario. En el regreso encuentra una galería abierta, descubre qué ocurrió con la guardia y puede tomar un atajo. Al final decide qué hacer con los nombres de los desaparecidos.

Una misión principal y una secundaria breve comparten lugares y consecuencias. Objetivo provisional de 20 a 30 minutos en la primera partida. Ajustar con pruebas humanas. La secundaria se puede omitir y terminar después de la principal.

| Visita | Algo que cambia | Decisión o reto |
|---|---|---|
| Entrada | La Exploradora busca a su hermano Ivo | Buscar una llave y reconocer la puerta de la campana |
| Corredores | Una reja separa al grupo del trono | Mover una caja y vencer al Eco, en cualquier orden |
| Trono | El custodio toca la campana | Entender por qué volver y guardar antes del regreso |
| Corredores, vuelta | Se abre la galería con dos guardianes | Priorizar objetivos y buscar las señales de los guardias |
| Entrada, vuelta | La puerta reconoce el toque de llamada | Reproducir el relevo, buscar la llave antigua y abrir un atajo |
| Trono, vuelta | La llave permite cruzar el umbral | Prepararse y vencer al custodio |
| Sala | El sello guarda las voces de la guardia | Liberarlas, decidir el destino del registro y recibir la insignia |

## Guion jugable de «El sello del corredor»

Los nombres de lugares son los que verá el jugador. Los nombres técnicos se reservan para el montaje. Cada conversación corta ofrece una respuesta útil al repetirla. Las indicaciones entre paréntesis son de dirección.

### 1 · Entrance | Los que faltan

Al comenzar, la Exploradora espera junto al camino. En el trayecto a la escalera se ve una campana partida grabada sobre una puerta lateral. Al examinarla se lee «Cuartel de guardia. Solo se abre al toque de relevo». Se puede inspeccionar antes de aceptar.

> **Exploradora** — Anoche oí a mi hermano llamar desde el otro lado de esta puerta. Ivo lleva tres años desaparecido.  
> **Jugador · ¿Qué dijo?** — «Nos falta el relevo». Es lo que decía cuando llegaba tarde a buscarlo.  
> **Jugador · Voy a investigar.** — Busca el llavero del portero. Cuando empezaron los gritos, lo vi correr hacia la escalera.  
> **Jugador · Ahora no.** — Me quedo aquí. Si vuelve a llamar, quiero oírlo.

Aceptar inicia la misión. La pregunta de contexto devuelve a las dos opciones. Al repetir sin llave dice «Mira detrás de los cajones, al pie de la escalera». Un rastro de metal y un destello identifican la llave. Sacar un cajón hacia el pasillo enseña a halar. Dejar un borde libre para agarrarlo y acceso a un reinicio local. Abrir con E la puerta norte. Mantener la llave del guardia en el inventario para admitir recogida anticipada.

### 2 · Corridors | El peso de la guardia

Una línea tallada une una placa con la reja norte. Un cajón encajado contra la pared requiere halar, rodear y empujar en otro eje. La placa acepta solo cajas. Al acertar, un pestillo cae y la reja queda abierta. Enfocar brevemente el pestillo solo la primera vez. La galería lateral exhibe la misma campana partida de la entrada.

El Eco patrulla fuera de la trayectoria de la caja. Es el primer combate obligatorio, con ataques legibles para practicar defensa y parry. Si se intenta salir antes de vencerlo, la inscripción del umbral dice «Queda una voz de guardia en el corredor». Si falta la placa, mostrar «La cadena de la reja termina en la placa del suelo». El diario registra ambas acciones en cualquier orden.

### 3 · Throne | La llamada

El custodio permanece detrás de una barrera. Usar un actor de diálogo separado del enemigo. El disparador espera a que termine la transición y permite repetir la conversación con E si se interrumpe.

> **Custodio** — ¿Vienes a dar el relevo?  
> **Jugador · Vengo por Ivo.** — Fue el último en abandonar su puesto. Aún lo oigo pasar lista.  
> **Jugador · Abre la sala.** — Si abro ahora, ocuparás el lugar de uno de ellos.  
> **Custodio** — Hace tres años sellé sus voces aquí. La llave se quedó en el cuartel. Escucha.

(Gira hacia la campana. La cámara sigue su mirada. Suena un toque y el emblema se ilumina. Aparece también el texto «La campana partida responde desde los corredores».)

> **Custodio** — He abierto la galería de guardia. Allí dejaron escrito el relevo. Tócalo en la puerta del cuartel, junto a la escalera.

Confirmar la última línea registra la llamada. El diario cambia a «Vuelve a los corredores y busca la galería de la campana partida». Al repetir, el custodio resume la pista. Permitir guardar junto al acceso al trono, fuera del radio de combate. El jugador puede volver libremente. La escena de la entrada se actualizará cuando se cargue.

### 4 · Corridors | Los dos centinelas

La galería abierta deja ver el emblema iluminado y dos enemigos. La ruta ya despejada sigue libre. Los dos guardianes protegen el registro en un único encuentro. Uno rápido y frágil ejerce presión, el otro prepara golpes lentos. Diferenciarlos por silueta o emblema, nombre y aviso de acción. Probar la victoria en solitario y con aliado. Evitar que el grupo se una a otros encuentros.

Tras vencer, examinar el registro. La interacción presenta dos notas y las guarda como pista consultable en el diario.

> **Orden del capitán** — El farol cierra la ronda.  
> **Nota de Ivo** — Al oír la campana, alzamos el escudo de inmediato. Hoy tampoco llegó nadie a sustituirnos.

El margen tiene una hoja plegada con el nombre de Ivo. Ofrecer «Leer la carta» o «Dejarla aquí». Leer abre la secundaria. Dejarla conserva la interacción para más tarde. La puerta de regreso a la entrada permanece libre.

### 5 · Entrance | El relevo

La Exploradora se vuelve hacia la puerta al acercarse el grupo.

> **Exploradora** — ¡La oí desde aquí! Mira, los tres relieves se han soltado.  
> **Si falta el registro** — Había un libro de turnos en la galería de los corredores. ¿Lo encontraste?  
> **Si ya leyó el registro** — Ivo siempre terminaba apagando el farol. Decía que así la noche sabía que podía irse.

Los tres relieves son campana, escudo y farol. Antes de la llamada están inmóviles. Tras la llamada se pueden inspeccionar. Leer el registro revela cómo liberar el seguro y habilita el intento. Cada pulsación muestra el símbolo y su nombre. La solución es **campana → escudo → farol**. Comprobar al tercer toque, permitir limpiar y repetir sin daño. Tras dos fallos ofrecer releer las notas. Tras cuatro, ofrecer indicar el primer símbolo. Si sale a mitad, reiniciar solo la tentativa. Una vez resuelto, abrir para siempre.

Dentro hay una llave antigua en un tablero vacío y una palanca de servicio. La palanca abre un atajo bidireccional entre el cuartel y el vestíbulo del trono mediante dos pares de salida y entrada. Puede usarse sin recoger la llave y permite volver por ella. Mantener disponible el camino largo. Si la geometría impide el atajo directo, probar primero un acceso al extremo norte de los corredores.

### 6 · Throne | El último turno

Si falta la llave, el custodio dice «Busca el tablero de llaves dentro del cuartel». Al abrir la barrera, dejar la preparación y el cristal de guardado accesibles. La batalla comienza al confirmar el desafío.

> **Custodio** — Juré que nadie pasaría mientras quedara un guardia en su puesto.  
> **Jugador · Tu turno terminó.** — Ojalá bastara con decirlo. Tendrás que romper el juramento.  
> **Jugador · Dame un momento.** — Llevo tres años esperando. Puedo esperar un poco más.

Al confirmar, retirar al interlocutor y activar al jefe en una posición segura. Usar el encuentro actual de Magus como base. Darle un golpe fuerte anunciado y una acción de recuperación que deje tiempo para responder. Ajustar primero los datos y comprobar qué acciones requieren cambios de IA. Al vencer, el sello se agrieta y se abre la sala. Tras derrota, reconstruir el desafío desde el punto guardado o permitir el reintento de combate existente. No repetir la llamada.

### 7 · Room | Abrir el sello

La marca dorada señala el pedestal. Entrar en la zona muestra el objetivo «Examina el sello». Hace falta interactuar. El jugador oye la última lista.

> **Voz de Ivo** — Puerta norte, cubierta. Galería, cubierta. ¿Quién viene a relevarnos?  
> **Jugador · La guardia ha terminado.** — (Se apagan las luces una a una.)  
> **Voz de Ivo** — Entonces… ¿ya podemos volver a casa?

Elegir «Llevar el registro a la entrada» o «Dejarlo junto a la campana». Ambas opciones liberan las voces. La primera muestra el libro junto a la Exploradora y la segunda lo conserva en la sala. Confirmar entrega una Insignia del corredor y activa el epílogo correspondiente. Al volver al pedestal, solo se puede leer la última inscripción. Si se cierra antes de elegir, el sello sigue disponible.

## Secundaria | La carta de Ivo

> **Carta** — Si llegas antes que yo, no esperes en la puerta. Dejé la insignia de padre donde guardábamos las botas.

Tomar la carta inicia la secundaria. En el cuartel, examinar el banco de las botas permite recoger la insignia familiar. Mostrar una muesca reconocible incluso antes de leer la carta. Volver a la Exploradora con ambos objetos.

> **Exploradora** — Le dije que la había perdido. La llevaba cosida al forro de la bota.  
> **Jugador · Te la dejó a ti.** — Gracias. Cuando se abra la sala, dile que llegué a tiempo.

Si la principal terminó, cambiar la última frase por «Gracias. Esta noche dormiré en casa». Si entregó antes, añadir al pedestal la opción «Tu hermana llegó a tiempo» con respuesta «Lo sabía». Esta opción vuelve a la elección del registro. La entrega habilita una reserva de curación de un uso junto al cristal del trono. La recompensa sigue disponible después del jefe. Registrar el uso al aplicar la curación. Mantener separados los objetos narrativos y los consumibles personales de combate.

Si coinciden varias conversaciones, ofrecer «Sobre el sello», «Sobre Ivo» y «Salir». Una conversación secundaria nunca avanza el objetivo principal por accidente.

## Contrato de progreso

Usar dos definiciones nuevas, `sello_corredor` y `carta_ivo`, durante el desarrollo. Mantener la ruta anterior como referencia en un montaje separado. En la versión final solo un encargo principal debe estar disponible. Los ID siguientes son propuestas. Una fila representa un objetivo salvo el grupo de dos acciones indicado.

| ID de objetivo | Tipo y destino | Resultado observable |
|---|---|---|
| buscar_llave | Collect · llave_guardia | Indica la puerta norte |
| abrir_norte | Unlock · puerta_guardia | Permite entrar a corredores |
| placa y eco | SolvePuzzle · placa_corredor + Defeat · Corridors/eco | Grupo paralelo. Ambos habilitan el trono |
| llamada | Talk · custodio_llamada | Habilita la galería y los relieves |
| centinelas | Defeat · guardia_galeria × 2 | Dos apariciones distintas habilitan el registro |
| leer_turnos | Talk · registro_turnos | Guarda las dos notas y habilita el puzle |
| relevo | SolvePuzzle · relevo_cuartel | Abre el cuartel |
| antigua | Collect · llave_antigua | Indica cómo volver al trono |
| umbral | Unlock · barrera_trono | Permite desafiar al jefe |
| custodio | Defeat · Throne/Magus | Abre la sala |
| pedestal | Reach · meta_corredor | Pide examinar el sello |
| liberar | Talk · sello_liberado | Final elegido, insignia y epílogo |

En la secundaria, aceptar la carta registra su lectura y abre la misión. Los objetivos son Collect de `insignia_familiar` y Talk de `entrega_ivo`. Confirmar la entrega comprueba y retira una insignia familiar y registra la conversación en una operación única. La carta permanece como texto consultable. La reserva depende de misión completa y uso pendiente.

### Reglas de implementación

- Las condiciones de avance rigen el camino de ida. El regreso ordinario queda libre. La barrera del jefe se controla dentro de Throne para que la primera visita siempre sea posible. El atajo exige su propia apertura y desemboca fuera de los disparadores.
- Usar ID distintos para misión, objetivo, tipo de enemigo y aparición. Los guardianes comparten `questTargetId` y tienen `encounterId` distintos. Una baja solo cuenta una vez. El alias visible «Custodio» evita confundir al jefe con el Magus reclutable. Diferenciar también sus retratos y nombres en combate.
- Un objetivo terminado queda registrado aunque se gaste el objeto. Las puertas consultan su estado de apertura permanente. Los hechos irreversibles se guardan una vez. Las condiciones derivadas, como la visibilidad de la galería, se recalculan al cargar.
- El diario indica el siguiente lugar, la acción y la pista conocida. Mostrar únicamente objetivos pendientes del grupo activo. Las notas ya leídas se pueden volver a consultar. El jugador conserva la misión seguida cuando acepta la secundaria.

## Arquitectura reutilizable

### Base comprobada en el proyecto

| Ya existe | Límite que afecta al diseño |
|---|---|
| QuestDefinition, QuestJournal y NarrativeProgress | Seis tipos de objetivo. Los grupos admiten Defeat, SolvePuzzle y Reach. Talk se cuenta en la etapa activa. El guardado usa índices y cantidades por misión |
| DialogueRunner, DialogueInteractable, Ink y FangDialogueView | Cada apertura crea una historia con un interlocutor. Las etiquetas se procesan al leer la línea. Falta distinguir final, cancelación y error |
| ExplorationInventory, WorldItemPickup y KeyDoorInteractable | Hay cantidades, recogidas únicas y consumo opcional. Falta una entrega de diálogo que valide y aplique varios efectos juntos |
| PuzzleSignalBus, PressurePlate, Door y QuestPuzzleCompletion | Admiten señal local, apertura permanente y registro de solución. Falta la secuencia ordenada de símbolos |
| AreaExit, AreaEntrance, SceneManagement y CameraController | Las salidas consultan bandera y etapa numérica. Se carga una escena a la vez. La cámara sigue al jugador o al grupo de combate |
| BattleEncounterGroup, EnemyCombatTrigger, PartyRoster y SaveService | Hay grupos, bajas persistentes, aliados y guardado manual. Falta coordinar aparición narrativa, desafío y restauración |

### Componentes que desarrollar o ampliar

1. **Progreso y condiciones.** Añadir un ID estable a cada objetivo, consultas por ID y una notificación después de cada cambio confirmado. Reutilizar el diario para la progresión. Crear condiciones serializables de bandera, misión, objetivo, cantidad de objeto y enemigo derrotado, con todas, cualquiera y negación. Compartirlas entre puertas, interacciones, Ink, disparadores y actores. Evitar revisar condiciones cada fotograma. Reevaluar al habilitar, al terminar la carga y al cambiar los datos relevantes.
2. **Acciones con efectos persistentes.** Una operación identificada valida requisitos, aplica cambios y publica el resultado una vez. Incluir iniciar misión, registrar conversación, entregar o retirar objeto, elegir una opción excluyente y marcar un hecho. Validar el conjunto antes de retirar objetos. Evitar que una notificación intermedia complete la misión dos veces. Reservar las recompensas de fin para QuestJournal. No ejecutar además una etiqueta de finalización manual.
3. **Diálogo.** Extender DialogueRunner con resultado finalizado, cancelado o error, cambio de hablante y retrato por línea, y consultas de objetivo e inventario. Ink conserva texto, decisiones y variantes. El director recibe señales de presentación y devuelve el control cuando terminan. Una decisión confirmada emite una acción con ID. Esc antes de confirmar no concede el resultado. Como cada apertura reconstruye Ink, guardar las elecciones relevantes en el progreso de Fang.
4. **Mundo condicionado.** Un componente activo controla la presencia de objetos hijos, colisiones y disponibilidad de interacción. Priorizar actores colocados en escena. Activar el grupo de guardianes cuando corresponda y respetar las bajas guardadas. Para apariciones dinámicas futuras, asociar cada instancia a un ID persistente y un punto de aparición. No conservar referencias a objetos de escenas descargadas.
5. **Dirección de secuencias.** NarrativeDirector ejecuta pasos configurables de enfocar, esperar, orientar, mover, reproducir reacción, conversar, activar encuentro y devolver control. Usar referencias locales por rol, con el jugador resuelto en ejecución. CameraController conserva encuadre y límites. Suspender temporalmente la IA del actor dirigido. Si no existe animación, usar orientación o retrato. Si falla una ruta, terminar el movimiento tras un límite y permitir continuar el diálogo.
6. **Puzles y pistas.** Un componente de secuencia acepta una lista ordenada de símbolos y emite la señal de solución existente. Configurar pistas, reinicio, intentos y señal desde el Inspector. Añadir retorno de caja a una posición segura, sin ocupar al jugador ni cerrar puertas ya abiertas. Probar la placa original antes de añadir variantes.
7. **Herramientas de autoría.** Validar en el editor IDs duplicados, referencias inexistentes, condiciones imposibles evidentes, entradas sin pareja, recompensas fuera del catálogo, etiquetas desconocidas y grupos incompatibles. Permitir ver objetivo actual y por qué falla una condición. Documentar una plantilla con personaje, condición, diálogo, objetivo, efecto, variante de repetición y prueba de carga.

### Coordinación y recuperación

El director toma el control de la secuencia. DialogueRunner puede abrir dentro de ella y al cerrar devuelve el control al director. Hoy exige Exploration y al cerrar vuelve a Exploration, así que hay que adaptar ambos puntos. Evitar que el jugador camine, abra el diario o inicie un combate accidental entre líneas. Un inicio de combate explícito devuelve la cámara y cede el control a BattleManager. Al saltar, cancelar, cambiar de escena o fallar, liberar cámara, IA y controles una sola vez. Saltar animaciones no selecciona respuestas.

Ejemplo de la llamada, con nombres de acciones propuestos para el Inspector.

~~~text
Al entrar en la zona, si el objetivo llamada está activo
  Esperar fin de transición y tomar control
  Orientar al custodio hacia el jugador
  Abrir Ink y esperar la señal de campana
  Enfocar la campana, mostrar destello y texto, volver al grupo
  Reanudar Ink y esperar confirmación
  Al confirmar, registrar custodio_llamada una vez
  Al cancelar, dejar disponible Hablar
  Devolver control
Al cargar Corridors o cambiar el progreso
  Galería abierta si llamada está completada
  Cada guardián visible si la galería está abierta y sigue vivo
~~~

Guardar en puntos seguros de exploración. Conservar los datos actuales y versionar el formato antes de cambiar índices. Traducir índices antiguos con una tabla de la versión original, sin interpretar una etapa antigua con el orden nuevo. Para una partida anterior de ruta_corredor, mantener disponible su recorrido hasta terminar o definir una migración explícita antes de publicar. Probar en ranura aislada. Restaurar progreso, inventario y bajas antes de evaluar presencia y disparadores. No reproducir pagos, llamadas ni conversaciones por el mero hecho de cargar.

## Orden de desarrollo y criterios de salida

| Fase | Trabajo | Prueba para pasar a la siguiente |
|---|---|---|
| 0 · Referencia | Registrar la ruta actual, posiciones útiles, espacios de combate y conexiones. Preparar escenas de ensayo y guardado aislado | Completar la ruta actual y recuperar una partida de referencia |
| 1 · Progreso | ID de objetivo, condiciones, notificaciones, acciones únicas y compatibilidad de guardado | Una llave recogida antes de aceptar cuenta. Dos misiones simultáneas no comparten contadores. Una recompensa repetida se rechaza |
| 2 · Primer recorrido de prueba | Conectar una conversación Ink en Throne con una puerta en Corridors y un objeto en Entrance. Añadir cancelación y mundo condicionado | Cancelar mantiene la puerta cerrada. Confirmar, volver, recoger, guardar y cargar conserva el cambio sin duplicar el objeto |
| 3 · Presentación | Integrar cámara, orientación, reacción, espera y retorno al diálogo en la llamada | Saltar, cancelar y terminar devuelven cámara y control. El evento confirmado se ejecuta una vez |
| 4 · Recorrido completo | Montar placa, galería, registro, símbolos, atajo, guardado, desafío y pedestal | Terminar la principal en ambos órdenes de placa y Eco. Reintentar tras derrota. Volver a cada escena sin bloqueos |
| 5 · Reutilización | Crear la secundaria con los mismos componentes. Añadir variantes y validar los recursos | Se puede aceptar antes o después del final y entregar una vez sin añadir código específico para Ivo |
| 6 · Ajuste | Probar teclado, lectura de pistas, guardado anterior y nuevo, y build independiente | Registrar tiempos, atascos, recursos y derrotas. Corregir bloqueos y repetir pruebas |

### Dificultad y validación

- La entrada enseña a halar sin presión. El corredor exige cambiar el eje. El cuartel exige deducir una secuencia. No combinar combate activo con manipulación de cajas. Dar pistas con texto y símbolos además de luz o sonido.
- Probar tres perfiles de juego, en solitario sin parry perfecto, con aliado y con uso frecuente de habilidades. Registrar vida, maná, objetos, duración y número de acciones por encuentro. El jefe debe ser vencible sin la secundaria. Ajustar una variable por prueba.
- Observar si el jugador identifica la puerta al oír la llamada, comprende el cambio de objetivo y encuentra el atajo. Si vuelve sin saber qué busca, revisar la pista antes de añadir marcadores. Si repite trayectos vacíos, acortar el retorno.
- Automatizar condiciones, eventos duplicados, órdenes paralelos, elección excluyente, entrega sin objeto y migración. En Play Mode probar interrupciones, caja atascada, carga antes y después de la llamada, doble entrada a la galería, derrota contra el jefe y segunda visita al pedestal. Validar también dejar la carta y recogerla tras el final.

Para el MVP quedan fuera un editor de grafos propio, un generador general de oleadas y el guardado a mitad de una cinemática. Revisar su necesidad cuando una segunda aventura demande esas funciones.
