# El relevo de la guardia | Diseño jugable y revisión de arquitectura

Esta revisión sustituye el reparto y los encuentros del [plan de narrativa](Plan-RPG-narrativa-y-misiones.md) para el próximo prototipo. Mantiene la campana, el cuartel y la carta de Ivo. La [ruta actual](Ruta-del-corredor.md) sigue funcionando como referencia. Las posiciones nuevas son propuestas pendientes de probar con colisiones y navegación reales.

## Reparto y riesgos encontrados

| Papel | Recursos comprobados | Decisión para la misión |
|---|---|---|
| Link | Prefabs/Link y LinkCharacterData, 10 PV, velocidad 4 | Debe poder terminar solo |
| Patrullas | BlueImp/BlueImp, 50 PV, velocidad 0,2 y 3 de resistencia | Crear una variante de misión. Probar primero 6–8 PV y velocidad 2. Ajustar al observar cuántas acciones consigue hacer |
| Rival | Prefabs/Magus, 16 PV | Duelo en el trono. Solo una victoria habilita la oferta |
| Interlocutor y aliado | Prefabs/RecruitableMagus y CombatPartyExample/MagusAlly, 10 PV | Conservar el reclutamiento existente y trasladar la oferta desde Entrance al lugar del duelo |
| Jefe | Vaati/Sorcerer/VaatiSorcerer y Vaati/Reborn/VaatiRebornData, 24 y 36 PV base | Un encuentro. BattleForm ya comprueba el umbral de vida, por defecto 50 % si sigue vivo. Comprobar el caso de daño letal que salta el umbral |

Los PV base de Reborn no indican por sí solos la vida efectiva al transformarse. No asumir dos barras completas. El Eco de Magus queda disponible para futuras misiones. La Exploradora continúa como NPC de diálogo.

En las escenas guardadas hay Blue Imps con identificadores históricos Entrance/Magus, Corridors/eco y Throne/Magus. La misión actual escucha los dos últimos. Copiar esos ID al nuevo rival o al jefe puede acreditar victorias incorrectas y ocultar enemigos al cargar. Usar un montaje de ensayo separado y nuevos ID. No renombrar encuentros de partidas existentes sin migración.

## Recorrido y diálogos

### 1 · Entrance | La puerta que suena

La Exploradora detiene a Link junto a la escalera. Una puerta lateral tiene grabadas una campana, un escudo y un farol. Si se inspecciona, responde «Solo al toque de relevo». El jugador debe verla antes de ir al norte.

> **Exploradora** — Mi hermano Ivo desapareció con la última guardia. Anoche oí que pasaba lista detrás de esa puerta.  
> **Link · ¿Quién la cerró?**  
> **Exploradora** — Magus. Y desde entonces no deja que nadie se acerque al trono.  
> **Link · Iré a hablar con él.**  
> **Exploradora** — Busca la llave del portero bajo la escalera. Los duendes la escondieron entre los cajones.

«Después» deja el encargo disponible. Halar un cajón revela la llave. Un Blue Imp recorre el camino al norte. El jugador puede evitarlo aprovechando el giro de la patrulla. La llave abre la puerta norte. El cristal permite guardar.

### 2 · Corridors | El primer cierre

Un Blue Imp vigila el torno de la reja. La placa y la caja se sitúan fuera de su persecución inicial. Link puede vencerlo o mover primero la caja. El puzle exige halar, cambiar de lado y empujar. Una cadena conecta la placa y la reja. Al fijar el contrapeso, la reja se abre permanentemente. El vigilante protege el paso final al trono. El diario muestra ambas tareas en paralelo.

En un lateral, una galería enrejada lleva el mismo emblema que el cuartel. Se ve un libro al otro lado. La primera visita deja una pregunta concreta sobre cómo llegar a él.

### 3 · Throne | El rival

Magus se interpone entre Link y la campana. Se detiene su patrulla. Un actor de conversación recibe la interacción antes de habilitar el combate.

