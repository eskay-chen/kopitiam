using Godot;

namespace Kopitiam;

/// <summary>
/// The player-controlled café owner. Moves one tile at a time on the parent CafeGrid,
/// faces the last direction pressed, and interacts with the tile it is facing.
/// Named CafeOwner because Godot nodes already have a property called Owner.
/// </summary>
[GlobalClass]
public partial class CafeOwner : Node2D
{
	/// <summary>Fired when the interact key is pressed, with the cell being faced.</summary>
	[Signal] public delegate void InteractedEventHandler(Vector2I cell);

	[Export] public Vector2I StartCell { get; set; } = new(6, 2);

	/// <summary>Seconds to walk one tile.</summary>
	[Export] public float StepTime { get; set; } = 0.15f;

	public Vector2I Cell { get; private set; }
	public Vector2I Facing { get; private set; } = Vector2I.Down;
	public Vector2I TargetCell => Cell + Facing;
	public bool IsMoving { get; private set; }

	/// <summary>What the owner is carrying, or null for empty hands.</summary>
	public ItemData HeldItem
	{
		get => _heldItem;
		set
		{
			_heldItem = value;
			QueueRedraw();
		}
	}

	private ItemData _heldItem;

	private CafeGrid _grid;
	private Texture2D _icon;
	private Vector2 _from;
	private Vector2 _to;
	private float _t;

	public override void _Ready()
	{
		_grid = GetParent<CafeGrid>();
		_icon = GD.Load<Texture2D>("res://assets/icons/customer.svg");
		Cell = StartCell;
		Position = _grid.CellToLocal(Cell);
	}

	public override void _Process(double delta)
	{
		if (IsMoving)
		{
			_t += (float)delta / StepTime;
			Position = _from.Lerp(_to, Mathf.Min(_t, 1f));
			if (_t < 1f)
				return;

			IsMoving = false;
			QueueRedraw();
		}

		var dir = ReadDirection();
		if (dir == Vector2I.Zero)
			return;

		if (dir != Facing)
		{
			Facing = dir;
			QueueRedraw();
		}

		var next = Cell + dir;
		if (CanStandOn(next))
			StartStep(next);
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!@event.IsActionPressed("interact") || IsMoving)
			return;

		var thing = _grid.InteractableAt(TargetCell);
		if (thing != null)
			thing.Interact(this);
		else
			GD.Print($"Nothing to do with {_grid.KindAt(TargetCell)} at {TargetCell}");

		EmitSignal(SignalName.Interacted, TargetCell);
		GetViewport().SetInputAsHandled();
	}

	/// <summary>The owner stays on plain floor: not seats, the door, the customers' order spot, or solid tiles.</summary>
	public bool CanStandOn(Vector2I cell) => _grid.IsWalkable(cell) && _grid.KindAt(cell) == TileKind.Floor;

	private void StartStep(Vector2I next)
	{
		Cell = next;
		_from = Position;
		_to = _grid.CellToLocal(next);
		_t = 0f;
		IsMoving = true;
		QueueRedraw();
	}

	private static Vector2I ReadDirection()
	{
		float x = Input.GetAxis("move_left", "move_right");
		float y = Input.GetAxis("move_up", "move_down");
		if (x != 0f)
			return new Vector2I(Mathf.Sign(x), 0);
		if (y != 0f)
			return new Vector2I(0, Mathf.Sign(y));
		return Vector2I.Zero;
	}

	private static bool IsInteractable(TileKind kind) =>
		kind is TileKind.Counter or TileKind.Station or TileKind.Seat;

	public override void _Draw()
	{
		const float half = CafeGrid.TileSize / 2f;

		// Outline the tile the owner would interact with.
		if (!IsMoving && IsInteractable(_grid.KindAt(TargetCell)))
		{
			var target = new Rect2((Vector2)Facing * CafeGrid.TileSize - new Vector2(half, half),
				new Vector2(CafeGrid.TileSize, CafeGrid.TileSize));
			DrawRect(target.Grow(-2), Palette.Money, false, 3f);
		}

		DrawTextureRect(_icon, new Rect2(-28, -28, 56, 56), false, Palette.Owner);

		// Small arrow showing which way the owner faces.
		var f = (Vector2)Facing;
		var side = new Vector2(-f.Y, f.X);
		var tip = f * (half - 2);
		var bas = f * (half - 12);
		DrawColoredPolygon(new[] { tip, bas + side * 7, bas - side * 7 }, Palette.Owner);

		// Carried item, held above the head.
		if (HeldItem?.Icon != null)
		{
			DrawCircle(new Vector2(0, -34), 17, Palette.Wall);
			DrawTextureRect(HeldItem.Icon, new Rect2(-14, -48, 28, 28), false, Palette.Item);
		}
	}
}
