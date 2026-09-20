using System.Collections.Generic;
using UnityEngine;

// Persistent save system using PlayerPrefs.
// Stores Player Coins, Current Level Progression, Selected Skin, and Unlocked Skins.
public static class SaveSystem
{
    private const string KEY_COINS = "DNF_Coins";
    private const string KEY_LEVEL = "DNF_Level";
    private const string KEY_SELECTED_SKIN = "DNF_SelectedSkin";
    private const string KEY_UNLOCKED_SKINS = "DNF_UnlockedSkins";
    private const string KEY_SOUND = "DNF_SoundEnabled";

    // ─── Coins ───────────────────────────────────────────
    public static int GetCoins()
    {
        return PlayerPrefs.GetInt(KEY_COINS, 0);
    }

    public static void AddCoins(int amount)
    {
        int total = GetCoins() + amount;
        PlayerPrefs.SetInt(KEY_COINS, Mathf.Max(0, total));
        PlayerPrefs.Save();
    }

    public static bool SpendCoins(int amount)
    {
        int total = GetCoins();
        if (total >= amount)
        {
            PlayerPrefs.SetInt(KEY_COINS, total - amount);
            PlayerPrefs.Save();
            return true;
        }
        return false;
    }

    // ─── Level Progression ───────────────────────────────
    public static int GetLevel()
    {
        return PlayerPrefs.GetInt(KEY_LEVEL, 1);
    }

    public static void AdvanceLevel()
    {
        int next = GetLevel() + 1;
        PlayerPrefs.SetInt(KEY_LEVEL, next);
        PlayerPrefs.Save();
    }

    // ─── Ultra-Vibrant Colorful Skins for Player ────────
    public static readonly SkinData[] AvailableSkins = new SkinData[]
    {
        new SkinData("Neon Cyber Cyan",    new Color(0.00f, 0.95f, 1.00f), 0),   // Electric Cyan
        new SkinData("Solar Flame Red",    new Color(1.00f, 0.20f, 0.10f), 50),  // Vivid Neon Red
        new SkinData("Electric Acid Lime",  new Color(0.20f, 1.00f, 0.20f), 100), // Radiant Lime Green
        new SkinData("24K Golden Sunburst", new Color(1.00f, 0.85f, 0.05f), 200), // Glowing Gold
        new SkinData("Cyberpunk Magenta",   new Color(1.00f, 0.05f, 0.65f), 300), // Vivid Hot Pink
        new SkinData("Royal Galaxy Violet", new Color(0.65f, 0.10f, 1.00f), 500)  // Deep Electric Violet
    };

    public static int GetSelectedSkinIndex()
    {
        return PlayerPrefs.GetInt(KEY_SELECTED_SKIN, 0);
    }

    public static void SetSelectedSkinIndex(int index)
    {
        PlayerPrefs.SetInt(KEY_SELECTED_SKIN, index);
        PlayerPrefs.Save();
    }

    public static bool IsSkinUnlocked(int index)
    {
        if (index == 0) return true; // Default skin is always free
        string unlocked = PlayerPrefs.GetString(KEY_UNLOCKED_SKINS, "0");
        string[] split = unlocked.Split(',');
        foreach (string s in split)
        {
            if (int.TryParse(s, out int val) && val == index) return true;
        }
        return false;
    }

    public static void UnlockSkin(int index)
    {
        if (IsSkinUnlocked(index)) return;
        string unlocked = PlayerPrefs.GetString(KEY_UNLOCKED_SKINS, "0");
        unlocked += $",{index}";
        PlayerPrefs.SetString(KEY_UNLOCKED_SKINS, unlocked);
        PlayerPrefs.Save();
    }

    // ─── Sound Settings ──────────────────────────────────
    public static bool IsSoundEnabled()
    {
        return PlayerPrefs.GetInt(KEY_SOUND, 1) == 1;
    }

    public static void SetSoundEnabled(bool enabled)
    {
        PlayerPrefs.SetInt(KEY_SOUND, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }
}

public struct SkinData
{
    public string Name;
    public Color Color;
    public int Price;

    public SkinData(string name, Color color, int price)
    {
        Name = name;
        Color = color;
        Price = price;
    }
}
