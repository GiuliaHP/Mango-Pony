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
    private CategoryMenu ownerMenu;
    private string activePaletteId;
    private int selectedColorIndex = -1;
    private Color pickedColor = Color.white;
    private bool hasPendingSave;
    private RectTransform selfRect;
    private readonly List<Image> slotPreviewImages = new List<Image>();
    private readonly List<Image> slotOutlineImages = new List<Image>();
    private readonly List<Image> slotBackgroundImages = new List<Image>();
    private readonly List<Color> slotDefaultBackgroundColors = new List<Color>();

    private void Awake()
    {
        selfRect = GetComponent<RectTransform>();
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

        FlushPendingSave();
    }

    public Vector2 PrepareForOpen(CategoryMenu menu, PaletteSelectorUI caller, Color initialColor)
    {
        ownerMenu = menu;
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
        return MeasureSize();
    }

    public void Open(PaletteSelectorUI caller, Color initialColor)
    {
        if (ownerMenu == null)
            ownerMenu = GetComponentInParent<CategoryMenu>(true) ?? FindAnyObjectByType<CategoryMenu>(FindObjectsInactive.Include);

        if (ownerMenu != null && ownerMenu.CustomPaletteEditorPanel == this)
        {
            ownerMenu.OpenPaletteEditor(caller, initialColor);
            return;
        }

        PrepareForOpen(null, caller, initialColor);
    }

    public void Close()
    {
        FlushPendingSave();

        if (ownerMenu != null && ownerMenu.CustomPaletteEditorPanel == this)
        {
            ownerMenu.ClosePaletteEditor();
            return;
        }

        gameObject.SetActive(false);
        NotifyClosed();
    }

    public void NotifyClosed()
    {
        if (callerSelector != null)
            callerSelector.RefreshDropdownAndGrid();
    }

    public Vector2 MeasureSize()
    {
        if (selfRect == null)
            selfRect = GetComponent<RectTransform>();
        if (selfRect == null) return Vector2.zero;

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(selfRect);
        return new Vector2(selfRect.rect.width, selfRect.rect.height);
    }

    public void FlushPendingSave()
    {
        if (!hasPendingSave) return;
        hasPendingSave = false;
        if (ColorPaletteSaveManager.Instance != null)
            ColorPaletteSaveManager.Instance.SavePalettes();
    }

    private void OnWheelColorChanged(Color color)
    {
        pickedColor = color;
        if (currentColorPreview != null)
            currentColorPreview.color = color;

        if (callerSelector != null)
            callerSelector.ApplyColorFromEditor(color);

        if (!string.IsNullOrEmpty(activePaletteId) && selectedColorIndex >= 0)
        {
            ColorPaletteSaveManager.Instance.UpdateColorInPalette(activePaletteId, selectedColorIndex, color, save: false);
            hasPendingSave = true;

            if (selectedColorIndex < slotPreviewImages.Count && slotPreviewImages[selectedColorIndex] != null)
                slotPreviewImages[selectedColorIndex].color = color;
        }
    }

    private void OnPaletteDropdownChanged(int index)
    {
        FlushPendingSave();
        var list = ColorPaletteSaveManager.Instance.CustomPalettes;
        if (index < 0 || index >= list.Count) return;

        activePaletteId = list[index].id;
        selectedColorIndex = -1;
        RefreshUI();
    }

    private void OnNameEndEdit(string newName)
    {
        if (string.IsNullOrEmpty(activePaletteId)) return;
        FlushPendingSave();
        ColorPaletteSaveManager.Instance.RenamePalette(activePaletteId, newName);
        RefreshDropdown();
    }

    private void OnNewPaletteClicked()
    {
        FlushPendingSave();
        var created = ColorPaletteSaveManager.Instance.CreatePalette($"Custom {ColorPaletteSaveManager.Instance.CustomPalettes.Count + 1}");
        activePaletteId = created.id;
        selectedColorIndex = -1;
        RefreshUI();
    }

    private void OnDeletePaletteClicked()
    {
        if (string.IsNullOrEmpty(activePaletteId)) return;
        hasPendingSave = false;
        ColorPaletteSaveManager.Instance.DeletePalette(activePaletteId);

        var list = ColorPaletteSaveManager.Instance.CustomPalettes;
        activePaletteId = list.Count > 0 ? list[0].id : null;
        selectedColorIndex = -1;
        RefreshUI();
    }

    private void OnAddColorClicked()
    {
        FlushPendingSave();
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

        hasPendingSave = false;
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

        slotPreviewImages.Clear();
        slotOutlineImages.Clear();
        slotBackgroundImages.Clear();
        slotDefaultBackgroundColors.Clear();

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
            slotBtn.gameObject.SetActive(true);
            slotBtn.transition = Selectable.Transition.None;
            var buttonAnimator = slotBtn.GetComponent<ButtonAnimator>();
            if (buttonAnimator != null)
                buttonAnimator.SetColorAnimationTarget(slotBtn.targetGraphic);

            if (slotBtn.TryGetComponent<OptionButton>(out var strayOption))
                Destroy(strayOption);

            Image previewImg = PaletteSelectorUI.FindSwatchGraphic(slotBtn);
            if (previewImg != null) previewImg.color = col;
            slotPreviewImages.Add(previewImg);

            Image outlineImg = FindOutlineGraphic(slotBtn);
            if (outlineImg != null)
            {
                outlineImg.color = Color.white;
                outlineImg.enabled = false;
            }
            slotOutlineImages.Add(outlineImg);

            Image bgImg = slotBtn.GetComponent<Image>();
            slotBackgroundImages.Add(bgImg);
            slotDefaultBackgroundColors.Add(bgImg != null ? bgImg.color : Color.clear);

            slotBtn.onClick.AddListener(() =>
            {
                FlushPendingSave();
                selectedColorIndex = index;
                RefreshSlotHighlights();

                var currentPalette = ColorPaletteSaveManager.Instance.GetPaletteById(activePaletteId);
                List<Color> latestColors = currentPalette != null ? currentPalette.GetUnityColors() : colors;
                Color currentCol = index < latestColors.Count ? latestColors[index] : col;

                pickedColor = currentCol;
                if (colorWheel != null) colorWheel.SetColor(currentCol);
                if (currentColorPreview != null) currentColorPreview.color = currentCol;
                if (callerSelector != null) callerSelector.ApplyColorFromEditor(currentCol);
            });
        }

        RefreshSlotHighlights();
        if (ownerMenu != null)
            ownerMenu.SyncPaletteEditorSize();
    }

    private static Image FindOutlineGraphic(Button button)
    {
        foreach (Image candidate in button.GetComponentsInChildren<Image>(true))
        {
            if (candidate.gameObject.name.Equals("Outline", System.StringComparison.OrdinalIgnoreCase))
                return candidate;
        }
        return null;
    }

    private void RefreshSlotHighlights()
    {
        for (int i = 0; i < slotOutlineImages.Count; i++)
        {
            Image outline = slotOutlineImages[i];
            if (outline != null)
            {
                outline.color = Color.white;
                outline.enabled = i == selectedColorIndex;
                continue;
            }

            Image bg = slotBackgroundImages[i];
            if (bg == null) continue;

            bg.color = (i == selectedColorIndex)
                ? new Color(1f, 0.82f, 0.32f, 0.65f)
                : slotDefaultBackgroundColors[i];
        }
    }
}