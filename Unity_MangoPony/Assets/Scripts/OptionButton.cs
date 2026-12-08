using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class OptionButton : MonoBehaviour
{
    public enum OptionKind
    {
        Shape,
        Pattern,
        Swatch
    }

    [FormerlySerializedAs("optionType")] [SerializeField, HideInInspector] private OptionKind kind;
    [SerializeField, HideInInspector] private string cameraId;

    [FormerlySerializedAs("slotType")] [SerializeField, HideInInspector] private PonyCustomizer.Slot slot;
    [FormerlySerializedAs("meshPrefab")] [SerializeField, HideInInspector] private GameObject prefab;
    [SerializeField, HideInInspector] private bool hasLinkedShape;
    [SerializeField, HideInInspector] private PonyCustomizer.Slot linkedSlot;
    [SerializeField, HideInInspector] private GameObject linkedPrefab;

    [FormerlySerializedAs("targetZone")] [SerializeField, HideInInspector] private PonyCustomizer.Zone zone;
    [FormerlySerializedAs("isLegsPattern")] [SerializeField, HideInInspector] private bool isLegs;
    [FormerlySerializedAs("patternTexture")] [SerializeField, HideInInspector] private Texture texture;

    [Header("Swatch")]
    [FormerlySerializedAs("swatchPreviewImage")] [SerializeField] private Image swatchImage;
    [FormerlySerializedAs("shaderColorProperty")] [SerializeField, HideInInspector] private string colorProperty = "_BaseColor";
    [SerializeField, HideInInspector] private Color defaultColor = Color.white;
    [SerializeField, HideInInspector] private PaletteSelectorUI paletteSelector;

    private Color currentColor;
    private Color defaultBackgroundColor;
    private Image backgroundImage;
    private Button button;
    private PonyCustomizer customizer;
    private CameraRig cameraRig;
    private LegSelector legSelector;
    private Image outlineImage;
    private bool isSwatchSelected;

    public OptionKind Kind => kind;
    public Color CurrentColor => currentColor;
    public string ColorProperty => colorProperty;

    private void Awake()
    {
        button = GetComponent<Button>();
        backgroundImage = GetComponent<Image>();
        if (backgroundImage != null)
            defaultBackgroundColor = backgroundImage.color;
        customizer = FindAnyObjectByType<PonyCustomizer>();
        cameraRig = FindAnyObjectByType<CameraRig>();

        if (kind == OptionKind.Swatch)
        {
            ResolveSwatchImage();
            ResolveOutlineImage();
            SetSwatchSelected(false);
            currentColor = defaultColor;
            RefreshSwatch();
        }

        if (isLegs)
        {
            legSelector = GetComponentInParent<LegSelector>(true);
            if (legSelector == null)
                legSelector = FindAnyObjectByType<LegSelector>(FindObjectsInactive.Include);
        }
    }

    private void Start()
    {
        if (kind != OptionKind.Swatch) return;

        button.transition = Selectable.Transition.None;
        var buttonAnimator = GetComponent<ButtonAnimator>();
        if (buttonAnimator != null)
            buttonAnimator.SetColorAnimationTarget(button.targetGraphic);
        SetSwatchSelected(isSwatchSelected);

        if (customizer != null)
        {
            PonyCustomizer.Zone targetZone = (isLegs && legSelector != null)
                ? legSelector.GetActiveZones()[0]
                : zone;
            if (customizer.TryGetColor(targetZone, colorProperty, out Color existing))
            {
                currentColor = existing;
                RefreshSwatch();
                paletteSelector?.RefreshPaletteSelectionForSwatch(this);
                return;
            }
        }

        RefreshSwatch();
        ApplyColorToPony();
        paletteSelector?.RefreshPaletteSelectionForSwatch(this);
    }

    private void ResolveSwatchImage()
    {
        if (swatchImage != null) return;

        // Cherche d'abord un enfant nommé "Color" ou "Preview"
        foreach (Image img in GetComponentsInChildren<Image>(true))
        {
            if (img.gameObject != gameObject &&
                (img.gameObject.name.Equals("Color", System.StringComparison.OrdinalIgnoreCase) ||
                 img.gameObject.name.Equals("Preview", System.StringComparison.OrdinalIgnoreCase)))
            {
                swatchImage = img;
                return;
            }
        }

        // Sinon prend la première Image enfant distincte de l'arrière-plan du bouton
        foreach (Image img in GetComponentsInChildren<Image>(true))
        {
            if (img.gameObject != gameObject && !img.gameObject.name.Equals("Outline", System.StringComparison.OrdinalIgnoreCase))
            {
                swatchImage = img;
                return;
            }
        }

        swatchImage = GetComponent<Image>();
    }

    private void ResolveOutlineImage()
    {
        if (outlineImage != null) return;

        foreach (Image img in GetComponentsInChildren<Image>(true))
        {
            if (img.gameObject.name.Equals("Outline", System.StringComparison.OrdinalIgnoreCase))
            {
                outlineImage = img;
                return;
            }
        }
    }

    private void OnEnable()
    {
        if (button != null)
            button.onClick.AddListener(OnClick);
    }

    private void OnDisable()
    {
        if (button != null)
            button.onClick.RemoveListener(OnClick);
    }

    private void OnClick()
    {
        switch (kind)
        {
            case OptionKind.Shape:
                if (customizer != null)
                {
                    customizer.SetMesh(slot, prefab);
                    if (hasLinkedShape)
                        customizer.SetMesh(linkedSlot, linkedPrefab);
                }
                break;

            case OptionKind.Pattern:
                if (customizer != null)
                {
                    if (isLegs && legSelector != null)
                        customizer.SetPattern(legSelector.GetActiveZones(), texture);
                    else
                        customizer.SetPattern(zone, texture);
                }
                break;

            case OptionKind.Swatch:
                if (paletteSelector != null)
                    paletteSelector.SelectSwatch(this);
                break;
        }

        if (cameraRig != null)
            cameraRig.Focus(cameraId);
    }

    #region Swatch

    public void ApplyColor(Color color)
    {
        if (kind != OptionKind.Swatch) return;

        currentColor = color;
        RefreshSwatch();
        ApplyColorToPony();
    }

    public void SetColorSilently(Color color)
    {
        if (kind != OptionKind.Swatch) return;

        currentColor = color;
        RefreshSwatch();
    }

    private void RefreshSwatch()
    {
        if (swatchImage != null)
            swatchImage.color = currentColor;
    }

    private void ApplyColorToPony()
    {
        if (customizer == null) return;

        if (isLegs && legSelector != null)
            customizer.SetColor(legSelector.GetActiveZones(), currentColor, colorProperty);
        else
            customizer.SetColor(zone, currentColor, colorProperty);
    }

    public void SetPaletteSelector(PaletteSelectorUI selector)
    {
        paletteSelector = selector;
    }

    public void SetSwatchSelected(bool selected)
    {
        isSwatchSelected = selected;
        ResolveOutlineImage();
        if (outlineImage != null)
        {
            outlineImage.color = Color.white;
            outlineImage.enabled = selected;
            return;
        }

        if (backgroundImage == null)
            backgroundImage = GetComponent<Image>();
        if (backgroundImage == null) return;

        backgroundImage.color = selected
            ? new Color(1f, 0.82f, 0.32f, 0.65f)
            : defaultBackgroundColor;
    }

    #endregion

    #region Setup (called by CategoryMenuEditor)

    public void SetupShape(PonyCustomizer.Slot shapeSlot, CategoryData.ShapeOption option, string camera)
    {
        kind = OptionKind.Shape;
        slot = shapeSlot;
        prefab = option.prefab;
        cameraId = camera;
    }

    public void SetLinkedShape(PonyCustomizer.Slot shapeSlot, CategoryData.ShapeOption option)
    {
        hasLinkedShape = true;
        linkedSlot = shapeSlot;
        linkedPrefab = option.prefab;
    }

    public void SetupPattern(PonyCustomizer.Zone patternZone, CategoryData.PatternOption option, bool legs, string camera)
    {
        kind = OptionKind.Pattern;
        zone = patternZone;
        texture = option.texture;
        isLegs = legs;
        cameraId = camera;
    }

    public void SetupSwatch(PonyCustomizer.Zone colorZone, CategoryData.ColorChannel channel, bool legs, string camera)
    {
        kind = OptionKind.Swatch;
        zone = colorZone;
        colorProperty = channel.property;
        defaultColor = channel.defaultColor;
        currentColor = defaultColor;
        isLegs = legs;
        cameraId = camera;
        RefreshSwatch();
    }

    #endregion
}