# Reclutamiento

`Assets/Scenes/Entrance.unity` incluye `RecruitableMagus` con el prefab de compañero `MagusAlly` y el diálogo de ejemplo `RecruitmentTest`. Para probarlo, abre solo `Entrance`, entra en Play Mode, acércate a Magus y pulsa E.

La escena `Assets/Scenes/RecruitmentTest.unity` contiene un ejemplo con Magus. Acércate al personaje, míralo y pulsa E. Continúa el diálogo y elige unirse o cancelar. La escena es una copia de prueba de `Entrance` y no está incluida en las escenas de compilación. El guardado en disco se prueba desde una escena incluida en el perfil de compilación.

## Configurar un personaje

1. Coloca `Assets/Prefabs/RecruitableMagus.prefab` en la escena como ejemplo, o crea un objeto con sprite, collider 2D y `RecruitableCharacter`. Usa la capa `Interactable` para que lo detecte el jugador.
2. Asigna **Companion Prefab** al prefab de un NPC con rol `Ally` y datos de personaje. El prefab del seguidor debe ser independiente del objeto interactuable del mapa.
3. Define **Display Name**. Puedes indicar **Required Flag** para exigir una bandera del progreso.
4. Registra el prefab del aliado con **Tools → Fang → Guardado → Actualizar catálogo**. El reclutamiento comprueba el catálogo para que el aliado pueda guardarse.
5. Si dejas **Story** vacío, se muestra una confirmación directa. Si asignas una historia Ink, usa el tag `# recruit` en la rama que acepta la incorporación.

En Ink puedes declarar `EXTERNAL can_recruit()` y usar `+ {can_recruit()} [Unirse al grupo]` para mostrar la opción cuando se cumplan las condiciones. Consulta `Assets/Sources/Dialogue/RecruitmentTest.ink` como ejemplo.

El grupo admite hasta dos compañeros además de Link. Al incorporarse un aliado, desaparecen sus representaciones de reclutamiento en la escena y el sistema de grupo crea el seguidor. El grupo conserva sus recursos al cambiar de mapa y al guardar y cargar.

## Verificación

En Play Mode se comprobó la cancelación, la aceptación mediante Ink, el requisito de bandera, el rechazo de duplicados y la desaparición de dos representaciones del mismo reclutable. Se verificó también el seguimiento tras cambiar de escena y la recuperación de vida y maná al cargar una ranura aislada. Las pruebas invocaron las interacciones desde código.
