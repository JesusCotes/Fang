using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable] public class SaveInt { public string key; public int value; public SaveInt(string k, int v) { key = k; value = v; } }
[Serializable] public class SaveStringList { public string key; public List<string> values = new List<string>(); }
[Serializable] public class SavePosition { public string key; public Vector3 position; }
[Serializable] public class SaveEnvelope
{
    public int format;
    public string payload;
    public string checksum;
}
[Serializable] public class SaveVitals
{
    public string characterId;
    public float health, mana;
    public List<SaveInt> items = new List<SaveInt>();
}
[Serializable] public class SaveGameData
{
    public int version = 1;
    public string scenePath;
    public Vector3 playerPosition;
    public SaveVitals player = new SaveVitals();
    public List<SaveVitals> companions = new List<SaveVitals>();
    public List<SaveInt> explorationItems = new List<SaveInt>();
    public List<string> flags = new List<string>();
    public List<SaveInt> quests = new List<SaveInt>();
    public List<SaveInt> stages = new List<SaveInt>();
    public List<SaveInt> counts = new List<SaveInt>();
    public List<SaveStringList> events = new List<SaveStringList>();
    public string trackedQuest;
    public List<string> defeatedEnemies = new List<string>();
    public List<string> latchedDoors = new List<string>();
    public List<SavePosition> boxes = new List<SavePosition>();
}
