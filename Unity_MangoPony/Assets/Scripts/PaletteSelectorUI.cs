using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PaletteSelectorUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_Dropdown paletteDropdown;
    [SerializeField] private Transform colorsGridContainer;
    [SerializeField] private Button paletteColorButtonPrefab;
    [SerializeField] private Button openEditorButton;

    [Header("Context (Auto-rempli par le générateur)")]
    [SerializeField, HideInInspector] private ColorPaletteData defaultPalette;
    [SerializeField, HideInInspector] private Transform swatchContainer;

    private OptionButton activeSwatch;
    private CustomPaletteEditorPanel editorPanel;
    private readonly List<PaletteColorEntry> spawnedPaletteButtons = new List<PaletteColorEntry>();
    private int activePaletteColorIndex = -1;

    private struct PaletteColorEntry
    {
        public Color color;
        public int index;
        public Image outline;
    }

    public OptionButton ActiveSwatch => activeSwatch;

    private struct DropdownEntry
    {
        public string label;
        public List<Color> colors;
    }

    private readonly List<DropdownEntry> entries = new List<DropdownEntry>();

    public void Bind(Transform swatchParent, ColorPaletteData elementDefaultPalette)
    {
        swatchContainer = swatchParent;
        defaultPalette = elementDefaultPalette;
    }

    private void Awake()
    {
        ColorPaletteSaveManager.EnsureExists();
    }

    private void OnEnable()
    {
        if (paletteDropdown != null)
            paletteDropdown.onValueChanged.AddListener(OnDropdownChanged);

        if (openEditorButton != null)
            openEditorButton.onClick.AddListener(OnOpenEditorClicked);

        if (ColorPaletteSaveManager.Instance != null)
            ColorPaletteSaveManager.Instance.OnPalettesChanged += RefreshDropdownAndGrid;

        SelectDefaultColors();
    }

    private void OnDisable()
    {
        if (paletteDropdown != null)
            paletteDropdown.onValueChanged.RemoveListener(OnDropdownChanged);

        if (openEditorButton != null)
            openEditorButton.onClick.RemoveListener(OnOpenEditorClicked);

        if (ColorPaletteSaveManager.Instance != null)
            ColorPaletteSaveManager.Instance.OnPalettesChanged -= RefreshDropdownAndGrid;
    }

    public void SelectFirstSwatch()
    {
        Transform root = swatchContainer != null ? swatchContainer : transform.parent;
        if (root == null) return;

        foreach (var option in root.GetComponentsInChildren<OptionButton>(false))
        {
            if (option.Kind == OptionButton.OptionKind.Swatch)
            {
                SelectSwatch(option);
                return;
            }
        }
    }

    public void SelectDefaultColors()
    {
        SelectFirstSwatch();
        RefreshDropdownAndGrid();
    }

    public void SelectSwatch(OptionButton swatch)
    {
        if (swatch == null || swatch.Kind != OptionButton.OptionKind.Swatch)
            return;

        if (activeSwatch != null && activeSwatch != swatch)
            activeSwatch.SetSwatchSelected(false);

        activeSwatch = swatch;
        activeSwatch.SetSwatchSelected(true);
        activePaletteColorIndex = FindClosestPaletteColor(activeSwatch.CurrentColor);
        RefreshPaletteOutlines();
    }

    public void RefreshPaletteSelectionForSwatch(OptionButton swatch)
    {
        if (swatch == null || activeSwatch != swatch)
            return;

        activePaletteColorIndex = FindClosestPaletteColor(swatch.CurrentColor);
        RefreshPaletteOutlines();
    }

    public void RefreshDropdownAndGrid()
    {
        if (paletteDropdown == null) return;

        string previousLabel = (paletteDropdown.value >= 0 && paletteDropdown.value < entries.Count)
            ? entries[paletteDropdown.value].label
            : null;

        entries.Clear();
        var addedPresets = new HashSet<ColorPaletteData>();

        // 1. Palette par défaut de l'élément en premier
        if (defaultPalette != null)
        {
            entries.Add(new DropdownEntry
            {
                label = defaultPalette.paletteName,
                colors = new List<Color>(defaultPalette.colors)
            });
            addedPresets.Add(defaultPalette);
        }

        // 2. Toutes les autres palettes prédéfinies
        var manager = ColorPaletteSaveManager.EnsureExists();
        foreach (var preset in manager.presetPalettes)
        {
            if (preset == null || addedPresets.Contains(preset)) continue;
            entries.Add(new DropdownEntry
            {
                label = preset.paletteName,
                colors = new List<Color>(preset.colors)
            });
            addedPresets.Add(preset);
        }

        // 3. Toutes les palettes personnalisées du joueur
        foreach (var custom in manager.CustomPalettes)
        {
            entries.Add(new DropdownEntry
            {
                label = $"★ {custom.paletteName}",
                colors = custom.GetUnityColors()
            });
        }

        paletteDropdown.ClearOptions();
        List<string> optionNames = new List<string>(entries.Count);
        int restoredIndex = 0;

        for (int i = 0; i < entries.Count; i++)
        {
            optionNames.Add(entries[i].label);
            if (previousLabel != null && entries[i].label == previousLabel)
                restoredIndex = i;
        }

        paletteDropdown.AddOptions(optionNames);
        paletteDropdown.SetValueWithoutNotify(restoredIndex);
        paletteDropdown.RefreshShownValue();

        PopulateColorGrid(restoredIndex);
    }

    private void OnDropdownChanged(int index)
    {
        PopulateColorGrid(index);
    }

    private void PopulateColorGrid(int entryIndex)
    {
        if (colorsGridContainer == null || paletteColorButtonPrefab == null) return;

        spawnedPaletteButtons.Clear();
        for (int i = colorsGridContainer.childCount - 1; i >= 0; i--)
            Destroy(colorsGridContainer.GetChild(i).gameObject);

        if (entryIndex < 0 || entryIndex >= entries.Count)
        {
            activePaletteColorIndex = -1;
            return;
        }

        List<Color> colors = entries[entryIndex].colors;
        for (int i = 0; i < colors.Count; i++)
        {
            Color c = colors[i];
            Button btn = Instantiate(paletteColorButtonPrefab, colorsGridContainer);
            btn.gameObject.SetActive(true);
            btn.transition = Selectable.Transition.None;
            var buttonAnimator = btn.GetComponent<ButtonAnimator>();
            if (buttonAnimator != null)
                buttonAnimator.SetColorAnimationTarget(btn.targetGraphic);

            if (btn.TryGetComponent<OptionButton>(out var strayOption))
                Destroy(strayOption);

            Image img = FindSwatchGraphic(btn);
            if (img != null) img.color = c;

            Image outline = FindOutlineGraphic(btn);
            spawnedPaletteButtons.Add(new PaletteColorEntry
            {
                color = c,
                index = i,
                outline = outline,
            });
            if (outline != null)
            {
                outline.color = Color.white;
                outline.enabled = false;
            }

            Color capturedColor = c;
            int capturedIndex = i;
            btn.onClick.AddListener(() => ApplyPaletteColor(capturedColor, capturedIndex));
        }

        activePaletteColorIndex = activeSwatch != null
            ? FindClosestPaletteColor(activeSwatch.CurrentColor)
            : -1;
        RefreshPaletteOutlines();
    }

    private static Image FindOutlineGraphic(Button btn)
    {
        foreach (Image candidate in btn.GetComponentsInChildren<Image>(true))
        {
            if (candidate.gameObject.name.Equals("Outline", System.StringComparison.OrdinalIgnoreCase))
                return candidate;
        }
        return null;
    }

    private void RefreshPaletteOutlines()
    {
        foreach (var entry in spawnedPaletteButtons)
        {
            if (entry.outline == null) continue;
            entry.outline.color = Color.white;
            entry.outline.enabled = entry.index == activePaletteColorIndex;
        }
    }

    private int FindClosestPaletteColor(Color color)
    {
        int closestIndex = -1;
        float closestDistance = float.PositiveInfinity;

        foreach (var entry in spawnedPaletteButtons)
        {
            float redDifference = entry.color.r - color.r;
            float greenDifference = entry.color.g - color.g;
            float blueDifference = entry.color.b - color.b;
            float alphaDifference = entry.color.a - color.a;
            float distance = redDifference * redDifference +
                             greenDifference * greenDifference +
                             blueDifference * blueDifference +
                             alphaDifference * alphaDifference;

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestIndex = entry.index;
            }
        }
        return closestIndex;
    }
    public static Image FindSwatchGraphic(Button btn)
    {
        // 1. Cherche un enfant nommé "Color" ou "Preview"
        foreach (Image candidate in btn.GetComponentsInChildren<Image>(true))
        {
            if (candidate.gameObject != btn.gameObject &&
                (candidate.gameObject.name.Equals("Color", System.StringComparison.OrdinalIgnoreCase) ||
                 candidate.gameObject.name.Equals("Preview", System.StringComparison.OrdinalIgnoreCase)))
            {
                return candidate;
            }
        }

        // 2. Sinon prend la première Image enfant distincte de l'arrière-plan/contour
        foreach (Image candidate in btn.GetComponentsInChildren<Image>(true))
        {
            if (candidate.gameObject != btn.gameObject &&
                !candidate.gameObject.name.Equals("Outline", System.StringComparison.OrdinalIgnoreCase))
            {
                return candidate;
            }
        }

        // 3. Fallback : l'image racine (penser à passer Button.Transition sur None dans ce cas)
        return btn.GetComponent<Image>();
    }

    public void ApplyColorFromEditor(Color color)
    {
        ApplyPaletteColor(color);
    }

    private void ApplyPaletteColor(Color color, int selectedIndex = -1)
    {
        if (activeSwatch == null)
            SelectFirstSwatch();

        activePaletteColorIndex = selectedIndex >= 0
            ? selectedIndex
            : FindClosestPaletteColor(color);

        if (activeSwatch != null)
        {
            activeSwatch.ApplyColor(color);
            activeSwatch.SetSwatchSelected(true);
        }

        RefreshPaletteOutlines();
    }

    private void OnOpenEditorClicked()
    {
        Color initialColor = activeSwatch != null ? activeSwatch.CurrentColor : Color.white;
        var menu = GetComponentInParent<CategoryMenu>(true) ?? FindAnyObjectByType<CategoryMenu>(FindObjectsInactive.Include);

        if (menu != null && menu.CustomPaletteEditorPanel != null && menu.CustomPaletteEditorPanel.gameObject.scene.IsValid())
        {
            menu.OpenPaletteEditor(this, initialColor);
            return;
        }

        if (editorPanel == null)
            editorPanel = FindAnyObjectByType<CustomPaletteEditorPanel>(FindObjectsInactive.Include);

        if (editorPanel != null)
            editorPanel.Open(this, initialColor);
        else
            Debug.LogWarning("[PaletteSelectorUI] Aucun CustomPaletteEditorPanel trouvé dans la scène !");
    }
}