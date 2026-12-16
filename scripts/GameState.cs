using System.Collections.Generic;
using Godot;

namespace Kopitiam;

/// <summary>
/// Game-wide state that outlives any one scene. Registered as the GameState autoload,
/// so it is always at /root/GameState; use GameState.Instance from code.
/// Holds money, the day number, friendship with each townsperson, and today's tallies.
/// </summary>
public partial class GameState : Node
{
	public static GameState Instance { get; private set; }

	/// <summary>A full friendship meter.</summary>
	public const int MaxFriendship = 100;

	[Signal] public delegate void MoneyChangedEventHandler(int money);
	[Signal] public delegate void FriendshipChangedEventHandler(string personId, int value);
	[Signal] public delegate void DayChangedEventHandler(int day);

	public int Money { get; private set; }
	public int Day { get; private set; } = 1;

	/// <summary>What happened today. Replaced at the start of each day.</summary>
	public DayStats Today { get; private set; } = new();

	private readonly Dictionary<string, int> _friendship = new();

	public override void _EnterTree() => Instance = this;

	public override void _ExitTree()
	{
		if (Instance == this)
			Instance = null;
	}

	public void AddMoney(int amount)
	{
		if (amount == 0)
			return;
		Money += amount;
		EmitSignal(SignalName.MoneyChanged, Money);
	}

	/// <summary>A customer paid for their order.</summary>
	public void RecordSale(int price)
	{
		Today.Served++;
		Today.Earnings += price;
		AddMoney(price);
	}

	/// <summary>A customer ran out of patience and left without paying.</summary>
	public void RecordGaveUp() => Today.GaveUp++;

	/// <summary>A customer found the queue full and went somewhere else.</summary>
	public void RecordTurnedAway() => Today.TurnedAway++;

	public int GetFriendship(string personId) => _friendship.GetValueOrDefault(personId);

	/// <summary>Changes friendship, kept between 0 and MaxFriendship, and notes the change in today's tallies.</summary>
	public void AddFriendship(string personId, int amount)
	{
		int before = GetFriendship(personId);
		int after = Mathf.Clamp(before + amount, 0, MaxFriendship);
		if (after == before)
			return;

		_friendship[personId] = after;
		Today.FriendshipChange[personId] = Today.FriendshipChange.GetValueOrDefault(personId) + (after - before);
		EmitSignal(SignalName.FriendshipChanged, personId, after);
	}

	/// <summary>Moves on to the next day with fresh tallies. Money and friendship carry over.</summary>
	public void StartNextDay()
	{
		Day++;
		Today = new DayStats();
		EmitSignal(SignalName.DayChanged, Day);
	}
}

/// <summary>Tallies for one day of service, shown on the end-of-day summary.</summary>
public class DayStats
{
	public int Earnings;
	public int Served;

	/// <summary>Left the queue because they waited too long.</summary>
	public int GaveUp;

	/// <summary>Arrived to a full queue and never came in.</summary>
	public int TurnedAway;

	/// <summary>Net friendship change today, by townsperson id.</summary>
	public readonly Dictionary<string, int> FriendshipChange = new();

	public int Lost => GaveUp + TurnedAway;
}
