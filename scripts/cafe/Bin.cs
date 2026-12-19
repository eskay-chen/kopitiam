using Godot;

namespace Kopitiam;

/// <summary>
/// Throws away whatever the owner is holding, for a wrong dish or a leftover.
/// A raw ingredient thrown away is gone from stock (put it back on its shelf instead).
/// A finished dish is scraped off its plate: you keep holding the dirty dish, to take to the sink.
/// Plates themselves, clean or dirty, can't go in the bin: the café only has so many.
/// </summary>
[GlobalClass]
public partial class Bin : Node2D, IInteractable, IDebugInfo
{
	[Export] public Vector2I Cell { get; set; } = new(10, 1);

	/// <summary>What a scraped-off dish leaves in your hands.</summary>
	[Export] public ItemData DirtyDish { get; set; }

	private CafeGrid _grid;
	private Texture2D _icon;
	private float _flash;

	public override void _Ready()
	{
		_grid = GetParent<CafeGrid>();
		Position = _grid.CellToLocal(Cell);
		_grid.AddStation(Cell);
		_grid.SetInteractable(Cell, this);
		_icon = GD.Load<Texture2D>("res://assets/icons/bin.svg");
		AddToGroup(IDebugInfo.Group);
	}

	public override void _ExitTree()
	{
		_grid?.ClearInteractable(Cell, this);
		_grid?.RemoveStation(Cell);
	}

	public string DebugText => Name;

	public void Interact(CafeOwner owner)
	{
		var held = owner.HeldItem;
		if (held == null || held.Id == DirtyDish?.Id || held.Id == DishRack.CleanDishId)
			return;
		bool onPlate = held is not IngredientData && held.Price > 0;
		owner.HeldItem = onPlate ? DirtyDish : null;
		_flash = 0.25f;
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
		const float half = CafeGrid.TileSize / 2f;
		var tile = new Rect2(-half, -half, CafeGrid.TileSize, CafeGrid.TileSize);
		DrawRect(tile.Grow(-4), Palette.Wall);
		if (_icon != null)
			DrawTextureRect(_icon, tile.Grow(-12), false, _flash > 0f ? Palette.Text : Palette.Furniture);
	}
}
