using System;
using System.Collections.Generic;
using UnityEngine;

public class ColorPaletteSaveManager : MonoBehaviour
{
    private const string SaveKey = "MangoPony_CustomColorPalettes_v1";

    public static ColorPaletteSaveManager Instance { get; private set; }

    [Serializable]
    public class CustomPalette
    {
        public string id;
        public string paletteName;
        public List<string> hexColors = new List<string>();

        public List<Color> GetUnityColors()
        {
            List<Color> result = new List<Color>(hexColors.Count);
            foreach (string hex in hexColors)
            {
                if (ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out Color c))
                    result.Add(c);
                else
                    result.Add(Color.white);
            }
            return result;
        }
    }

    [Serializable]
    private class SaveWrapper
    {
        public List<CustomPalette> palettes = new List<CustomPalette>();
    }

    [Header("Preset Palettes (Toutes celles disponibles dans le jeu)")]
    public List<ColorPaletteData> presetPalettes = new List<ColorPaletteData>();

    private List<CustomPalette> customPalettes = new List<CustomPalette>();
    public IReadOnlyList<CustomPalette> CustomPalettes => customPalettes;

    public event Action OnPalettesChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        LoadPalettes();
    }

    public static ColorPaletteSaveManager EnsureExists()
    {
        if (Instance != null) return Instance;
        var found = FindAnyObjectByType<ColorPaletteSaveManager>();
        if (found != null)
        {
            Instance = found;
            return Instance;
        }
        var go = new GameObject("ColorPaletteSaveManager");
        Instance = go.AddComponent<ColorPaletteSaveManager>();
        return Instance;
    }

    public void LoadPalettes()
    {
        customPalettes.Clear();
        if (!PlayerPrefs.HasKey(SaveKey)) return;

        string json = PlayerPrefs.GetString(SaveKey, string.Empty);
        if (string.IsNullOrEmpty(json)) return;

        try
        {
            SaveWrapper wrapper = JsonUtility.FromJson<SaveWrapper>(json);
            if (wrapper != null && wrapper.palettes != null)
                customPalettes = wrapper.palettes;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[ColorPaletteSaveManager] Échec du chargement JSON : {e.Message}");
        }
    }

    public void SavePalettes()
    {
        SaveWrapper wrapper = new SaveWrapper { palettes = customPalettes };
        string json = JsonUtility.ToJson(wrapper);
        PlayerPrefs.SetString(SaveKey, json);
        PlayerPrefs.Save(); // Flush immédiat (indispensable pour IndexedDB sur WebGL)
        OnPalettesChanged?.Invoke();
    }

    public CustomPalette CreatePalette(string name)
    {
        var palette = new CustomPalette
        {
            id = Guid.NewGuid().ToString("N"),
            paletteName = string.IsNullOrWhiteSpace(name) ? $"Custom {customPalettes.Count + 1}" : name.Trim(),
            hexColors = new List<string>()
        };
        customPalettes.Add(palette);
        SavePalettes();
        return palette;
    }

    public void RenamePalette(string id, string newName)
    {
        var p = GetPaletteById(id);
        if (p == null || string.IsNullOrWhiteSpace(newName)) return;
        p.paletteName = newName.Trim();
        SavePalettes();
    }

    public void DeletePalette(string id)
    {
        int removed = customPalettes.RemoveAll(p => p.id == id);
        if (removed > 0) SavePalettes();
    }

    public void AddColorToPalette(string id, Color color)
    {
        var p = GetPaletteById(id);
        if (p == null) return;
        p.hexColors.Add("#" + ColorUtility.ToHtmlStringRGBA(color));
        SavePalettes();
    }

    public void UpdateColorInPalette(string id, int colorIndex, Color color, bool save = true)
    {
        var p = GetPaletteById(id);
        if (p == null || colorIndex < 0 || colorIndex >= p.hexColors.Count) return;
        p.hexColors[colorIndex] = "#" + ColorUtility.ToHtmlStringRGBA(color);
        if (save)
            SavePalettes();
    }

    public void RemoveColorFromPalette(string id, int colorIndex)
    {
        var p = GetPaletteById(id);
        if (p == null || colorIndex < 0 || colorIndex >= p.hexColors.Count) return;
        p.hexColors.RemoveAt(colorIndex);
        SavePalettes();
    }

    public CustomPalette GetPaletteById(string id)
    {
        return customPalettes.Find(p => p.id == id);
    }
}