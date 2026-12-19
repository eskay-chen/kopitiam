using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Kopitiam;

/// <summary>
/// Sends customers in through the door in waves, keeps the queue in front of the cash register in order,
/// and hands out seats. A seat someone ate at keeps a dirty dish on it (drawn here) until the owner
/// faces it with empty hands to clear it; dirty seats can't be sat at and stay dirty overnight.
/// Facing a seat with someone waiting at it serves them. Regulars only come on their VisitDays. Most customers are one-off travellers made from the Traveller template;
/// some are named townsfolk. Customers are added as children, so this node should sit
/// at the grid's origin (a direct child of CafeGrid with no offset).
/// DayClock opens and closes the doors; nobody new arrives while they are closed.
/// Orders come from today's menu (GameState.TodayMenu), but only dishes there are still ingredients for
/// (see Kitchen); if nothing on the menu can be made, the customer leaves at the door ("Sold out!").
/// How many come depends on the rating when the doors open (GameState.ArrivalsPerHour): a 0-star
/// grand opening brings a trickle of single visitors, a well-rated café a steady stream of groups.
/// Tuning numbers come from BalanceData.
/// </summary>
[GlobalClass]
public partial class CustomerManager : Node2D
{
	/// <summary>Fired whenever someone joins or leaves the queue, or is turned away.</summary>
	[Signal] public delegate void QueueChangedEventHandler(int length, int capacity);

	[ExportGroup("Who visits")]
	/// <summary>Named regulars. Each can be in the café only once at a time.</summary>
	[Export] public Godot.Collections.Array<TownspersonData> Townsfolk { get; set; } = new();

	/// <summary>Template for one-off travellers. Each traveller gets a copy with slightly varied patience.</summary>
	[Export] public TownspersonData Traveller { get; set; }

	/// <summary>What clearing a seat puts in the owner's hands.</summary>
	[Export] public ItemData DirtyDish { get; set; }

	private static BalanceData Balance => GameState.Instance?.Balance ?? _defaultBalance;
	private static readonly BalanceData _defaultBalance = new();

	/// <summary>Dishes customers can order today.</summary>
	private List<ItemData> Menu => GameState.Instance?.TodayMenu ?? new List<ItemData>();

	public int FriendshipPerFavourite => Balance.FriendshipPerFavourite;
	public int FriendshipLostOnGiveUp => Balance.FriendshipLostOnGiveUp;

	public CafeGrid Grid { get; private set; }
	public bool DoorsOpen { get; private set; }
	public int QueueLength => _queue.Count;
	public int QueueCapacity => _queueCells.Count;

	/// <summary>Customers still inside, including those walking out.</summary>
	public int CustomerCount => GetChildren().OfType<Customer>().Count(c => !c.IsQueuedForDeletion());

	/// <summary>True when the doors are shut and everyone has gone home.</summary>
	public bool IsEmpty => !DoorsOpen && _pendingArrivals == 0 && CustomerCount == 0;

	private const float TurnAwayFlashTime = 1.2f;

	private readonly List<Customer> _queue = new();
	private readonly List<Vector2I> _queueCells = new();
	private readonly Dictionary<Vector2I, Customer> _takenSeats = new();
	private readonly HashSet<Vector2I> _dirtySeats = new();
	private float _waveTimer;
	private float _arrivalTimer;
	private int _pendingArrivals;
	private float _dayRating;
	private float _turnAwayFlash;
	private string _turnAwayText = "Full!";
	private Font _font;

	public override void _Ready()
	{
		Grid = GetParent<CafeGrid>();
		_font = GD.Load<Font>("res://assets/fonts/Fredoka-VariableFont_wdth,wght.ttf");
		BuildQueueCells();
		GameState.Instance?.SetTownsfolk(Townsfolk);
		foreach (var seat in Grid.SeatCells)
			Grid.SetInteractable(seat, new SeatSpot(this, seat));
	}

	/// <summary>
	/// The queue runs down from the order spot, then turns left, then up, for as long as there is free floor,
	/// so a long queue snakes along the wall instead of stopping at the room's edge.
	/// </summary>
	private void BuildQueueCells()
	{
		var cell = Grid.OrderCell;
		_queueCells.Add(cell);
		foreach (var dir in new[] { Vector2I.Down, Vector2I.Left, Vector2I.Up })
		{
			while (Grid.KindAt(cell + dir) == TileKind.Floor && !_queueCells.Contains(cell + dir))
			{
				cell += dir;
				_queueCells.Add(cell);
			}
		}
	}

