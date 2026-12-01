using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Reads and writes save slots as JSON files in Application.persistentDataPath
/// (on Windows: %USERPROFILE%\AppData\LocalLow\&lt;company&gt;\&lt;product&gt;).
/// </summary>
public static class SaveSystem
{
    public static int SlotCount
    {
        get
        {
            GameConfig config = GameConfig.Load();
            return config != null ? config.saveSlotCount : 4;
        }
    }

    public static string PathFor(int slot) => Path.Combine(Application.persistentDataPath, $"save_slot{slot + 1}.json");

    public static bool Exists(int slot) => slot >= 0 && File.Exists(PathFor(slot));

    public static void Save(int slot, SaveData data)
    {
        if (slot < 0) return; // test sessions (game scene played directly) aren't saved
        data.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
        File.WriteAllText(PathFor(slot), JsonUtility.ToJson(data, true));
    }

    public static SaveData Load(int slot)
    {
        if (!Exists(slot)) return null;
        try
        {
            return JsonUtility.FromJson<SaveData>(File.ReadAllText(PathFor(slot)));
        }
        catch (Exception e)
        {
            Debug.LogError($"Could not read save slot {slot + 1}: {e.Message}");
            return null;
        }
    }

    public static void Delete(int slot)
    {
        if (Exists(slot)) File.Delete(PathFor(slot));
    }
}
