using Godot;

namespace Kopitiam;

/// <summary>
/// The ordering point: sits on the counter tile in front of the order spot, where the queue ends.
/// Face it to take the order of the customer standing there; they then go and sit down to wait.
/// Someone still standing there (no clean seat was free) can be served across it too.
/// </summary>
[GlobalClass]
public partial class CashRegister : Node2D, IInteractable
{
	[Export] public CustomerManager Customers { get; set; }

	private CafeGrid _grid;
	private Texture2D _icon;
	private Vector2I _cell;

	public override void _Ready()
	{
		_grid = GetParent<CafeGrid>();
		_cell = _grid.OrderCell + Vector2I.Up;
		Position = _grid.CellToLocal(_cell);
		_grid.SetInteractable(_cell, this);
		_icon = GD.Load<Texture2D>("res://assets/icons/register.svg");
	}

	public override void _ExitTree() => _grid?.ClearInteractable(_cell, this);

	public void Interact(CafeOwner owner) => Customers?.CustomerAtRegister?.Interact(owner);

	public override void _Draw()
	{
		const float half = CafeGrid.TileSize / 2f;
		if (_icon != null)
			DrawTextureRect(_icon, new Rect2(-half + 10, -half + 8, CafeGrid.TileSize - 20, CafeGrid.TileSize - 20), false, Palette.Wall);
	}
}