	/// <summary>Starts sending customers for the given day.</summary>
	public void OpenDoors(int day)
	{
		DoorsOpen = true;
		_waveTimer = Balance.FirstWaveDelay;
		_dayRating = GameState.Instance?.Rating ?? 0f;
		_pendingArrivals = 0;
	}

	/// <summary>No new arrivals. Anyone already inside stays until they are done or give up.</summary>
	public void CloseDoors()
	{
		DoorsOpen = false;
		_pendingArrivals = 0;
	}

	/// <summary>Removes everyone at once, without counting them as served or lost. Used to end a day early.</summary>
	public void SendEveryoneHome()
	{
		_pendingArrivals = 0;
		_queue.Clear();
		_takenSeats.Clear();
		foreach (var customer in GetChildren().OfType<Customer>())
			customer.QueueFree();
		EmitSignal(SignalName.QueueChanged, 0, _queueCells.Count);
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;

		if (_turnAwayFlash > 0f)
		{
			_turnAwayFlash -= dt;
			QueueRedraw();
		}

		if (!DoorsOpen)
			return;

		_waveTimer -= dt;
		if (_waveTimer <= 0f)
		{
			var b = Balance;
			var state = GameState.Instance;
			int size = GD.RandRange(1, state?.MaxGroupSize(_dayRating) ?? 1);
			float perHour = state?.ArrivalsPerHour(_dayRating) ?? 1f;
			// Time until the next group, so that on average perHour people arrive each in-game hour.
			_waveTimer = size / perHour * b.RealSecondsPerHour * (float)GD.RandRange(0.5, 1.5);
			_pendingArrivals += size;
		}

		if (_pendingArrivals == 0)
			return;

		_arrivalTimer -= dt;
		if (_arrivalTimer > 0f)
			return;

		_arrivalTimer = Balance.ArrivalGap;
		_pendingArrivals--;
		Arrive();
	}

	/// <summary>One customer reaches the door: they come in if there is space in the queue, otherwise they leave.</summary>
	private void Arrive()
	{
		if (_queue.Count >= _queueCells.Count)
		{
			GameState.Instance?.RecordTurnedAway();
			FlashAtDoor("Full!");
			EmitSignal(SignalName.QueueChanged, _queue.Count, _queueCells.Count);
			return;
		}

		var (person, order) = PickVisitor();
		if (person == null)
			return;
		if (order == null)
		{
			// Nothing on the menu is left in stock.
			GameState.Instance?.RecordSoldOut();
			FlashAtDoor("Sold out!");
			return;
		}
		Spawn(person, order);
	}

	private void FlashAtDoor(string text)
	{
		_turnAwayText = text;
		_turnAwayFlash = TurnAwayFlashTime;
	}

	/// <summary>Today's menu dishes that still have enough ingredients for one more order.</summary>
	public List<ItemData> AvailableDishes()
	{
		var free = Kitchen.FreeStock(GetTree());
		return Menu.Where(d => Kitchen.PortionsLeft(free, d) > 0).ToList();
	}

	/// <summary>Who arrives and what they order. The order is null if nothing on the menu can be made.</summary>
	private (TownspersonData, ItemData) PickVisitor()
	{
		var available = AvailableDishes();
		var present = GetChildren().OfType<Customer>().Select(c => c.Person.Id).ToHashSet();
		int weekday = GameState.Instance?.Weekday ?? 0;
		var free = Townsfolk.Where(t => t != null && !present.Contains(t.Id) && t.VisitsOn(weekday)).ToList();

		if (free.Count > 0 && (Traveller == null || GD.Randf() < Balance.TownsfolkChance))
		{
			var regular = free[GD.RandRange(0, free.Count - 1)];
			// A regular only asks for their favourite if it is on today's menu and in stock.
			bool onMenu = regular.FavouriteItem != null && available.Exists(i => i.Id == regular.FavouriteItem.Id);
			bool favourite = onMenu && GD.Randf() < Balance.FavouriteChance;
			return (regular, favourite ? regular.FavouriteItem : RandomItem(available));
		}

		if (Traveller == null)
			return (null, null);

		var traveller = (TownspersonData)Traveller.Duplicate();
		traveller.Patience *= (float)GD.RandRange(0.8, 1.2);
		return (traveller, RandomItem(available));
	}

