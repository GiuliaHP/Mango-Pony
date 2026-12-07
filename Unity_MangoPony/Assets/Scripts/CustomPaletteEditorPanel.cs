using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CustomPaletteEditorPanel : MonoBehaviour
{
    [Header("Color Wheel")]
    [SerializeField] private ColorWheel colorWheel;
    [SerializeField] private Image currentColorPreview;

    [Header("Palette Selection & Management")]
    [SerializeField] private TMP_Dropdown customPalettesDropdown;
    [SerializeField] private TMP_InputField paletteNameInput;
    [SerializeField] private Button newPaletteButton;
    [SerializeField] private Button deletePaletteButton;

    [Header("Palette Colors Grid")]
    [SerializeField] private Transform paletteColorsGrid;
    [SerializeField] private Button colorSlotButtonPrefab;
    [SerializeField] private Button addColorButton;
    [SerializeField] private Button removeSelectedColorButton;

    [Header("Close")]
    [SerializeField] private Button closeButton;

    private PaletteSelectorUI callerSelector;
    private string activePaletteId;
    private int selectedColorIndex = -1;
    private Color pickedColor = Color.white;

    private void Awake()
    {
        ColorPaletteSaveManager.EnsureExists();
    }

    private void OnEnable()
    {
        if (colorWheel != null)
            colorWheel.onColorChanged.AddListener(OnWheelColorChanged);

        if (customPalettesDropdown != null)
            customPalettesDropdown.onValueChanged.AddListener(OnPaletteDropdownChanged);

        if (paletteNameInput != null)
            paletteNameInput.onEndEdit.AddListener(OnNameEndEdit);

        if (newPaletteButton != null)
            newPaletteButton.onClick.AddListener(OnNewPaletteClicked);

        if (deletePaletteButton != null)
            deletePaletteButton.onClick.AddListener(OnDeletePaletteClicked);

        if (addColorButton != null)
            addColorButton.onClick.AddListener(OnAddColorClicked);

        if (removeSelectedColorButton != null)
            removeSelectedColorButton.onClick.AddListener(OnRemoveSelectedColorClicked);

        if (closeButton != null)
            closeButton.onClick.AddListener(Close);
    }

    private void OnDisable()
    {
        if (colorWheel != null)
            colorWheel.onColorChanged.RemoveListener(OnWheelColorChanged);

        if (customPalettesDropdown != null)
            customPalettesDropdown.onValueChanged.RemoveListener(OnPaletteDropdownChanged);

        if (paletteNameInput != null)
            paletteNameInput.onEndEdit.RemoveListener(OnNameEndEdit);

        if (newPaletteButton != null)
            newPaletteButton.onClick.RemoveListener(OnNewPaletteClicked);

        if (deletePaletteButton != null)
            deletePaletteButton.onClick.RemoveListener(OnDeletePaletteClicked);

        if (addColorButton != null)
            addColorButton.onClick.RemoveListener(OnAddColorClicked);

        if (removeSelectedColorButton != null)
            removeSelectedColorButton.onClick.RemoveListener(OnRemoveSelectedColorClicked);

        if (closeButton != null)
            closeButton.onClick.RemoveListener(Close);
    }

    public void Open(PaletteSelectorUI caller, Color initialColor)
    {
        callerSelector = caller;
        pickedColor = initialColor;
        selectedColorIndex = -1;
        gameObject.SetActive(true);

        var manager = ColorPaletteSaveManager.EnsureExists();
        if (manager.CustomPalettes.Count == 0)
        {
            var created = manager.CreatePalette("My Palette");
            activePaletteId = created.id;
        }
        else if (string.IsNullOrEmpty(activePaletteId) || manager.GetPaletteById(activePaletteId) == null)
        {
            activePaletteId = manager.CustomPalettes[0].id;
        }

        if (colorWheel != null)
            colorWheel.SetColor(pickedColor);

        if (currentColorPreview != null)
            currentColorPreview.color = pickedColor;

        RefreshUI();
    }

    public void Close()
    {
        gameObject.SetActive(false);
        if (callerSelector != null)
            callerSelector.RefreshDropdownAndGrid();
    }

    private void OnWheelColorChanged(Color color)
    {
        pickedColor = color;
        if (currentColorPreview != null)
            currentColorPreview.color = color;

        if (!string.IsNullOrEmpty(activePaletteId) && selectedColorIndex >= 0)
        {
            ColorPaletteSaveManager.Instance.UpdateColorInPalette(activePaletteId, selectedColorIndex, color);
            RefreshColorsGrid();
        }
    }

    private void OnPaletteDropdownChanged(int index)
    {
        var list = ColorPaletteSaveManager.Instance.CustomPalettes;
        if (index < 0 || index >= list.Count) return;

        activePaletteId = list[index].id;
        selectedColorIndex = -1;
        RefreshUI();
    }

    private void OnNameEndEdit(string newName)
    {
        if (string.IsNullOrEmpty(activePaletteId)) return;
        ColorPaletteSaveManager.Instance.RenamePalette(activePaletteId, newName);
        RefreshDropdown();
    }

    private void OnNewPaletteClicked()
    {
        var created = ColorPaletteSaveManager.Instance.CreatePalette($"Custom {ColorPaletteSaveManager.Instance.CustomPalettes.Count + 1}");
        activePaletteId = created.id;
        selectedColorIndex = -1;
        RefreshUI();
    }

    private void OnDeletePaletteClicked()
    {
        if (string.IsNullOrEmpty(activePaletteId)) return;
        ColorPaletteSaveManager.Instance.DeletePalette(activePaletteId);

        var list = ColorPaletteSaveManager.Instance.CustomPalettes;
        activePaletteId = list.Count > 0 ? list[0].id : null;
        selectedColorIndex = -1;
        RefreshUI();
    }

    private void OnAddColorClicked()
    {
        var manager = ColorPaletteSaveManager.Instance;
        if (string.IsNullOrEmpty(activePaletteId))
        {
            var created = manager.CreatePalette("My Palette");
            activePaletteId = created.id;
        }

        manager.AddColorToPalette(activePaletteId, pickedColor);
        var palette = manager.GetPaletteById(activePaletteId);
        selectedColorIndex = palette != null ? palette.hexColors.Count - 1 : -1;
        RefreshUI();
    }

    private void OnRemoveSelectedColorClicked()
    {
        if (string.IsNullOrEmpty(activePaletteId) || selectedColorIndex < 0) return;

        ColorPaletteSaveManager.Instance.RemoveColorFromPalette(activePaletteId, selectedColorIndex);
        selectedColorIndex = -1;
        RefreshColorsGrid();
    }

    private void RefreshUI()
    {
        RefreshDropdown();

        var palette = ColorPaletteSaveManager.Instance.GetPaletteById(activePaletteId);
        if (paletteNameInput != null)
            paletteNameInput.SetTextWithoutNotify(palette != null ? palette.paletteName : string.Empty);

        RefreshColorsGrid();
    }

    private void RefreshDropdown()
    {
        if (customPalettesDropdown == null) return;

        var list = ColorPaletteSaveManager.Instance.CustomPalettes;
        customPalettesDropdown.ClearOptions();

        List<string> names = new List<string>(list.Count);
        int activeIndex = 0;

        for (int i = 0; i < list.Count; i++)
        {
            names.Add(list[i].paletteName);
            if (list[i].id == activePaletteId)
                activeIndex = i;
        }

        customPalettesDropdown.AddOptions(names);
        customPalettesDropdown.SetValueWithoutNotify(activeIndex);
        customPalettesDropdown.RefreshShownValue();
    }

    private void RefreshColorsGrid()
    {
        if (paletteColorsGrid == null || colorSlotButtonPrefab == null) return;

        for (int i = paletteColorsGrid.childCount - 1; i >= 0; i--)
            Destroy(paletteColorsGrid.GetChild(i).gameObject);

        var palette = ColorPaletteSaveManager.Instance.GetPaletteById(activePaletteId);
        if (palette == null) return;

        List<Color> colors = palette.GetUnityColors();
        for (int i = 0; i < colors.Count; i++)
        {
            int index = i;
            Color col = colors[i];
            Button slotBtn = Instantiate(colorSlotButtonPrefab, paletteColorsGrid);

            Image img = slotBtn.GetComponentInChildren<Image>();
            if (img != null) img.color = col;

            slotBtn.onClick.AddListener(() =>
            {
                selectedColorIndex = index;
                pickedColor = col;
                if (colorWheel != null) colorWheel.SetColor(col);
                if (currentColorPreview != null) currentColorPreview.color = col;
            });
        }
    }
}