using System;
using System.IO;
using UnityEngine;

[Serializable]
public class SaveData
{
    public int version = 1;
    public long savedAtTicks;

    public float playerX;
    public float playerY;
    public float playerZ;
    public float playerYaw;

    public float health;

    public float boatX;
    public float boatY;
    public float boatZ;
    public float boatYaw;

    public bool inBoat;
}

/// <summary>
/// Simple JSON save system that lives in Application.persistentDataPath.
/// Works on Android and in the editor.
/// </summary>
public static class SaveSystem
{
    private const string FileName = "flowing_culture_save.json";

    public static string SavePath
    {
        get { return Path.Combine(Application.persistentDataPath, FileName); }
    }

    public static bool HasSave
    {
        get { return File.Exists(SavePath); }
    }

    public static string LastSavedText
    {
        get
        {
            if (!HasSave) return "No saved voyage yet";
            try
            {
                return "Last saved: " + File.GetLastWriteTime(SavePath).ToString("MMM d, HH:mm");
            }
            catch
            {
                return "Save available";
            }
        }
    }

    public static bool Save(SaveData data)
    {
        if (data == null) return false;

        try
        {
            data.savedAtTicks = DateTime.UtcNow.Ticks;
            File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
            Debug.Log("[SaveSystem] Saved game to " + SavePath);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError("[SaveSystem] Could not save game: " + e.Message);
            return false;
        }
    }

    public static SaveData Load()
    {
        if (!HasSave) return null;

        try
        {
            string json = File.ReadAllText(SavePath);
            SaveData data = JsonUtility.FromJson<SaveData>(json);
            if (data == null) return null;
            return data;
        }
        catch (Exception e)
        {
            Debug.LogError("[SaveSystem] Could not load game: " + e.Message);
            return null;
        }
    }

    public static void Delete()
    {
        try
        {
            if (HasSave) File.Delete(SavePath);
        }
        catch (Exception e)
        {
            Debug.LogError("[SaveSystem] Could not delete save: " + e.Message);
        }
    }
}