	private static ItemData RandomItem(List<ItemData> items) => items.Count == 0 ? null : items[GD.RandRange(0, items.Count - 1)];

	public Customer Spawn(TownspersonData person, ItemData order)
	{
		var customer = new Customer { Name = $"Customer_{person.Id}" };
		customer.Setup(this, person, order);
		AddChild(customer, forceReadableName: true);
		_queue.Add(customer);
		customer.SetQueueCell(_queueCells[_queue.Count - 1]);
		EmitSignal(SignalName.QueueChanged, _queue.Count, _queueCells.Count);
		return customer;
	}

	public bool IsFrontOfQueue(Customer customer) => _queue.Count > 0 && _queue[0] == customer;

	/// <summary>The customer standing at the register, if any: ordering, or waiting there with no seat.</summary>
	public Customer CustomerAtRegister =>
		_queue.Count > 0 && _queue[0].IsAtRegister ? _queue[0] : null;

	/// <summary>Seats with a dirty dish left on them.</summary>
	public int DirtySeatCount => _dirtySeats.Count;

	public bool IsSeatDirty(Vector2I seat) => _dirtySeats.Contains(seat);

	/// <summary>Removes a customer from the queue and moves everyone behind them up.</summary>
	public void LeaveQueue(Customer customer)
	{
		if (!_queue.Remove(customer))
			return;
		for (int i = 0; i < _queue.Count; i++)
			_queue[i].SetQueueCell(_queueCells[i]);
		EmitSignal(SignalName.QueueChanged, _queue.Count, _queueCells.Count);
	}

	/// <summary>A free seat for this customer, or null if every seat is taken.</summary>
	public Vector2I? ReserveSeat(Customer customer)
	{
		foreach (var seat in Grid.SeatCells)
		{
			if (_takenSeats.ContainsKey(seat) || _dirtySeats.Contains(seat))
				continue;
			_takenSeats[seat] = customer;
			return seat;
		}
		return null;
	}

	/// <summary>Frees a seat. If someone ate there it keeps a dirty dish until cleared.</summary>
	public void ReleaseSeat(Vector2I seat, bool dirty)
	{
		_takenSeats.Remove(seat);
		if (dirty)
			_dirtySeats.Add(seat);
		QueueRedraw();
	}

	/// <summary>The owner faces a seat: serve whoever is waiting there, or clear its dirty dish.</summary>
	private void UseSeat(Vector2I seat, CafeOwner owner)
	{
		if (_takenSeats.TryGetValue(seat, out var customer) && IsInstanceValid(customer))
		{
			customer.Interact(owner);
			return;
		}
		if (_dirtySeats.Contains(seat) && owner.HeldItem == null && DirtyDish != null)
		{
			_dirtySeats.Remove(seat);
			owner.HeldItem = DirtyDish;
			QueueRedraw();
		}
	}

	/// <summary>What the owner uses when facing a seat. Seats are tiles, not nodes, so this stands in for them.</summary>
	private sealed class SeatSpot : IInteractable
	{
		private readonly CustomerManager _manager;
		private readonly Vector2I _seat;
		public SeatSpot(CustomerManager manager, Vector2I seat) { _manager = manager; _seat = seat; }
		public void Interact(CafeOwner owner) => _manager.UseSeat(_seat, owner);
	}

	/// <summary>Flashes "Full!" or "Sold out!" at the door when someone is turned away.</summary>
	public override void _Draw()
	{
		if (DirtyDish?.Icon != null)
		{
			foreach (var seat in _dirtySeats)
			{
				var centre = Grid.CellToLocal(seat);
				DrawCircle(centre + new Vector2(0, -2), 17, Palette.Wall with { A = 0.7f });
				DrawTextureRect(DirtyDish.Icon, new Rect2(centre - new Vector2(14, 16), new Vector2(28, 28)), false, Palette.Item);
			}
		}

		if (_turnAwayFlash <= 0f)
			return;

		var size = _font.GetStringSize(_turnAwayText, HorizontalAlignment.Left, -1, 22);
		var at = Grid.CellToLocal(Grid.DoorCell) + new Vector2(-size.X / 2f, 10 - (1f - _turnAwayFlash / TurnAwayFlashTime) * 16f);
		DrawStringOutline(_font, at, _turnAwayText, HorizontalAlignment.Left, -1, 22, 6, Palette.Wall);
		DrawString(_font, at, _turnAwayText, HorizontalAlignment.Left, -1, 22, Palette.PatienceBad);
	}
}
