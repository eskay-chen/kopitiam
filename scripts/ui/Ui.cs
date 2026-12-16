using Godot;

namespace Kopitiam;

/// <summary>Small helpers so HUD text and panels share one look.</summary>
public static class Ui
{
	/// <summary>A label in the game's text colour with a dark outline, readable over the café floor.</summary>
	public static Label MakeLabel(string text = "", int size = 20, Color? colour = null)
	{
		var label = new Label { Text = text };
		label.AddThemeFontSizeOverride("font_size", size);
		label.AddThemeColorOverride("font_color", colour ?? Palette.Text);
		label.AddThemeColorOverride("font_outline_color", Palette.Wall);
		label.AddThemeConstantOverride("outline_size", size >= 24 ? 6 : 4);
		return label;
	}

	/// <summary>A dark, rounded panel background.</summary>
	public static StyleBoxFlat PanelStyle(int padding = 12)
	{
		var style = new StyleBoxFlat { BgColor = Palette.Panel, BorderColor = Palette.Furniture };
		style.SetBorderWidthAll(2);
		style.SetCornerRadiusAll(8);
		style.SetContentMarginAll(padding);
		return style;
	}
}
