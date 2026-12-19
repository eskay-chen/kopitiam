using Godot;

namespace Kopitiam;

/// <summary>
/// The café's rating as five stars, filled up to GameState.Rating, with the number beside them.
/// Flashes gold when it goes up and red when it goes down. Hover for what changes it.
/// </summary>
[GlobalClass]
public partial class RatingDisplay : Control
{
	private const float StarRadius = 11f;
	private const float StarGap = 25f;
	private const float FlashTime = 0.6f;

	private Font _font;
	private float _flash;
	private Color _flashColour = Palette.Money;

	public override void _Ready()
	{
		_font = GD.Load<Font>("res://assets/fonts/Fredoka-VariableFont_wdth,wght.ttf");
		CustomMinimumSize = new Vector2(5 * StarGap + 48, 28);
		MouseFilter = MouseFilterEnum.Pass;
		if (GameState.Instance != null)
		{
			GameState.Instance.RatingChanged += OnRatingChanged;
			var b = GameState.Instance.Balance;
			TooltipText = $"Rating. Serving fast (with over {b.FastServicePatience:P0} patience left) raises it;\n" +
				"slower service leaves it alone; a customer giving up lowers it.\nA higher rating brings more travellers.";
		}
	}

	public override void _ExitTree()
	{
		if (GameState.Instance != null)
			GameState.Instance.RatingChanged -= OnRatingChanged;
	}

	private void OnRatingChanged(float rating, float change)
	{
		_flash = FlashTime;
		_flashColour = change >= 0 ? Palette.Money : Palette.PatienceBad;
		QueueRedraw();
	}

	public override void _Process(double delta)
	{
		if (_flash <= 0f)
			return;
		_flash -= (float)delta;
		QueueRedraw();
	}

	public override void _Draw()
	{
		var state = GameState.Instance;
		float rating = state?.Rating ?? 0f;
		float max = state?.Balance.MaxRating ?? 5f;
		float stars = 5f * rating / Mathf.Max(max, 0.01f);

		for (int i = 0; i < 5; i++)
		{
			var centre = new Vector2(StarRadius + 2 + i * StarGap, Size.Y / 2f);
			DrawColoredPolygon(StarShape.Points(centre, StarRadius + 2), Palette.Wall);
			DrawColoredPolygon(StarShape.Points(centre, StarRadius), Palette.Furniture.Darkened(0.4f));

			float fill = Mathf.Clamp(stars - i, 0f, 1f);
			if (fill > 0f)
			{
				// Partly filled: clip the star by drawing it inside a narrower rectangle.
				var clipped = Geometry2D.IntersectPolygons(StarShape.Points(centre, StarRadius), new[]
				{
					centre + new Vector2(-StarRadius, -StarRadius),
					centre + new Vector2(-StarRadius + 2 * StarRadius * fill, -StarRadius),
					centre + new Vector2(-StarRadius + 2 * StarRadius * fill, StarRadius),
					centre + new Vector2(-StarRadius, StarRadius),
				});
				foreach (var poly in clipped)
					DrawColoredPolygon(poly, Palette.Money);
			}
		}

		var colour = _flash > 0f ? _flashColour : Palette.Text;
		var at = new Vector2(5 * StarGap + 6, Size.Y / 2f + 7);
		string text = rating.ToString("0.0");
		DrawStringOutline(_font, at, text, HorizontalAlignment.Left, -1, 20, 4, Palette.Wall);
		DrawString(_font, at, text, HorizontalAlignment.Left, -1, 20, colour);
	}
}
