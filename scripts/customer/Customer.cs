using System.Collections.Generic;
using Godot;

namespace Kopitiam;

/// <summary>
/// One visit by a townsperson or traveller: walk in, queue, order at the cash register, then go and sit
/// at a free seat to wait (patience bar). The owner brings the dish to the seat; they eat, leave a dirty dish
/// on the seat, and walk out with a "+price" pop-up. With no clean seat free they wait at the register
/// (blocking the queue) until one frees up or they're served there; served there with still no seat, it's takeaway.
/// If patience runs out before being served, they leave unhappy and pay nothing.
/// Serving a regular their favourite item fills their friendship meter.
/// Fast service raises the café's rating (a gold star pops up); giving up lowers it.
/// Created by CustomerManager. The owner reaches them through the CashRegister or their seat.
/// </summary>
[GlobalClass]
public partial class Customer : Node2D, IInteractable, IDebugInfo
{
	public enum CustomerState { Queueing, WantsToOrder, WaitingForItem, GoingToSeat, Drinking, Leaving }

	public const string Group = "customers";

	/// <summary>Walking speed in tiles per second.</summary>
	[Export] public float Speed { get; set; } = 3f;

	/// <summary>Seconds spent eating or drinking at a seat (BalanceData.EatTime).</summary>
	public float DrinkTime => GameState.Instance?.Balance.EatTime ?? 5f;

	public TownspersonData Person { get; private set; }

	/// <summary>What they asked for on this visit.</summary>
	public ItemData Order { get; private set; }

	public CustomerState State { get; private set; } = CustomerState.Queueing;

	/// <summary>Standing at the register: about to order, or ordered with no seat to go to.</summary>
	public bool IsAtRegister => State == CustomerState.WantsToOrder || (State == CustomerState.WaitingForItem && _seat == null);

	/// <summary>Sitting at their seat waiting for their order.</summary>
	public bool IsWaitingAtSeat => State == CustomerState.WaitingForItem && _seat != null && _path.Count == 0;

	/// <summary>Still waiting for their order: its ingredients are spoken for.</summary>
	public bool IsAwaitingFood => State is CustomerState.Queueing or CustomerState.WantsToOrder or CustomerState.WaitingForItem;
	public Vector2I Cell { get; private set; }

	/// <summary>True if this is a regular being served their favourite.</summary>
	public bool OrderedFavourite => Person.IsRegular && Order != null && Order.Id == Person.FavouriteItem?.Id;

	/// <summary>1 when they arrive, 0 when patience has run out.</summary>
	public float PatienceLeft => Person.Patience <= 0f ? 1f : Mathf.Clamp(_patience / Person.Patience, 0f, 1f);

	private const float PopUpTime = 1.2f;
	private const float StarTime = 1.2f;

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
	private bool _madeFriend;
	private float _starTimer;

	/// <summary>Called by CustomerManager before the customer is added to the tree.</summary>
	public void Setup(CustomerManager manager, TownspersonData person, ItemData order)
	{
		_manager = manager;
		_grid = manager.Grid;
		Person = person;
		Order = order;
		_patience = person.Patience;
	}

	public override void _Ready()
	{
		_icon = Person.Icon ?? GD.Load<Texture2D>("res://assets/icons/customer.svg");
		_font = GD.Load<Font>("res://assets/fonts/Fredoka-VariableFont_wdth,wght.ttf");
		Cell = _grid.DoorCell;
		Position = _grid.CellToLocal(Cell);
		AddToGroup(IDebugInfo.Group);
		AddToGroup(Group);
	}

	public string DebugText => State switch
	{
		CustomerState.Drinking => $"{Person.DisplayName}\nEating {Order?.DisplayName} {_drinkTimer:0.0}s",
		CustomerState.Leaving => $"{Person.DisplayName}\nLeaving ({(_paid ? "paid" : "unhappy")})",
		CustomerState.GoingToSeat => $"{Person.DisplayName}\nGoingToSeat {_seat}",
		CustomerState.WaitingForItem when _seat != null => $"{Person.DisplayName} wants {Order?.DisplayName}\nAt seat {_seat}, patience {_patience:0}s",
		_ => $"{Person.DisplayName} wants {Order?.DisplayName}\n{State}, patience {_patience:0}s",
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
		if (_starTimer > 0f)
			_starTimer -= dt;

		bool arrived = StepAlongPath(dt);

		switch (State)
		{
			case CustomerState.Queueing when arrived && Cell == _grid.OrderCell && _manager.IsFrontOfQueue(this):
				State = CustomerState.WantsToOrder;
				break;
			case CustomerState.WaitingForItem when _seat == null:
				// Ordered with nowhere to sit: move to a seat as soon as one is clean and free.
				TryTakeSeat();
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
		if (Order == null)
		{
			GD.PushWarning($"{Person.Id} has no order.");
			return;
		}

		switch (State)
		{
			case CustomerState.WantsToOrder:
				State = CustomerState.WaitingForItem;
				TryTakeSeat();
				break;
			case CustomerState.WaitingForItem when owner.HeldItem?.Id == Order.Id && (IsAtRegister || IsWaitingAtSeat):
				owner.HeldItem = null;
				Served();
				break;
		}
	}

	/// <summary>After ordering: leave the queue and go sit down to wait, if a clean seat is free.</summary>
	private void TryTakeSeat()
	{
		if (_manager.ReserveSeat(this) is not Vector2I seat)
			return;
		_seat = seat;
		_manager.LeaveQueue(this);
		WalkTo(seat);
	}

	private void Served()
	{
		float patienceLeft = PatienceLeft;
		bool atSeat = _seat != null;
		State = CustomerState.GoingToSeat; // no longer waiting, before anything recounts stock
		_manager.LeaveQueue(this);

		if (GameState.Instance?.RecordServiceSpeed(patienceLeft) == true)
			_starTimer = StarTime;

		if (OrderedFavourite)
		{
			GameState.Instance?.AddFriendship(Person.Id, _manager.FriendshipPerFavourite);
			_madeFriend = true;
		}

		Bounce();

		if (atSeat)
		{
			State = CustomerState.Drinking;
			_drinkTimer = DrinkTime;
			return;
		}

		_seat = _manager.ReserveSeat(this);
		if (_seat is Vector2I seat)
		{
			WalkTo(seat);
		}
		else
		{
			// No free seat: takeaway, so the plate comes straight back.
			GameState.Instance?.ReturnCleanDish();
			Leave(paid: true);
		}
	}

	/// <summary>A quick squash-and-stretch so a served customer visibly reacts.</summary>
	private void Bounce()
	{
		Scale = Vector2.One;
		var tween = CreateTween();
		tween.TweenProperty(this, "scale", new Vector2(1.35f, 0.75f), 0.07);
		tween.TweenProperty(this, "scale", new Vector2(0.85f, 1.25f), 0.08);
		tween.TweenProperty(this, "scale", Vector2.One, 0.45)
			.SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out);
	}

