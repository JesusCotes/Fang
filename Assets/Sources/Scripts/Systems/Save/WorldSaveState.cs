using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class WorldSaveState
{
    private static readonly HashSet<string> doors = new HashSet<string>();
    private static readonly Dictionary<string, Vector3> boxes = new Dictionary<string, Vector3>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetSession() { doors.Clear(); boxes.Clear(); }
    public static string Key(Component component)
    {
        var scene = component.gameObject.scene;
        var key = new StringBuilder(scene.path).Append("|world|");
        int depth = 0;
        for (Transform t = component.transform; t != null; t = t.parent)
        {
            if (++depth > 128) throw new System.InvalidOperationException("Jerarquía demasiado profunda para guardar.");
            // Los índices absolutos cambian cuando se destruyen otros objetos al cargar.
            int ordinal = 0;
            int index = t.GetSiblingIndex();
            if (t.parent != null)
            {
                for (int i = 0; i < index; i++)
                    if (t.parent.GetChild(i).name == t.name) ordinal++;
            }
            else if (scene.IsValid())
            {
                foreach (var root in scene.GetRootGameObjects())
                    if (root.name == t.name && root.transform.GetSiblingIndex() < index) ordinal++;
            }
            key.Append(t.name.Length).Append(':').Append(t.name).Append('#').Append(ordinal).Append('/');
        }
        return key.ToString();
    }

    private static string LegacyKey(Component component)
    {
        string path = component.gameObject.scene.path;
        int depth = 0;
        for (Transform t = component.transform; t != null; t = t.parent)
        {
            if (++depth > 128) throw new System.InvalidOperationException("Jerarquía demasiado profunda para guardar.");
            path += "/" + t.name + "#" + t.GetSiblingIndex();
        }
        return path;
    }
    public static bool DoorLatched(Component door)
    {
        string key = Key(door);
        if (doors.Contains(key)) return true;
        if (!doors.Contains(LegacyKey(door))) return false;
        doors.Add(key);
        return true;
    }
    public static void LatchDoor(Component door) { doors.Add(Key(door)); }
    public static bool TryBox(Component box, out Vector3 position)
    {
        string key = Key(box);
        if (boxes.TryGetValue(key, out position)) return true;
        if (!boxes.TryGetValue(LegacyKey(box), out position)) return false;
        boxes[key] = position;
        return true;
    }
    public static void RememberBox(Component box) { boxes[Key(box)] = box.transform.position; }
    public static void ApplyScene(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded) return;
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var door in root.GetComponentsInChildren<Door>(true))
                if (door.isActiveAndEnabled) door.RestoreWorldState();
            foreach (var box in root.GetComponentsInChildren<PushableObject>(true))
                if (box.isActiveAndEnabled) box.RestoreWorldState();
        }
    }
    public static void CaptureScene()
    {
        foreach (var box in Object.FindObjectsByType<PushableObject>(FindObjectsInactive.Include))
            if (box.gameObject.scene.IsValid() &&
                (box.gameObject.activeInHierarchy || !TryBox(box, out _))) RememberBox(box);
    }
    public static void Capture(SaveGameData data)
    {
        CaptureScene();
        data.latchedDoors = new List<string>(doors);
        foreach (var pair in boxes) data.boxes.Add(new SavePosition { key = pair.Key, position = pair.Value });
    }
    public static void Restore(SaveGameData data)
    {
        ResetSession();
        if (data.latchedDoors != null) foreach (var key in data.latchedDoors) doors.Add(key);
        if (data.boxes != null) foreach (var box in data.boxes) boxes[box.key] = box.position;
    }
}
