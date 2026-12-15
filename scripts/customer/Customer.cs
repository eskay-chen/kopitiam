using System.Collections.Generic;
using Godot;

namespace Kopitiam;

/// <summary>
/// One visit by a townsperson: walk in, queue, order at the counter, wait (patience bar),
/// get served, drink at a seat, then leave through the door with a "+price" pop-up.
/// If patience runs out before being served, they leave unhappy and pay nothing.
/// Created by CustomerManager. The owner talks to the customer at the front of the queue
/// by facing the counter tile in front of them.
/// </summary>
[GlobalClass]
public partial class Customer : Node2D, IInteractable, IDebugInfo
{
	public enum CustomerState { Queueing, WantsToOrder, WaitingForItem, GoingToSeat, Drinking, Leaving }

	/// <summary>Walking speed in tiles per second.</summary>
	[Export] public float Speed { get; set; } = 3f;

	/// <summary>Seconds spent drinking at a seat.</summary>
	[Export] public float DrinkTime { get; set; } = 5f;

	public TownspersonData Person { get; private set; }
	public CustomerState State { get; private set; } = CustomerState.Queueing;
	public Vector2I Cell { get; private set; }

	/// <summary>1 when they arrive, 0 when patience has run out.</summary>
	public float PatienceLeft => Person.Patience <= 0f ? 1f : Mathf.Clamp(_patience / Person.Patience, 0f, 1f);

	private const float PopUpTime = 1.2f;

	private CustomerManager _manager;
	private CafeGrid _grid;
	private Texture2D _icon;
	private Font _font;
	private readonly Queue<Vector2> _path = new();
	private Vector2I _queueCell;
	private Vector2I? _seat;
	private float _patience;
	private float _drinkTimer;
	private float _popUpTimer;
	private bool _paid;

	/// <summary>Called by CustomerManager before the customer is added to the tree.</summary>
	public void Setup(CustomerManager manager, TownspersonData person)
	{
		_manager = manager;
		_grid = manager.Grid;
		Person = person;
		_patience = person.Patience;
	}

	public override void _Ready()
	{
		_icon = Person.Icon ?? GD.Load<Texture2D>("res://assets/icons/customer.svg");
		_font = GD.Load<Font>("res://assets/fonts/Fredoka-VariableFont_wdth,wght.ttf");
		Cell = _grid.DoorCell;
		Position = _grid.CellToLocal(Cell);
		AddToGroup(IDebugInfo.Group);
	}

	public string DebugText => State switch
	{
		CustomerState.Drinking => $"{Person.DisplayName}\nDrinking {_drinkTimer:0.0}s",
		CustomerState.Leaving => $"{Person.DisplayName}\nLeaving ({(_paid ? "paid" : "unhappy")})",
		CustomerState.GoingToSeat => $"{Person.DisplayName}\nGoingToSeat {_seat}",
		_ => $"{Person.DisplayName}\n{State}, patience {_patience:0}s",
	};

	public Vector2[] DebugPath
	{
		get
		{
			if (_path.Count == 0)
				return System.Array.Empty<Vector2>();
			var points = new Vector2[_path.Count + 1];
			points[0] = GlobalPosition;
			int i = 1;
			foreach (var p in _path)
				points[i++] = _grid.ToGlobal(p);
			return points;
		}
	}

	public override void _ExitTree() => _grid?.ClearInteractable(CounterCell, this);

	/// <summary>The counter tile the owner faces to talk to someone at the order spot.</summary>
	private Vector2I CounterCell => _grid.OrderCell + Vector2I.Up;

	/// <summary>Where this customer should stand in the queue. The manager updates it as the queue moves.</summary>
	public void SetQueueCell(Vector2I cell)
	{
		_queueCell = cell;
		if (State == CustomerState.Queueing)
			WalkTo(cell);
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;

		if (State is CustomerState.Queueing or CustomerState.WantsToOrder or CustomerState.WaitingForItem)
		{
			_patience = Mathf.Max(0f, _patience - dt);
			if (_patience <= 0f)
				GiveUp();
		}

		if (_popUpTimer > 0f)
			_popUpTimer -= dt;

		bool arrived = StepAlongPath(dt);

		switch (State)
		{
			case CustomerState.Queueing when arrived && Cell == _grid.OrderCell && _manager.IsFrontOfQueue(this):
				State = CustomerState.WantsToOrder;
				_grid.SetInteractable(CounterCell, this);
				break;
			case CustomerState.GoingToSeat when arrived:
				State = CustomerState.Drinking;
				_drinkTimer = DrinkTime;
				break;
			case CustomerState.Drinking:
				_drinkTimer -= dt;
				if (_drinkTimer <= 0f)
					Leave(paid: true);
				break;
			case CustomerState.Leaving when arrived && _popUpTimer <= 0f:
				QueueFree();
				break;
		}

		QueueRedraw();
	}

