using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Kopitiam;

/// <summary>
/// Sends customers in through the door in waves, keeps the queue in front of the counter in order,
/// and hands out seats. Most customers are one-off travellers made from the Traveller template;
/// some are named townsfolk. Customers are added as children, so this node should sit
/// at the grid's origin (a direct child of CafeGrid with no offset).
/// DayClock opens and closes the doors; nobody new arrives while they are closed.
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

	/// <summary>Chance that a new arrival is a townsperson (if one is free) rather than a traveller.</summary>
	[Export(PropertyHint.Range, "0,1,0.05")] public float TownsfolkChance { get; set; } = 0.3f;

	/// <summary>Chance that a townsperson orders their favourite instead of something random.</summary>
	[Export(PropertyHint.Range, "0,1,0.05")] public float FavouriteChance { get; set; } = 0.75f;

	/// <summary>Everything that can be ordered. Travellers pick from this at random.</summary>
	[Export] public Godot.Collections.Array<ItemData> Menu { get; set; } = new();

	[ExportGroup("Waves")]
	[Export] public float FirstWaveDelay { get; set; } = 2f;

	/// <summary>Seconds from the start of one wave to the start of the next.</summary>
	[Export] public float MinWaveGap { get; set; } = 20f;
	[Export] public float MaxWaveGap { get; set; } = 30f;

	[Export] public int MinWaveSize { get; set; } = 2;
	[Export] public int MaxWaveSize { get; set; } = 4;

	/// <summary>Added to both wave sizes for each day after the first, so days get busier.</summary>
	[Export] public float WaveGrowthPerDay { get; set; } = 0.5f;

	/// <summary>Seconds between customers within one wave.</summary>
	[Export] public float ArrivalGap { get; set; } = 1.2f;

	[ExportGroup("Friendship")]
	[Export] public int FriendshipPerFavourite { get; set; } = 10;
	[Export] public int FriendshipLostOnGiveUp { get; set; } = 5;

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
	private float _waveTimer;
	private float _arrivalTimer;
	private int _pendingArrivals;
	private int _day = 1;
	private float _turnAwayFlash;
	private Font _font;

	public override void _Ready()
	{
		Grid = GetParent<CafeGrid>();
		_font = GD.Load<Font>("res://assets/fonts/Fredoka-VariableFont_wdth,wght.ttf");
		BuildQueueCells();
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
		_day = day;
		DoorsOpen = true;
		_waveTimer = FirstWaveDelay;
		_pendingArrivals = 0;
	}

	/// <summary>No new arrivals. Anyone already inside stays until they are done or give up.</summary>
	public void CloseDoors()
	{
		DoorsOpen = false;
		_pendingArrivals = 0;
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
			_waveTimer = (float)GD.RandRange(MinWaveGap, MaxWaveGap);
			float growth = WaveGrowthPerDay * (_day - 1);
			int size = GD.RandRange(Mathf.RoundToInt(MinWaveSize + growth), Mathf.RoundToInt(MaxWaveSize + growth));
			_pendingArrivals += size;
		}

		if (_pendingArrivals == 0)
			return;

		_arrivalTimer -= dt;
		if (_arrivalTimer > 0f)
			return;

		_arrivalTimer = ArrivalGap;
		_pendingArrivals--;
		Arrive();
	}

	/// <summary>One customer reaches the door: they come in if there is space in the queue, otherwise they leave.</summary>
	private void Arrive()
	{
		if (_queue.Count >= _queueCells.Count)
		{
			GameState.Instance?.RecordTurnedAway();
			_turnAwayFlash = TurnAwayFlashTime;
			EmitSignal(SignalName.QueueChanged, _queue.Count, _queueCells.Count);
			return;
		}

		var (person, order) = PickVisitor();
		if (person == null || order == null)
			return;
		Spawn(person, order);
	}

	private (TownspersonData, ItemData) PickVisitor()
	{
		var present = GetChildren().OfType<Customer>().Select(c => c.Person.Id).ToHashSet();
		var free = Townsfolk.Where(t => t != null && !present.Contains(t.Id)).ToList();

		if (free.Count > 0 && (Traveller == null || GD.Randf() < TownsfolkChance))
		{
			var regular = free[GD.RandRange(0, free.Count - 1)];
			bool favourite = regular.FavouriteItem != null && (Menu.Count == 0 || GD.Randf() < FavouriteChance);
			return (regular, favourite ? regular.FavouriteItem : RandomMenuItem());
		}

		if (Traveller == null)
			return (null, null);

		var traveller = (TownspersonData)Traveller.Duplicate();
		traveller.Patience *= (float)GD.RandRange(0.8, 1.2);
		return (traveller, Traveller.FavouriteItem ?? RandomMenuItem());
	}

	private ItemData RandomMenuItem() => Menu.Count == 0 ? null : Menu[GD.RandRange(0, Menu.Count - 1)];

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
			if (_takenSeats.ContainsKey(seat))
				continue;
			_takenSeats[seat] = customer;
			return seat;
		}
		return null;
	}

	public void ReleaseSeat(Vector2I seat) => _takenSeats.Remove(seat);

	/// <summary>Flashes "Full!" at the door when someone is turned away.</summary>
	public override void _Draw()
	{
		if (_turnAwayFlash <= 0f)
			return;

		var at = Grid.CellToLocal(Grid.DoorCell) + new Vector2(-24, 10 - (1f - _turnAwayFlash / TurnAwayFlashTime) * 16f);
		DrawStringOutline(_font, at, "Full!", HorizontalAlignment.Left, -1, 22, 6, Palette.Wall);
		DrawString(_font, at, "Full!", HorizontalAlignment.Left, -1, 22, Palette.PatienceBad);
	}
}
