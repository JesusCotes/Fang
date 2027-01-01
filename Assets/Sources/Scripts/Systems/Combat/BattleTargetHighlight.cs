using UnityEngine;

// Indicador en el mundo, independiente de las tarjetas del HUD.
public sealed class BattleTargetHighlight
{
    private readonly GameObject root;
    private readonly Material material;
    private readonly LineRenderer arrowBorder, arrow;

    public BattleTargetHighlight(Transform parent)
    {
        root = new GameObject("Indicador de objetivo");
        root.transform.SetParent(parent, false);
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        material = new Material(shader);
        arrowBorder = CreateLine("Borde de la flecha");
        arrow = CreateLine("Flecha");
    }

    private LineRenderer CreateLine(string name)
    {
        var go = new GameObject(name, typeof(LineRenderer));
        go.transform.SetParent(root.transform, false);
        var line = go.GetComponent<LineRenderer>();
        line.sharedMaterial = material;
        line.useWorldSpace = true;
        line.positionCount = 3;
        line.numCornerVertices = 3;
        line.numCapVertices = 3;
        line.alignment = LineAlignment.View;
        line.startColor = line.endColor = name.StartsWith("Borde")
            ? new Color(.16f, .07f, .02f, 1) : new Color(1f, .82f, .19f, 1);
        return line;
    }

    public void Update(SpriteRenderer sprite, BaseCharacter character, bool visible, Color tint)
    {
        bool active = visible && character != null && character.gameObject.activeInHierarchy &&
            sprite != null && sprite.enabled;
        root.SetActive(active);
        if (!active) return;
        arrow.startColor = arrow.endColor = tint;

        Bounds bounds = sprite.bounds;
        float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 5f);
        float width = Mathf.Max(.18f, bounds.extents.x * .60f) * (1f + .03f * pulse);

        float arrowSize = Mathf.Max(.14f, width * .38f);
        Vector3 tip = new Vector3(bounds.center.x, bounds.max.y + .08f + .07f * pulse, bounds.center.z);
        for (int i = 0; i < 3; i++)
        {
            Vector3 point = i == 1 ? tip : tip + new Vector3(i == 0 ? -arrowSize : arrowSize, arrowSize * .8f, 0);
            arrowBorder.SetPosition(i, point);
            arrow.SetPosition(i, point);
        }
        float stroke = Mathf.Max(.012f, width * .04f);
        SetLine(arrowBorder, sprite, stroke * 2.5f, 20);
        SetLine(arrow, sprite, stroke * 1.4f, 21);
    }

    private static void SetLine(LineRenderer line, SpriteRenderer sprite, float width, int offset)
    {
        line.sortingLayerID = sprite.sortingLayerID;
        line.sortingOrder = Mathf.Min(32767, sprite.sortingOrder + offset);
        line.startWidth = line.endWidth = width;
    }

    public void Dispose()
    {
        if (root != null) Object.Destroy(root);
        if (material != null) Object.Destroy(material);
    }
}
