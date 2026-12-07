using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewColorPalette", menuName = "Mango Pony/Customization/Color Palette")]
public class ColorPaletteData : ScriptableObject
{
    public string paletteName = "New Palette";
    public List<Color> colors = new List<Color>();
}