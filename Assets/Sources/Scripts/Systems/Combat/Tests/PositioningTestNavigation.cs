using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Navegación exclusiva de la escena de prueba, orientada al plano XY.
[DefaultExecutionOrder(-10000)]
public class PositioningTestNavigation : MonoBehaviour
{
    public Rect[] floorAreas;
    private NavMeshData data;
    private NavMeshDataInstance instance;

    private void Awake()
    {
        var sources = new List<NavMeshBuildSource>();
        Bounds localBounds = new Bounds();
        Quaternion rotation = Quaternion.Euler(90, 0, 0);
        bool first = true;
        foreach (Rect area in floorAreas)
        {
            var center = new Vector3(area.center.x, area.center.y, 0);
            sources.Add(new NavMeshBuildSource {
                shape = NavMeshBuildSourceShape.Box, area = 0,
                transform = Matrix4x4.TRS(center, rotation, Vector3.one),
                size = new Vector3(area.width, .1f, area.height)
            });
            var local = new Bounds(Quaternion.Inverse(rotation) * center,
                new Vector3(area.width, .1f, area.height));
            if (first) { localBounds = local; first = false; } else localBounds.Encapsulate(local);
        }
        localBounds.Expand(1);
        var stations = FindAnyObjectByType<PositioningTestStations>();
        int agentType = stations != null && stations.enemy != null && stations.enemy.agent != null
            ? stations.enemy.agent.agentTypeID : NavMesh.GetSettingsByIndex(0).agentTypeID;
        data = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(agentType), sources, localBounds, Vector3.zero, rotation);
        if (data != null) instance = NavMesh.AddNavMeshData(data, Vector3.zero, rotation);
    }

    private void OnDestroy()
    {
        if (instance.valid) instance.Remove();
        if (data != null) Destroy(data);
    }
}
