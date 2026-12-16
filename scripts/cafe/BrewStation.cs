using Godot;

namespace Kopitiam;

/// <summary>
/// A station that makes one recipe. Interact with empty hands to start it;
/// when it is ready, interact again with empty hands to pick up the result.
/// Claims its Cell on the parent CafeGrid and draws itself plus a progress bar,
/// so a new station is just another node in the scene with a recipe.
/// </summary>
[GlobalClass]
public partial class BrewStation : Node2D, IInteractable, IDebugInfo
{
	public enum BrewState { Idle, Brewing, Ready }

	[Export] public RecipeData Recipe { get; set; }

	/// <summary>Grid cell the station stands on. Must be plain floor next to where the owner can stand.</summary>
	[Export] public Vector2I Cell { get; set; } = new(4, 1);

	/// <summary>Picture on the station. Leave empty to show the recipe's output icon.</summary>
	[Export] public Texture2D StationIcon { get; set; }

	public BrewState State { get; private set; } = BrewState.Idle;

	/// <summary>0 to 1 while brewing.</summary>
	public float Progress => Recipe == null || Recipe.BrewTime <= 0f ? 1f : Mathf.Clamp(_elapsed / Recipe.BrewTime, 0f, 1f);

	private CafeGrid _grid;
	private float _elapsed;

	public override void _Ready()
	{
		_grid = GetParent<CafeGrid>();
		Position = _grid.CellToLocal(Cell);
		_grid.AddStation(Cell);
		_grid.SetInteractable(Cell, this);
		AddToGroup(IDebugInfo.Group);
	}

	public string DebugText => State == BrewState.Brewing
		? $"{Name}\nBrewing {Progress:P0}"
		: $"{Name}\n{State}";

	public override void _ExitTree()
	{
		_grid?.ClearInteractable(Cell, this);
		_grid?.RemoveStation(Cell);
	}

	public override void _Process(double delta)
	{
		if (State != BrewState.Brewing)
			return;

		_elapsed += (float)delta;
		if (_elapsed >= Recipe.BrewTime)
			State = BrewState.Ready;
		QueueRedraw();
	}

	public void Interact(CafeOwner owner)
	{
		if (Recipe?.Output == null)
		{
			GD.PushWarning($"{Name} has no recipe set.");
			return;
		}

		switch (State)
		{
			case BrewState.Idle when owner.HeldItem == null:
				_elapsed = 0f;
				State = BrewState.Brewing;
				break;
			case BrewState.Ready when owner.HeldItem == null:
				owner.HeldItem = Recipe.Output;
				State = BrewState.Idle;
				break;
		}

		QueueRedraw();
	}

	public override void _Draw()
	{
		const float half = CafeGrid.TileSize / 2f;

		var tile = new Rect2(-half, -half, CafeGrid.TileSize, CafeGrid.TileSize);
		DrawRect(tile.Grow(-4), Palette.Furniture.Darkened(0.3f));
		var icon = StationIcon ?? Recipe?.Output?.Icon;
		if (icon != null)
			DrawTextureRect(icon, tile.Grow(-8), false, Palette.Item);

		if (State == BrewState.Brewing)
		{
			var back = new Rect2(-24, half - 12, 48, 8);
			DrawRect(back, Palette.Wall);
			DrawRect(new Rect2(back.Position, new Vector2(back.Size.X * Progress, back.Size.Y)), Palette.Item);
		}
		else if (State == BrewState.Ready && Recipe.Output.Icon != null)
		{
			// A finished cup waiting on the station.
			DrawCircle(new Vector2(half - 12, half - 12), 13, Palette.Money);
			DrawTextureRect(Recipe.Output.Icon, new Rect2(half - 23, half - 23, 22, 22), false, Palette.Wall);
		}
	}
}
