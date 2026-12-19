using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Kopitiam;

/// <summary>
/// Game-wide state that outlives any one scene. Registered as the GameState autoload,
/// so it is always at /root/GameState; use GameState.Instance from code.
/// Holds money, the day number, unlocked recipes, today's menu,
/// friendship with each townsperson, today's tallies, and the chapter's progress.
/// </summary>
public partial class GameState : Node
{
	public static GameState Instance { get; private set; }

	/// <summary>A full friendship meter.</summary>
	public const int MaxFriendship = 100;

	[Signal] public delegate void MoneyChangedEventHandler(int money);
	[Signal] public delegate void FriendshipChangedEventHandler(string personId, int value);
	[Signal] public delegate void DayChangedEventHandler(int day);
	[Signal] public delegate void RecipeUnlockedEventHandler(string recipeId, string personId);

	/// <summary>Every tuning number, loaded from data/balance.tres.</summary>
	public BalanceData Balance { get; private set; }

	public int Money { get; private set; }
	public int Day { get; private set; } = 1;

	/// <summary>What happened today. Replaced at the start of each day.</summary>
	public DayStats Today { get; private set; } = new();

	/// <summary>Dishes chosen on the preparation screen for today. Customers only order these.</summary>
	public List<ItemData> TodayMenu { get; } = new();

	/// <summary>The named regulars, registered by the CustomerManager. Used for recipe rewards and objectives.</summary>
	public IReadOnlyList<TownspersonData> Townsfolk => _townsfolk;

	/// <summary>Real seconds since the chapter started, for timing a play-through.</summary>
	public double PlaySeconds => (Time.GetTicksMsec() - _startMsec) / 1000.0;

	private readonly Dictionary<string, int> _friendship = new();
	private readonly HashSet<string> _unlocked = new();
	private readonly List<TownspersonData> _townsfolk = new();
	private ulong _startMsec;

	public override void _EnterTree()
	{
		Instance = this;
		Balance = ResourceLoader.Exists(BalanceData.Path) ? GD.Load<BalanceData>(BalanceData.Path) : new BalanceData();
		_startMsec = Time.GetTicksMsec();
	}

	public override void _ExitTree()
	{
		if (Instance == this)
			Instance = null;
	}

	/// <summary>Back to day 1 with nothing earned or learned, for "Play again".</summary>
	public void ResetChapter()
	{
		Money = 0;
		Day = 1;
		Today = new DayStats();
		TodayMenu.Clear();
		_friendship.Clear();
		_unlocked.Clear();
		_townsfolk.Clear();
		_startMsec = Time.GetTicksMsec();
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
		CheckRewards();
	}

	public bool IsUnlocked(RecipeData recipe) => recipe != null && _unlocked.Contains(recipe.Id);

	/// <summary>Marks a recipe as known from the start, without any announcement.</summary>
	public void UnlockQuietly(RecipeData recipe)
	{
		if (recipe != null)
			_unlocked.Add(recipe.Id);
	}

	/// <summary>Called by the CustomerManager so rewards and objectives know who the regulars are.</summary>
	public void SetTownsfolk(IEnumerable<TownspersonData> people)
	{
		_townsfolk.Clear();
		_townsfolk.AddRange(people.Where(p => p != null && p.IsRegular));
	}

	/// <summary>True once this person's friendship reaches the reward threshold.</summary>
	public bool RewardEarned(TownspersonData person) => GetFriendship(person.Id) >= Balance.RewardFriendship;

	/// <summary>The first regular whose reward recipe is still locked, or null once all are unlocked.</summary>
	public TownspersonData NextRewardGiver =>
		_townsfolk.FirstOrDefault(p => p.RewardRecipe != null && !IsUnlocked(p.RewardRecipe));

	private void CheckRewards()
	{
		foreach (var person in _townsfolk)
		{
			var recipe = person.RewardRecipe;
			if (recipe == null || IsUnlocked(recipe) || !RewardEarned(person))
				continue;
			_unlocked.Add(recipe.Id);
			Today.Unlocks.Add((recipe, person));
			EmitSignal(SignalName.RecipeUnlocked, recipe.Id, person.Id);
		}
	}

	/// <summary>Enough saved for a helper.</summary>
	public bool CanAffordHire => Money >= Balance.HireCost;

	/// <summary>The chapter ends once a hire is affordable and today the queue overflowed.</summary>
	public bool ChapterComplete => CanAffordHire && Today.TurnedAway >= Balance.OverflowTurnedAway;

	/// <summary>The one goal to show the player right now.</summary>
	public string ObjectiveText
	{
		get
		{
			var giver = NextRewardGiver;
			if (giver != null)
			{
				int friendship = GetFriendship(giver.Id);
				if (friendship < Balance.RewardFriendship)
					return $"Win over {giver.DisplayName}: serve their favourite ({friendship}/{Balance.RewardFriendship} friendship)";
			}
			if (!CanAffordHire)
				return $"Save for a hire ({Money}/{Balance.HireCost} coins)";
			return "You can afford help. Keep serving as the crowds grow";
		}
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

	/// <summary>Recipes unlocked today and who shared them.</summary>
	public readonly List<(RecipeData Recipe, TownspersonData From)> Unlocks = new();

	public int Lost => GaveUp + TurnedAway;
}
