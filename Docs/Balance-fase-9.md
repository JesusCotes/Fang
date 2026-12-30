# Fase 9 — Balance y validación del prototipo

## Estado

Balance inicial aplicado. Validación de reglas y simulaciones completadas.
La dificultad percibida por una persona sigue pendiente de una prueba jugada.
La IA estratégica, la narrativa y las builds quedan fuera de esta fase de trabajo.

## Configuración global

Las reglas del combate se editan en `Assets/Resources/Combat/BattleRules.asset`.
También se accede desde **Tools → Fang → Combate → Reglas globales** o desde
el botón **Abrir reglas globales** del BattleManager.

BattleManager carga este recurso al iniciarse y permanece con GameManager
entre escenas. Si se inicia directamente en una escena sin estos gestores,
el arranque crea los servicios necesarios. Los datos propios de personajes,
habilidades y encuentros se editan en sus respectivos recursos.

## Repetir la validación

En Unity, abrir **Tools → Fang → Combate → Validar fase 9**.
La herramienta crea objetos temporales, ejecuta nueve comprobaciones y muestra los valores
de los recursos de personaje. La estimación de carga usa los ajustes del BattleManager
activo cuando está disponible y excluye animaciones, pausas y modificadores.

## Resultados iniciales

- Nueve comprobaciones correctas, incluyendo victoria y derrota grupales en la simulación lógica.
- Se corrigió el parry con guardia para recuperar un único punto de maná.
- En `ElementalTerrainTest`, una partida automatizada con ataques básicos y parry
  terminó en victoria y recuperó el estado de exploración. Se usó velocidad de editor 4×
  y se respondieron las ventanas de parry automáticamente. Este recorrido no mide
  la dificultad para una persona.
- Unity compiló sin errores registrados.

## Ajuste aplicado

| Recurso | Antes | Ahora |
| --- | --- | --- |
| Link | ATK 1, SPD 4 | ATK 3, SPD 4 |
| Magus aliado | ATK 1, SPD 1 | ATK 2, SPD 3 |
| Magus enemigo | HP 10, ATK 1, SPD 1 | HP 16, ATK 3, SPD 2 |
| Eco | ATK 1 | ATK 2 |
| Habilidades elementales | Potencia 3 | Potencia 4 |
| Pulso / Onda | Potencia 4 / 3 | Potencia 5 / 4 |

Los costes de maná y la defensa se mantienen. Con referencia de 4 s y velocidad 3,
la carga estimada es 3 s para Link, 4 s para Magus aliado y 6 s para Magus enemigo.
El tiempo real entre acciones incluye animaciones y pausas.

## Comparación

Se simularon duelos y grupos con ataques básicos o con una habilidad fija cuando
había maná. Las simulaciones omiten animaciones, decisiones tácticas y parry.
Se descartó una variante con Magus enemigo a velocidad 3 tras perder el duelo
de ataques básicos. Con velocidad 2 ganaron los cuatro escenarios simulados.

En Play Mode, `ElementalTerrainTest` terminó en derrota con 5 ataques básicos
y 8 habilidades, sin parry automático. Es una escena de estrés con tres enemigos
Magus; el resultado depende también de la selección de objetivos de la IA.
Queda evaluar la dificultad de Entrance con controles manuales.

## Validación entre escenas

Se ejecutó el recorrido automatizado a velocidad normal en Play Mode.
Se comprobó la derrota en Entrance, la carga de un checkpoint aislado y la victoria
tras el reintento. El recorrido continuó por Corridors, Throne y Room, y regresó
hasta Entrance. El mismo BattleManager permaneció activo en las transiciones.

| Encuentro | Acciones del grupo | Parry automáticos | Vida de Link al ganar |
| --- | --- | --- | --- |
| Entrance | 4 | 1 | 10 |
| Corridors | 3 | 1 | 10 |
| Throne | 7 | 0 | 4 |

La prueba preparó en memoria los requisitos de acceso y llamó a los mismos
gestores de transición y combate. No recorrió físicamente las áreas ni evaluó la
destreza de una persona. Room no contiene un encuentro colocado.
Se usó un archivo temporal único para el checkpoint.

## Siguiente revisión

1. Jugar a velocidad normal con varios aliados y enemigos, alternando ataques,
   habilidades, guardia y parry. Registrar duración, maná restante y turnos por personaje.
2. Revisar si la presión de varios enemigos Magus resulta adecuada para el encuentro.
3. Comprobar derrota y reintento desde la interfaz, además de victoria y regreso al mapa.
4. Ajustar los valores en recursos de prueba y trasladar los aprobados a los recursos
   usados por los encuentros reales.
