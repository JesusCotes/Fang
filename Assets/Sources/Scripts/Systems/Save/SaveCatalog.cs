using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable] public class SaveCatalogEntry { public string id; public UnityEngine.Object asset; }

// Referencias estables a assets. El editor genera el catálogo usando sus GUID.
public class SaveCatalog : ScriptableObject
{
    public List<SaveCatalogEntry> entries = new List<SaveCatalogEntry>();
    private static SaveCatalog instance;
    public static SaveCatalog Instance => instance != null ? instance : instance = Resources.Load<SaveCatalog>("Save/SaveCatalog");
    public string Id(UnityEngine.Object asset)
    {
        if (asset == null) return null;
        foreach (var entry in entries) if (entry.asset == asset) return entry.id;
        return null;
    }
    public T Resolve<T>(string id) where T : UnityEngine.Object
    {
        if (string.IsNullOrEmpty(id)) return null;
        foreach (var entry in entries) if (entry.id == id) return entry.asset as T;
        return null;
    }
    public BaseCharacter PlayerPrefab(CharacterData data)
    {
        foreach (var entry in entries)
            if (entry.asset is GameObject go && go.TryGetComponent<BaseCharacter>(out var c) &&
                c.characterData == data && data.characterType == CharacterType.Player) return c;
        return null;
    }
}