	/// <summary>Out of patience: step out of the queue and leave without paying.</summary>
	private void GiveUp()
	{
		_manager.LeaveQueue(this);
		if (_seat is Vector2I seat)
			_manager.ReleaseSeat(seat, dirty: false);
		_seat = null;
		GameState.Instance?.RecordGaveUp();
		if (Person.IsRegular)
			GameState.Instance?.AddFriendship(Person.Id, -_manager.FriendshipLostOnGiveUp);
		Leave(paid: false);
	}

	/// <summary>Frees the seat (leaving a dirty dish if they ate there) and heads for the door.
	/// A paying customer adds their order's price to the till.</summary>
	private void Leave(bool paid)
	{
		_paid = paid;
		if (paid && Order != null)
			GameState.Instance?.RecordSale(Order.Price);

		if (_seat is Vector2I seat)
			_manager.ReleaseSeat(seat, dirty: paid);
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
		DrawTextureRect(_icon, new Rect2(-28, -28, 56, 56), false, Person.Colour);

		var bubble = new Vector2(20, -24);
		switch (State)
		{
			case CustomerState.WantsToOrder:
				DrawCircle(bubble, 12, Palette.Text);
				DrawString(_font, bubble + new Vector2(-4, 7), "!", HorizontalAlignment.Left, -1, 20, Palette.Wall);
				break;
			case CustomerState.WaitingForItem when Order?.Icon != null:
				DrawCircle(bubble, 14, Palette.Text);
				DrawTextureRect(Order.Icon, new Rect2(bubble - new Vector2(10, 10), new Vector2(20, 20)), false, Palette.Wall);
				break;
			case CustomerState.Drinking when Order?.Icon != null:
				DrawTextureRect(Order.Icon, new Rect2(8, -4, 22, 22), false, Palette.Item);
				break;
		}

		if (State is CustomerState.Queueing or CustomerState.WantsToOrder or CustomerState.WaitingForItem)
			DrawPatienceBar();

		if (State == CustomerState.Leaving && !_paid)
			DrawUnhappyBubble(bubble);

		if (_madeFriend && State is CustomerState.GoingToSeat or CustomerState.Drinking)
			DrawHeart(new Vector2(-20, -26), 7f, Palette.Friendship);

		if (_starTimer > 0f)
		{
			// Fast service: a gold star floats up.
			float t = 1f - _starTimer / StarTime;
			var at = new Vector2(0, -40 - t * 20f);
			DrawStar(at, 11f, Palette.Wall);
			DrawStar(at, 8f, Palette.Money with { A = Mathf.Min(1f, _starTimer * 3f) });
		}

		if (State == CustomerState.Leaving && _paid && _popUpTimer > 0f && Order != null)
		{
			float rise = (1f - _popUpTimer / PopUpTime) * 24f;
			var at = new Vector2(-12, -30 - rise);
			string text = $"+{Order.Price}";
			DrawStringOutline(_font, at, text, HorizontalAlignment.Left, -1, 26, 6, Palette.Wall);
			DrawString(_font, at, text, HorizontalAlignment.Left, -1, 26, Palette.Money);
		}
	}

	private void DrawStar(Vector2 at, float r, Color colour) => DrawColoredPolygon(StarShape.Points(at, r), colour);

	private void DrawHeart(Vector2 at, float r, Color colour)
	{
		DrawCircle(at + new Vector2(-r * 0.5f, 0), r * 0.6f, colour);
		DrawCircle(at + new Vector2(r * 0.5f, 0), r * 0.6f, colour);
		DrawColoredPolygon(new[] { at + new Vector2(-r * 1.05f, r * 0.2f), at + new Vector2(r * 1.05f, r * 0.2f), at + new Vector2(0, r * 1.3f) }, colour);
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
