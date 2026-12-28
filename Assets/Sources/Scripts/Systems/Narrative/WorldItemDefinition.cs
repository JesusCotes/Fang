using UnityEngine;

[CreateAssetMenu(menuName = "RPG/Exploration/World Item", fileName = "WorldItem")]
public class WorldItemDefinition : ScriptableObject
{
    [Tooltip("Identificador único y estable para objetivos y guardado.")]
    public string itemId;
    public string displayName;
    [Tooltip("Icono mostrado en el inventario de exploración.")]
    public Sprite icon;
    [TextArea(2, 5)] public string description;
}
