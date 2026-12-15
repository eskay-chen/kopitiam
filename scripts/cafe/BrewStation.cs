using Godot;

namespace Kopitiam;

/// <summary>
/// A station that brews one recipe. Interact with empty hands to start brewing;
/// when it is ready, interact again with empty hands to pick up the cup.
/// Sits on the grid's station cell and draws a progress bar above it.
/// </summary>
[GlobalClass]
public partial class BrewStation : Node2D, IInteractable, IDebugInfo
{
	public enum BrewState { Idle, Brewing, Ready }

	[Export] public RecipeData Recipe { get; set; }

	public BrewState State { get; private set; } = BrewState.Idle;

	/// <summary>0 to 1 while brewing.</summary>
	public float Progress => Recipe == null || Recipe.BrewTime <= 0f ? 1f : Mathf.Clamp(_elapsed / Recipe.BrewTime, 0f, 1f);

	private CafeGrid _grid;
	private float _elapsed;

	public override void _Ready()
	{
		_grid = GetParent<CafeGrid>();
		Position = _grid.CellToLocal(_grid.StationCell);
		_grid.SetInteractable(_grid.StationCell, this);
		AddToGroup(IDebugInfo.Group);
	}

	public string DebugText => State == BrewState.Brewing
		? $"{Name}\nBrewing {Progress:P0}"
		: $"{Name}\n{State}";

	public override void _ExitTree() => _grid?.ClearInteractable(_grid.StationCell, this);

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
