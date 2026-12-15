using System.Collections.Generic;
using Godot;

namespace Kopitiam;

/// <summary>
/// Spawns customers at the door, keeps the queue in front of the counter in order,
/// and hands out seats. Customers are added as children, so this node should sit
/// at the grid's origin (a direct child of CafeGrid with no offset).
/// </summary>
[GlobalClass]
public partial class CustomerManager : Node2D
{
	/// <summary>Who can visit. One is picked at random for each new customer.</summary>
	[Export] public Godot.Collections.Array<TownspersonData> Townspeople { get; set; } = new();

	[Export] public float FirstSpawnDelay { get; set; } = 1f;
	[Export] public float MinSpawnDelay { get; set; } = 5f;
	[Export] public float MaxSpawnDelay { get; set; } = 10f;

	/// <summary>Most customers in the café at once. Also capped by seats and queue space.</summary>
	[Export] public int MaxCustomers { get; set; } = 3;

	public CafeGrid Grid { get; private set; }

	private readonly List<Customer> _queue = new();
	private readonly List<Vector2I> _queueCells = new();
	private readonly Dictionary<Vector2I, Customer> _takenSeats = new();
	private float _spawnTimer;

	public override void _Ready()
	{
		Grid = GetParent<CafeGrid>();
		_spawnTimer = FirstSpawnDelay;

		// The queue runs straight down from the order spot for as long as there is floor.
		var cell = Grid.OrderCell;
		while (Grid.KindAt(cell) is TileKind.OrderSpot or TileKind.Floor)
		{
			_queueCells.Add(cell);
			cell += Vector2I.Down;
		}
	}

	public override void _Process(double delta)
	{
		if (Townspeople.Count == 0)
			return;

		_spawnTimer -= (float)delta;
		if (_spawnTimer > 0f)
			return;

		_spawnTimer = (float)GD.RandRange(MinSpawnDelay, MaxSpawnDelay);
		if (HasRoom())
			Spawn(Townspeople[GD.RandRange(0, Townspeople.Count - 1)]);
	}

	private bool HasRoom()
	{
		int limit = Mathf.Min(MaxCustomers, Grid.SeatCells.Count);
		return GetChildCount() < limit && _queue.Count < _queueCells.Count;
	}

	public Customer Spawn(TownspersonData person)
	{
		var customer = new Customer { Name = $"Customer_{person.Id}" };
		customer.Setup(this, person);
		AddChild(customer, forceReadableName: true);
		_queue.Add(customer);
		customer.SetQueueCell(_queueCells[_queue.Count - 1]);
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
}