> **Magus** — Si tocas esa campana, Vaati sabrá que queda alguien vivo aquí.  
> **Link · Ivo sigue pidiendo el relevo.**  
> **Magus** — Esa voz me hizo abrirle la puerta una vez. No voy a cometer el mismo error.  
> **Link · Apártate.** → Duelo.  
> **Link · Necesito prepararme.** → Exploración, sin iniciar el duelo.

Tras la victoria, esperar el cierre de resultados. Aparece Magus herido en un punto seguro. Se puede retomar la conversación si se cierra.

> **Magus** — Espera. Has roto la marca que me dejó Vaati. Ahora puedo oír a Ivo sin oírlo a él.  
> **Magus** — Un toque abre la galería. Allí encontrarás la orden del relevo. El cuartel guarda la llave de la cámara de Vaati.  
> **Link · Toca la campana.**

El toque abre la galería y actualiza el diario antes de ofrecer el reclutamiento. La cámara muestra la campana local y un texto indica «Una reja se alza en los corredores». Después se ofrece la decisión.

> **Magus** — Conozco sus trampas. Déjame ir contigo.  
> **Link · Ven conmigo.** → Intentar reclutar y confirmar solo al incorporarse.  
> **Link · Espera aquí.** → Magus permanece junto al trono y se puede reclutar después.

### 4 · Corridors | La emboscada

La galería ya está abierta. Las baldosas centrales tienen marcas de garras. Un corredor lateral más largo evita el disparador. Con Magus en el grupo aparece «¿Ves esas marcas? Pisa junto al muro». Sin él, las marcas y una baldosa rota dan la misma pista visual.

Si Link pisa el centro, dos Blue Imps salen de nichos opuestos. Mostrar el aviso antes del contacto. Esperar a que el jugador suelte cualquier caja. Activar un grupo aislado sin incorporar patrullas vecinas. Cada enemigo aparece una vez. Evadir la trampa es una solución válida y la misión no exige estas bajas.

El registro contiene dos pistas que se conservan en el diario.

> «El farol cierra la ronda».  
> «En cuanto suena la campana, levantamos el escudo».

Una carta opcional activa la búsqueda de la insignia familiar de Ivo en el banco del cuartel. Entregarla a la Exploradora desbloquea la reserva de curación del plan anterior.

### 5 · Entrance | El cuartel

> **Exploradora** — ¡Volvió a sonar! Esta vez los relieves se movieron.

Tras leer el registro, pulsar campana, escudo y farol en ese orden. Mostrar los nombres además de los símbolos. Un error reinicia únicamente el intento. Ofrecer las pistas tras dos errores. En el cuartel se recoge la llave antigua. Una palanca abre un atajo de ida y vuelta al vestíbulo del trono con AreaExit y AreaEntrance. Llegar sin la llave permite volver por ella. Conservar siempre el recorrido original.

### 6 · Throne → Room | El dueño de las voces

La llave antigua abre la puerta a Room. Colocar el último cristal antes del umbral. Usar Room como arena si el espacio permite la formación, los ojos de Reborn y la cámara. Si la prueba de espacio falla, montar el encuentro al fondo de Throne y reservar Room para el desenlace.

> **Vaati, con la voz de Ivo** — Abre, por favor. Ya casi es de día.  
> **Si Magus acompaña a Link** — Ivo jamás pedía que abrieran. Pedía el relevo.  
> **Si Link está solo, inscripción del registro** — «La guardia solicita el relevo desde su puesto».  
> **Vaati** — Tres años llamando y al fin alguien contesta. ¿Vienes a ocupar su lugar?  
> **Link · Vengo a terminar la guardia.** → Combate.  
> **Link · Retroceder.** → Regresar al vestíbulo o prepararse.

La transformación sucede dentro del combate. Solo la victoria final habilita el pedestal. Retirar la finalización automática por pisar la marca en la nueva misión.

> **Ivo** — Puerta norte, cubierta. Galería, cubierta. ¿Quién nos releva?  
> **Link** — La guardia ha terminado.  
> **Ivo** — Entonces deja la puerta abierta. Mi hermana sigue ahí fuera.

Confirmar la liberación entrega una Insignia del corredor, devuelve la exploración y cambia el diálogo de la Exploradora. Si la carta sigue pendiente se puede completar. No obligar a otro viaje para cobrar.

