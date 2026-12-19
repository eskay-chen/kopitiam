using System.Collections.Generic;
using Godot;

namespace Kopitiam;

/// <summary>
/// The player-controlled café owner. Moves one tile at a time on the parent CafeGrid,
/// faces the last direction pressed, and interacts with the tile it is facing.
/// Named CafeOwner because Godot nodes already have a property called Owner.
/// </summary>
[GlobalClass]
public partial class CafeOwner : Node2D, IDebugInfo
{
	/// <summary>Fired when the interact key is pressed, with the cell being faced.</summary>
	[Signal] public delegate void InteractedEventHandler(Vector2I cell);

	public const string Group = "cafe_owner";

	[Export] public Vector2I StartCell { get; set; } = new(6, 2);

	/// <summary>Seconds to walk one tile.</summary>
	[Export] public float StepTime { get; set; } = 0.15f;

	public Vector2I Cell { get; private set; }
	public Vector2I Facing { get; private set; } = Vector2I.Down;
	public Vector2I TargetCell => Cell + Facing;
	public bool IsMoving { get; private set; }

	/// <summary>Standing still with the interact key held down: chopping, washing, any hands-on job.</summary>
	public bool IsHoldingInteract => !IsMoving && Input.IsActionPressed("interact");

	/// <summary>True while a station is being worked by hand this frame (set by the station).</summary>
	public bool IsWorking => _workTimer > 0f;

	/// <summary>Called each frame by a hands-on station the owner is working at, to show the owner busy.</summary>
	public void MarkWorking() => _workTimer = 0.1f;

	/// <summary>True if the owner is standing at this cell, facing it, holding interact.</summary>
	public bool IsWorkingAt(Vector2I cell) => IsHoldingInteract && TargetCell == cell;

	private float _workTimer;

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

	private static readonly (string Action, Vector2I Dir)[] MoveActions =
	{
		("move_up", Vector2I.Up),
		("move_down", Vector2I.Down),
		("move_left", Vector2I.Left),
		("move_right", Vector2I.Right),
	};

	/// <summary>Directions currently held, oldest first. The last one wins.</summary>
	private readonly List<Vector2I> _heldDirections = new();

	public override void _Ready()
	{
		_grid = GetParent<CafeGrid>();
		_icon = GD.Load<Texture2D>("res://assets/icons/customer.svg");
		Cell = StartCell;
		Position = _grid.CellToLocal(Cell);
		AddToGroup(IDebugInfo.Group);
		AddToGroup(Group);
	}

	public string DebugText =>
		$"Owner {Cell}\n{(IsMoving ? "walking" : "idle")}, holding {HeldItem?.DisplayName ?? "nothing"}";

	public override void _Process(double delta)
	{
		// Track key order every frame, even mid-step, so a key pressed while walking takes over.
		var dir = UpdateHeldDirections();

		if (_workTimer > 0f)
		{
			_workTimer -= (float)delta;
			QueueRedraw();
		}

		if (IsMoving)
		{
			_t += (float)delta / StepTime;
			Position = _from.Lerp(_to, Mathf.Min(_t, 1f));
			if (_t < 1f)
				return;

			IsMoving = false;
			QueueRedraw();
		}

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

	/// <summary>
	/// Keeps the held directions in press order and returns the newest one,
	/// so pressing W while holding D turns up, and letting go of W goes back to right.
	/// </summary>
	private Vector2I UpdateHeldDirections()
	{
		foreach (var (action, dir) in MoveActions)
		{
			if (!Input.IsActionPressed(action))
				_heldDirections.Remove(dir);
			else if (!_heldDirections.Contains(dir))
				_heldDirections.Add(dir);
		}

		return _heldDirections.Count > 0 ? _heldDirections[^1] : Vector2I.Zero;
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

		// A small up-and-down bob while working at something by hand.
		var bob = IsWorking ? new Vector2(0, Mathf.Sin(Time.GetTicksMsec() / 45f) * 3f) : Vector2.Zero;
		DrawTextureRect(_icon, new Rect2(new Vector2(-28, -28) + bob, new Vector2(56, 56)), false, Palette.Owner);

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
