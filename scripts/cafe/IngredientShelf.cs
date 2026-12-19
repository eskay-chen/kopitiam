using Godot;

namespace Kopitiam;

/// <summary>
/// Where one ingredient is kept. Interact with empty hands to take one (if any are left in stock);
/// interact while holding the same ingredient to put it back. Shows how many are left:
/// yellow when running low, red when empty. Stock itself lives in GameState and is bought at the market.
/// </summary>
[GlobalClass]
public partial class IngredientShelf : Node2D, IInteractable, IDebugInfo
{
	[Export] public IngredientData Ingredient { get; set; }

	/// <summary>Grid cell the shelf stands on. Must be plain floor next to where the owner can stand.</summary>
	[Export] public Vector2I Cell { get; set; } = new(1, 1);

	/// <summary>At or below this many left, the count turns yellow.</summary>
	[Export] public int LowStock { get; set; } = 3;

	private const float RejectFlashTime = 0.35f;

	private CafeGrid _grid;
	private Font _font;
	private float _rejectTimer;
	private bool _wasNeeded = true;

	private int Count => Ingredient == null ? 0 : GameState.Instance?.GetStock(Ingredient.Id) ?? 0;
	private bool NeededToday => Ingredient == null || (GameState.Instance?.IsNeededToday(Ingredient) ?? true);

	public override void _Ready()
	{
		_grid = GetParent<CafeGrid>();
		Position = _grid.CellToLocal(Cell);
		_grid.AddStation(Cell);
		_grid.SetInteractable(Cell, this);
		_font = GD.Load<Font>("res://assets/fonts/Fredoka-VariableFont_wdth,wght.ttf");
		AddToGroup(IDebugInfo.Group);

		var state = GameState.Instance;
		if (state != null)
		{
			state.RegisterIngredient(Ingredient);
			state.StockChanged += OnStockChanged;
		}
	}

	public override void _ExitTree()
	{
		_grid?.ClearInteractable(Cell, this);
		_grid?.RemoveStation(Cell);
		if (GameState.Instance != null)
			GameState.Instance.StockChanged -= OnStockChanged;
	}

	public string DebugText => $"{Name}\n{Count} {Ingredient?.DisplayName} left";

	private void OnStockChanged(string id, int count)
	{
		if (id == Ingredient?.Id)
			QueueRedraw();
	}

	public override void _Process(double delta)
	{
		bool needed = NeededToday;
		if (needed != _wasNeeded)
		{
			_wasNeeded = needed;
			QueueRedraw();
		}
		if (_rejectTimer > 0f)
		{
			_rejectTimer -= (float)delta;
			QueueRedraw();
		}
	}

	public void Interact(CafeOwner owner)
	{
		var state = GameState.Instance;
		if (Ingredient == null || state == null)
			return;

		if (owner.HeldItem == null && state.TakeIngredient(Ingredient))
			owner.HeldItem = Ingredient;
		else if (owner.HeldItem?.Id == Ingredient.Id)
		{
			state.ReturnIngredient(Ingredient);
			owner.HeldItem = null;
		}
		else
			_rejectTimer = RejectFlashTime;
	}

	public override void _Draw()
	{
		const float half = CafeGrid.TileSize / 2f;
		var tile = new Rect2(-half, -half, CafeGrid.TileSize, CafeGrid.TileSize);

		// A crate: a dark box with a wooden rim.
		DrawRect(tile.Grow(-4), Palette.Furniture.Darkened(0.5f));
		DrawRect(tile.Grow(-4), Palette.Furniture, false, 3f);
		if (_rejectTimer > 0f)
			DrawRect(tile.Grow(-3), Palette.PatienceBad, false, 3f);

		int count = Count;
		if (Ingredient?.Icon != null)
		{
			float alpha = count == 0 ? 0.2f : NeededToday ? 1f : 0.35f;
			DrawTextureRect(Ingredient.Icon, tile.Grow(-12), false, Palette.Item with { A = alpha });
		}

		// Count badge in the bottom right corner.
		var colour = count == 0 ? Palette.PatienceBad : count <= LowStock ? Palette.PatienceLow : Palette.Text;
		var centre = new Vector2(half - 13, half - 13);
		DrawCircle(centre, 12, Palette.Wall);
		DrawCircle(centre, 12, colour, false, 2f);
		string text = count.ToString();
		var size = _font.GetStringSize(text, HorizontalAlignment.Left, -1, 15);
		DrawString(_font, centre + new Vector2(-size.X / 2f, 5), text, HorizontalAlignment.Left, -1, 15, colour);
	}
}