## Contrato para el diario

Definición nueva de ensayo sugerida, relevo_guardia. Mantener un único propietario del progreso de cada objetivo.

| Orden | Registro | Consecuencia |
|---|---|---|
| 1–2 | Collect llave_guardia, Unlock puerta_guardia | Paso a Corridors |
| 3–4 | SolvePuzzle placa_corredor y Defeat relevo/corridors/vigia en paralelo | Paso a Throne |
| 5 | Defeat relevo/throne/magus | Habilitar interlocutor vencido |
| 6 | Talk relevo_llamada | Abrir galería y permitir oferta |
| 7 | Talk relevo_registro | Consultar pistas y habilitar relieves |
| 8 | SolvePuzzle relevo_cuartel | Abrir cuartel |
| 9–10 | Collect llave_antigua, Unlock relevo_camara | Paso a Room |
| 11 | Defeat relevo/room/vaati | Activar pedestal |
| 12 | Talk relevo_liberar | Entregar insignia y epílogo |

La patrulla, la trampa, el atajo, la carta y reclutar a Magus son opcionales. Las salidas de regreso normales no consultan el avance de ida.

## Qué desarrollar primero

1. **Encuentro iniciado por diálogo.** DialogueRunner necesita comunicar resultado y decisión. Las etiquetas actuales se ejecutan al leer una línea. No disparar una batalla al imprimirla. Esperar la confirmación y el retorno a Exploration que exige GameManager.EnterBattle. Bloquear el inicio por proximidad mientras la conversación sea obligatoria. Cerrar con Esc conserva la interacción.
2. **Reclutamiento tras victoria.** BattleManager marca la baja y desactiva el enemigo. Emitir una notificación al terminar la limpieza y consultar las bajas persistentes por ID al cargar. Un controlador separado mantiene el rival, el interlocutor y el aliado mutuamente excluyentes. Usar RecruitableCharacter y PartyRoster existentes. Grupo lleno o fallo de catálogo conserva la oferta. El aliado usa sus propios datos de inicio. Tras cargar, respetar los recursos guardados. Ink necesita consultar si un aliado pertenece al grupo.
3. **Condiciones del mundo.** Evaluar al cargar y al confirmar cambios. Mantener activo el controlador aunque oculte sus hijos. Reutilizar banderas y hechos del diario. El toque confirmado se registra una vez incluso al cerrar la oferta. Resolver la galería al cargar Corridors sin referencias a objetos descargados.
4. **Trampa reutilizable.** Estados armada, disparada y resuelta. Para el MVP usar dos instancias previamente colocadas e inactivas con IDs relevo/galeria/a y relevo/galeria/b. Un disparador exclusivo del jugador registra la activación. Al volver, reconstruir solo los supervivientes. Resolver por bajas persistentes, nunca por la mera activación. Excluir diálogos, carga y transición. Probar dos puntos libres y navegables fuera de la posición del jugador.
5. **Puzle y cierre.** Añadir el lector de secuencias al bus de señales. Reutilizar puertas permanentes, recogidas únicas y retorno bidireccional. Incorporar el atajo, la conversación de Vaati y el pedestal. Añadir después los movimientos de cámara y reacciones con restauración garantizada al cancelar.

## Prueba de aceptación antes de ampliar el mapa

Preparar una copia aislada del trono y una ranura temporal. Cancelar el duelo, perderlo y ganarlo en pruebas separadas. Solo tras ganar debe aparecer la oferta. Tocar la campana, rechazar, salir, volver y aceptar. Guardar y cargar antes y después de reclutar. Comprobar un único Magus, el paso a la galería y la continuidad del grupo. Usar el mismo componente de desafío con Vaati sin oferta posterior.

Después verificar la trampa evitada, disparada y resuelta al recargar. Probar el puzle fallido y correcto, atajo sin llave, combate final con y sin aliado, transformación, derrota, reintento y recompensa única. Medir acciones por enemigo, vida y maná restantes y espacio de formación en Room. Ninguna de estas pruebas está certificada por la revisión de archivos.
