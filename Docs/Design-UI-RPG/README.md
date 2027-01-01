# Propuesta de UI de exploración de Fang

Diseño principal aprobado en su variante compacta translúcida. Ver [plan de integración](../Plan-UI-compacta-translucida.md).

## Vista previa

Abrir `index.html` en un navegador. Las pestañas muestran diálogo, decisiones, inventario y libro de misiones. Se puede abrir una vista directamente con `?vista=dialogos`, `?vista=decisiones`, `?vista=inventario` o `?vista=misiones`.

La maqueta usa una captura de la carpeta de diseño del HUD de combate. Los retratos, iconos, textos y datos son ilustrativos. No modifica escenas ni componentes de Unity.

## Lenguaje visual

La vista inicial es **Compacto translúcido**, basada en el HUD compacto de combate. El control **Oscuridad del fondo** ajusta la opacidad entre 15 % y 90 % en las cuatro vistas. **Con paneles** permite comparar la propuesta anterior.

El control **Desenfoque** ajusta el filtro del fondo entre 0 y 20 px. Se aplica al fondo de los contenedores translúcidos y mantiene nítidos los textos e iconos. A 0 px se puede comparar la lectura sin desenfoque.

En la variante translúcida se reducen los marcos, se suavizan las superficies y se mantiene una sombra en el texto. El escenario sigue visible detrás de los menús. Conviene probar el contraste en fondos claros antes de fijar la opacidad definitiva.

- Superficies azul oscuro, líneas doradas y texto crema. El foco se reconoce por borde, color y rombo.
- Los títulos y nombres usan Libre Baskerville en negrita, como el HUD de combate. La licencia OFL acompaña a la fuente. Los datos usan una tipografía de sistema legible.
- Diálogo situado abajo, con retrato pequeño y nombre. Las decisiones aparecen en la misma ventana y conservan el contexto de la conversación.
- Inventario con categorías, cuadrícula y detalle. Las categorías Equipo y Consumibles y la acción Usar son propuestas de diseño que requieren comprobar su soporte en los datos y reglas del juego.
- Libro de misiones con lista, estado, descripción, objetivos y seguimiento.
- El fondo se atenúa en ventanas grandes. Las conversaciones dejan visible el escenario.

## Base existente

- `DialogueRunner` ejecuta Ink y presenta conversaciones y decisiones con IMGUI. Gestiona el estado de diálogo y las elecciones.
- `JournalNotice` presenta diario e inventario y abre el menú con J. `QuestJournal` conserva el progreso y el seguimiento.
- `ExplorationInventory` y `WorldItemDefinition` proporcionan objetos, cantidades, iconos y descripciones.
- `QuestDefinition` define misiones, objetivos y recompensas. `RpgGuiTheme` centraliza estilos de la UI IMGUI.
- El proyecto dispone de uGUI, Input System y recursos de fuentes. Revisar las acciones de entrada existentes antes de conectar nuevas entradas.

## Propuesta de integración en Unity

1. Preparar una escena de prueba independiente y definir resolución de referencia, área segura y escalado del Canvas. Mantener la cámara y la navegación existentes.
2. Crear un tema compartido con colores, fuentes, sprites de borde, fondo, foco e iconos. Preparar retratos de personajes y verificar legibilidad de las fuentes elegidas. Usar sprites de UI con bordes de nueve cortes cuando convenga.
3. Crear prefabs uGUI con TextMeshPro para diálogo, opción, ranura, detalle y fila de misión. Separar presentación y datos para reutilizarlos.
4. Conectar la vista de diálogo a `DialogueRunner` e Ink. Conservar sus decisiones y transiciones de estado. Evitar que una confirmación avance dos líneas en el mismo fotograma.
5. Conectar inventario y diario a sus datos existentes. Definir qué objetos pueden usarse en exploración y si hay equipamiento antes de habilitar esas acciones. Mantener los identificadores de guardado.
6. Coordinar foco y entradas de teclado, mando y puntero con el estado de juego. Evitar que el clic atraviese el menú hacia el mundo y restaurar el foco al cerrar.
7. Probar textos largos, varias opciones, inventario vacío, misiones completadas, resoluciones y retorno a exploración. Sustituir la presentación anterior de forma gradual después de validar cada vista.

La UI de combate y sus reglas continúan independientes durante estas pruebas.