	public void Interact(CafeOwner owner)
	{
		var wants = Person.FavouriteItem;
		if (wants == null)
		{
			GD.PushWarning($"{Person.Id} has no favourite item set.");
			return;
		}

		switch (State)
		{
			case CustomerState.WantsToOrder:
				State = CustomerState.WaitingForItem;
				break;
			case CustomerState.WaitingForItem when owner.HeldItem?.Id == wants.Id:
				owner.HeldItem = null;
				_grid.ClearInteractable(CounterCell, this);
				_manager.LeaveQueue(this);
				_seat = _manager.ReserveSeat(this);
				if (_seat is Vector2I seat)
				{
					State = CustomerState.GoingToSeat;
					WalkTo(seat);
				}
				else
				{
					Leave(paid: true);
				}
				break;
		}
	}

	/// <summary>Out of patience: step out of the queue and leave without paying.</summary>
	private void GiveUp()
	{
		_grid.ClearInteractable(CounterCell, this);
		_manager.LeaveQueue(this);
		Leave(paid: false);
	}

	/// <summary>Frees the seat and heads for the door. A paying customer adds their item's price to the till.</summary>
	private void Leave(bool paid)
	{
		_paid = paid;
		if (paid && Person.FavouriteItem != null)
			GameState.Instance?.AddMoney(Person.FavouriteItem.Price);

		if (_seat is Vector2I seat)
			_manager.ReleaseSeat(seat);
		_seat = null;
		State = CustomerState.Leaving;
		_popUpTimer = PopUpTime;
		WalkTo(_grid.DoorCell);
	}

	private void WalkTo(Vector2I target)
	{
		_path.Clear();
		var from = _grid.LocalToCell(Position);
		foreach (var point in _grid.FindPathPoints(from, target))
			_path.Enqueue(point);
	}

	/// <summary>Moves toward the next path point. Returns true once the path is used up.</summary>
	private bool StepAlongPath(float dt)
	{
		float step = Speed * CafeGrid.TileSize * dt;
		while (_path.Count > 0 && step > 0f)
		{
			var next = _path.Peek();
			float dist = Position.DistanceTo(next);
			if (dist <= step)
			{
				Position = next;
				Cell = _grid.LocalToCell(next);
				_path.Dequeue();
				step -= dist;
			}
			else
			{
				Position = Position.MoveToward(next, step);
				step = 0f;
			}
		}
		return _path.Count == 0;
	}

	public override void _Draw()
	{
		DrawTextureRect(_icon, new Rect2(-28, -28, 56, 56), false, Palette.Customer);

		var wants = Person.FavouriteItem;
		var bubble = new Vector2(20, -24);
		switch (State)
		{
			case CustomerState.WantsToOrder:
				DrawCircle(bubble, 12, Palette.Text);
				DrawString(_font, bubble + new Vector2(-4, 7), "!", HorizontalAlignment.Left, -1, 20, Palette.Wall);
				break;
			case CustomerState.WaitingForItem when wants?.Icon != null:
				DrawCircle(bubble, 14, Palette.Text);
				DrawTextureRect(wants.Icon, new Rect2(bubble - new Vector2(10, 10), new Vector2(20, 20)), false, Palette.Wall);
				break;
			case CustomerState.Drinking when wants?.Icon != null:
				DrawTextureRect(wants.Icon, new Rect2(8, -4, 22, 22), false, Palette.Item);
				break;
		}

		if (State is CustomerState.Queueing or CustomerState.WantsToOrder or CustomerState.WaitingForItem)
			DrawPatienceBar();

		if (State == CustomerState.Leaving && !_paid)
			DrawUnhappyBubble(bubble);

		if (State == CustomerState.Leaving && _paid && _popUpTimer > 0f && wants != null)
		{
			float rise = (1f - _popUpTimer / PopUpTime) * 24f;
			var at = new Vector2(-12, -30 - rise);
			string text = $"+{wants.Price}";
			DrawStringOutline(_font, at, text, HorizontalAlignment.Left, -1, 26, 6, Palette.Wall);
			DrawString(_font, at, text, HorizontalAlignment.Left, -1, 26, Palette.Money);
		}
	}

	/// <summary>A red bubble with a cross, shown while an unhappy customer walks out.</summary>
	private void DrawUnhappyBubble(Vector2 at)
	{
		DrawCircle(at, 12, Palette.PatienceBad);
		DrawLine(at + new Vector2(-5, -5), at + new Vector2(5, 5), Palette.Text, 3f);
		DrawLine(at + new Vector2(5, -5), at + new Vector2(-5, 5), Palette.Text, 3f);
	}

	private void DrawPatienceBar()
	{
		float left = PatienceLeft;
		var colour = left > 0.5f ? Palette.PatienceGood : left > 0.25f ? Palette.PatienceLow : Palette.PatienceBad;
		var back = new Rect2(-20, 24, 40, 6);
		DrawRect(back, Palette.Wall);
		DrawRect(new Rect2(back.Position, new Vector2(back.Size.X * left, back.Size.Y)), colour);
	}
}
