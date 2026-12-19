using System.Linq;
using Godot;

namespace Kopitiam;

/// <summary>
/// Washing up. Bring dirty dishes here (interact while holding one) and they pile up in the sink.
/// They only get washed while the owner stands facing the sink holding interact: each takes
/// BalanceData.WashTime seconds, then goes onto the dish rack (GameState.CleanDishes).
/// Washing is a job that keeps you away from the counter,
/// which is the point: a future hire could take it over.
/// Shows the dirty pile and a progress bar while washing. The clean ones are on the DishRack.
/// </summary>
[GlobalClass]
public partial class Sink : Node2D, IInteractable, IDebugInfo
{
	[Export] public Vector2I Cell { get; set; } = new(3, 1);

	/// <summary>The item a cleared seat gives you. Only this goes in the sink.</summary>
	[Export] public ItemData DirtyDish { get; set; }

	/// <summary>Dirty dishes waiting in the sink.</summary>
	public int Dirty { get; private set; }

	public bool Washing { get; private set; }

	private const float RejectFlashTime = 0.35f;

	private CafeGrid _grid;
	private Texture2D _icon;
	private Font _font;
	private float _progress;
	private float _rejectTimer;

	private float WashTime => GameState.Instance?.Balance.WashTime ?? 2f;

	public override void _Ready()
	{
		_grid = GetParent<CafeGrid>();
		Position = _grid.CellToLocal(Cell);
		_grid.AddStation(Cell);
		_grid.SetInteractable(Cell, this);
		_icon = GD.Load<Texture2D>("res://assets/icons/sink.svg");
		_font = GD.Load<Font>("res://assets/fonts/Fredoka-VariableFont_wdth,wght.ttf");
		AddToGroup(IDebugInfo.Group);
		if (GameState.Instance != null)
			GameState.Instance.DishesChanged += OnDishesChanged;
	}

	public override void _ExitTree()
	{
		_grid?.ClearInteractable(Cell, this);
		_grid?.RemoveStation(Cell);
		if (GameState.Instance != null)
			GameState.Instance.DishesChanged -= OnDishesChanged;
	}

	private void OnDishesChanged(int clean) => QueueRedraw();

	public string DebugText =>
		$"{Name}\n{Dirty} dirty, {GameState.Instance?.CleanDishes} clean{(Washing ? $", washing {_progress:P0}" : "")}";

	public void Interact(CafeOwner owner)
	{
		if (owner.HeldItem != null && owner.HeldItem.Id == DirtyDish?.Id)
		{
			owner.HeldItem = null;
			Dirty++;
		}
		else if (owner.HeldItem != null)
			_rejectTimer = RejectFlashTime;
		QueueRedraw();
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;
		if (_rejectTimer > 0f)
		{
			_rejectTimer -= dt;
			QueueRedraw();
		}

		var owner = GetTree().GetNodesInGroup(CafeOwner.Group).OfType<CafeOwner>().FirstOrDefault();
		bool attended = owner != null && owner.IsWorkingAt(Cell);
		if (attended && Dirty > 0)
			owner.MarkWorking();
		bool washing = attended && Dirty > 0;
		if (washing != Washing)
		{
			Washing = washing;
			QueueRedraw();
		}
		if (!washing)
			return;

		_progress += dt / Mathf.Max(WashTime, 0.01f);
		if (_progress >= 1f)
		{
			_progress = 0f;
			Dirty--;
			GameState.Instance?.ReturnCleanDish();
		}
		QueueRedraw();
	}

	public override void _Draw()
	{
		const float half = CafeGrid.TileSize / 2f;
		var tile = new Rect2(-half, -half, CafeGrid.TileSize, CafeGrid.TileSize);
		DrawRect(tile.Grow(-4), Palette.Furniture.Darkened(0.3f));
		if (_rejectTimer > 0f)
			DrawRect(tile.Grow(-3), Palette.PatienceBad, false, 3f);
		if (_icon != null)
			DrawTextureRect(_icon, tile.Grow(-10), false, Palette.Item with { A = Dirty > 0 ? 0.4f : 0.9f });

		// The dirty pile, as stacked plates.
		if (Dirty > 0 && DirtyDish?.Icon != null)
		{
			for (int i = 0; i < Mathf.Min(Dirty, 4); i++)
				DrawTextureRect(DirtyDish.Icon, new Rect2(-14, -12 - i * 5, 28, 28), false, Palette.Item);
			Badge(new Vector2(-half + 13, half - 13), Dirty.ToString(), Palette.PatienceLow);
		}

		if (Washing)
		{
			var back = new Rect2(-24, -half + 4, 48, 7);
			DrawRect(back, Palette.Wall);
			DrawRect(new Rect2(back.Position, new Vector2(back.Size.X * _progress, back.Size.Y)), Palette.Customer);
		}
	}

	private void Badge(Vector2 centre, string text, Color colour)
	{
		DrawCircle(centre, 12, Palette.Wall);
		DrawCircle(centre, 12, colour, false, 2f);
		var size = _font.GetStringSize(text, HorizontalAlignment.Left, -1, 15);
		DrawString(_font, centre + new Vector2(-size.X / 2f, 5), text, HorizontalAlignment.Left, -1, 15, colour);
	}
}
