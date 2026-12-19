using Godot;

namespace Kopitiam;

/// <summary>
/// The stack of clean plates and cups (GameState.CleanDishes), on a counter tile beside the sink.
/// Face it with empty hands to take a clean dish; face it holding one to put it back.
/// Carry the clean dish to a station with a finished dish on it to plate it up.
/// The café owns only BalanceData.StartingDishes of them: every dish served comes back dirty on a seat,
/// and the sink puts washed ones back here.
/// </summary>
[GlobalClass]
public partial class DishRack : Node2D, IInteractable, IDebugInfo
{
	public const string CleanDishId = "clean_dish";

	/// <summary>The counter tile it sits on. Must come before Counters in the scene.</summary>
	[Export] public Vector2I Cell { get; set; } = new(3, 3);

	/// <summary>What you hold after taking one.</summary>
	[Export] public ItemData CleanDish { get; set; }

	private CafeGrid _grid;
	private Font _font;
	private float _rejectTimer;

	public override void _Ready()
	{
		_grid = GetParent<CafeGrid>();
		Position = _grid.CellToLocal(Cell);
		_grid.SetInteractable(Cell, this);
		_font = GD.Load<Font>("res://assets/fonts/Fredoka-VariableFont_wdth,wght.ttf");
		AddToGroup(IDebugInfo.Group);
		if (GameState.Instance != null)
			GameState.Instance.DishesChanged += OnDishesChanged;
	}

	public override void _ExitTree()
	{
		_grid?.ClearInteractable(Cell, this);
		if (GameState.Instance != null)
			GameState.Instance.DishesChanged -= OnDishesChanged;
	}

	private void OnDishesChanged(int clean) => QueueRedraw();

	public string DebugText => $"{Name}\n{GameState.Instance?.CleanDishes} clean";

	public void Interact(CafeOwner owner)
	{
		var state = GameState.Instance;
		if (state == null || CleanDish == null)
			return;

		if (owner.HeldItem == null && state.TakeCleanDish())
			owner.HeldItem = CleanDish;
		else if (owner.HeldItem?.Id == CleanDishId)
		{
			owner.HeldItem = null;
			state.ReturnCleanDish();
		}
		else
			_rejectTimer = 0.35f;
		QueueRedraw();
	}

	public override void _Process(double delta)
	{
		if (_rejectTimer <= 0f)
			return;
		_rejectTimer -= (float)delta;
		QueueRedraw();
	}

	public override void _Draw()
	{
		const float half = CafeGrid.TileSize / 2f;
		int clean = GameState.Instance?.CleanDishes ?? 0;
		if (_rejectTimer > 0f)
			DrawRect(new Rect2(-half + 3, -half + 3, CafeGrid.TileSize - 6, CafeGrid.TileSize - 6), Palette.PatienceBad, false, 3f);

		// A stack of plates, one sliver per dish (up to six drawn).
		for (int i = 0; i < Mathf.Min(clean, 6); i++)
		{
			var y = 10 - i * 5;
			DrawRect(new Rect2(-20, y, 40, 6), Palette.Wall);
			DrawRect(new Rect2(-19, y + 1, 38, 4), Palette.Item);
		}
		if (clean == 0)
			DrawRect(new Rect2(-20, 10, 40, 6), Palette.Wall with { A = 0.5f });

		var colour = clean == 0 ? Palette.PatienceBad : clean <= 1 ? Palette.PatienceLow : Palette.PatienceGood;
		var centre = new Vector2(half - 13, half - 13);
		DrawCircle(centre, 12, Palette.Wall);
		DrawCircle(centre, 12, colour, false, 2f);
		string text = clean.ToString();
		var size = _font.GetStringSize(text, HorizontalAlignment.Left, -1, 15);
		DrawString(_font, centre + new Vector2(-size.X / 2f, 5), text, HorizontalAlignment.Left, -1, 15, colour);
	}
}
