using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Kopitiam;

/// <summary>
/// Game-wide state that outlives any one scene. Registered as the GameState autoload,
/// so it is always at /root/GameState; use GameState.Instance from code.
/// Holds money, the day number, ingredient stock, the rating, known and unlocked recipes, today's menu,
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
	[Signal] public delegate void StockChangedEventHandler(string ingredientId, int count);
	[Signal] public delegate void RatingChangedEventHandler(float rating, float change);
	[Signal] public delegate void DishesChangedEventHandler(int clean);

	/// <summary>Every tuning number, loaded from data/balance.tres.</summary>
	public BalanceData Balance { get; private set; }

	public int Money { get; private set; }
	public int Day { get; private set; } = 1;

	/// <summary>Stars from 0 to Balance.MaxRating. Fast service raises it, customers giving up lower it.</summary>
	public float Rating { get; private set; }

	/// <summary>Clean plates and cups ready to serve on.</summary>
	public int CleanDishes { get; private set; }

	public static readonly string[] WeekdayNames = { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };

	/// <summary>0 for Monday to 6 for Sunday. Day 1 is a Monday.</summary>
	public int Weekday => (Day - 1) % 7;

	public string WeekdayName => WeekdayNames[Weekday];

	/// <summary>What happened today. Replaced at the start of each day.</summary>
	public DayStats Today { get; private set; } = new();


	/// <summary>Dishes chosen on the preparation screen for today. Customers only order these.</summary>
	public List<ItemData> TodayMenu { get; } = new();

	/// <summary>The named regulars, registered by the CustomerManager. Used for recipe rewards and objectives.</summary>
	public IReadOnlyList<TownspersonData> Townsfolk => _townsfolk;

	/// <summary>Every ingredient with a shelf in the café, in the order the shelves registered.</summary>
	public IReadOnlyList<IngredientData> Ingredients => _ingredients;

	/// <summary>Every recipe some station can make, registered by the stations.</summary>
	public IReadOnlyList<RecipeData> Recipes => _recipes;

	/// <summary>Real seconds since the chapter started, for timing a play-through.</summary>
	public double PlaySeconds => (Time.GetTicksMsec() - _startMsec) / 1000.0;

	private readonly Dictionary<string, int> _friendship = new();
	private readonly HashSet<string> _unlocked = new();
	private readonly List<TownspersonData> _townsfolk = new();
	private readonly Dictionary<string, int> _stock = new();
	private readonly List<IngredientData> _ingredients = new();
	private readonly List<RecipeData> _recipes = new();
	private ulong _startMsec;

	public override void _EnterTree()
	{
		Instance = this;
		Balance = ResourceLoader.Exists(BalanceData.Path) ? GD.Load<BalanceData>(BalanceData.Path) : new BalanceData();
		_startMsec = Time.GetTicksMsec();
		Rating = Balance.StartingRating;
		CleanDishes = Balance.StartingDishes;
		Today.StartRating = Rating;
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
		_stock.Clear();
		_ingredients.Clear();
		_recipes.Clear();
		Rating = Balance.StartingRating;
		CleanDishes = Balance.StartingDishes;
		Today.StartRating = Rating;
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

	/// <summary>
	/// A customer got their order with this much patience left (0 to 1). Fast service raises the rating;
	/// anything slower leaves it as it is. Returns true if it counted as fast.
	/// </summary>
	public bool RecordServiceSpeed(float patienceLeft)
	{
		if (patienceLeft < Balance.FastServicePatience)
			return false;
		Today.FastServed++;
		ChangeRating(Balance.RatingPerFastService);
		return true;
	}

	/// <summary>A customer ran out of patience and left without paying. Costs rating.</summary>
	public void RecordGaveUp()
	{
		Today.GaveUp++;
		ChangeRating(-Balance.RatingLostOnGiveUp);
	}

	/// <summary>A customer came in but nothing on the menu was left in stock.</summary>
	public void RecordSoldOut() => Today.SoldOut++;

	private void ChangeRating(float amount)
	{
		float before = Rating;
		Rating = Mathf.Clamp(Rating + amount, 0f, Balance.MaxRating);
		if (Mathf.IsEqualApprox(before, Rating))
			return;
		Today.RatingChange += Rating - before;
		EmitSignal(SignalName.RatingChanged, Rating, Rating - before);
	}

	/// <summary>Customers per in-game hour at this rating. Word of mouth: more stars, more people.</summary>
	public float ArrivalsPerHour(float rating) =>
		Mathf.Max(0.1f, Balance.BaseArrivalsPerHour + Balance.ArrivalsPerHourPerStar * rating);

	/// <summary>Roughly how many customers a day brings at this rating.</summary>
	public int ExpectedCustomers(float rating) =>
		Mathf.RoundToInt(ArrivalsPerHour(rating) * Mathf.Max(0f, Balance.CloseHour - Balance.OpenHour));

	/// <summary>The largest group that walks in together at this rating.</summary>
	public int MaxGroupSize(float rating) =>
		1 + Mathf.FloorToInt(rating / Mathf.Max(Balance.StarsPerExtraInGroup, 0.01f));

	// ---- Ingredients and stock ----

	/// <summary>Called by each shelf. The first time an ingredient is seen it gets its starting stock.</summary>
	public void RegisterIngredient(IngredientData ingredient)
	{
		if (ingredient == null || _ingredients.Exists(i => i.Id == ingredient.Id))
			return;
		_ingredients.Add(ingredient);
		_stock.TryAdd(ingredient.Id, ingredient.StartingStock);
	}

	public int GetStock(string ingredientId) => _stock.GetValueOrDefault(ingredientId);

	/// <summary>Takes one unit off the shelf. False if there is none left.
	/// The first time a shelf empties each day, the time is noted for the summary.</summary>
	public bool TakeIngredient(IngredientData ingredient)
	{
		int count = GetStock(ingredient.Id);
		if (count <= 0)
			return false;
		SetStock(ingredient.Id, count - 1);
		if (count == 1 && !Today.RanOut.ContainsKey(ingredient.Id))
			Today.RanOut[ingredient.Id] = DayClock.Instance?.TimeText ?? "";
		return true;
	}

	/// <summary>Puts one unit back on the shelf.</summary>
	public void ReturnIngredient(IngredientData ingredient) => SetStock(ingredient.Id, GetStock(ingredient.Id) + 1);

	public bool CanAfford(int cost) => Money >= cost;

	/// <summary>Buys units at the market. False (and nothing bought) if there isn't enough money.</summary>
	public bool BuyIngredient(IngredientData ingredient, int units)
	{
		int cost = ingredient.Cost * units;
		if (units <= 0 || !CanAfford(cost))
			return false;
		AddMoney(-cost);
		Today.Spent += cost;
		SetStock(ingredient.Id, GetStock(ingredient.Id) + units);
		return true;
	}

	private void SetStock(string id, int count)
	{
		_stock[id] = count;
		EmitSignal(SignalName.StockChanged, id, count);
	}

	// ---- Dishes ----

	/// <summary>Uses a clean plate or cup to serve a dish on. False if there are none.</summary>
	public bool TakeCleanDish()
	{
		if (CleanDishes <= 0)
			return false;
		CleanDishes--;
		EmitSignal(SignalName.DishesChanged, CleanDishes);
		return true;
	}

	/// <summary>A dish was washed, or a takeaway customer didn't need one.</summary>
	public void ReturnCleanDish()
	{
		CleanDishes++;
		EmitSignal(SignalName.DishesChanged, CleanDishes);
	}

	// ---- Recipes ----

	/// <summary>Called by each station for the recipes it makes.</summary>
	public void RegisterRecipe(RecipeData recipe)
	{
		if (recipe != null && !_recipes.Exists(r => r.Id == recipe.Id))
			_recipes.Add(recipe);
	}

	/// <summary>A recipe that makes this item, preferring an unlocked one. Null for raw ingredients.</summary>
	public RecipeData RecipeFor(ItemData item)
	{
		if (item == null || item is IngredientData)
			return null;
		return _recipes.FirstOrDefault(r => r.Output?.Id == item.Id && IsUnlocked(r))
			?? _recipes.FirstOrDefault(r => r.Output?.Id == item.Id);
	}

	/// <summary>The raw ingredients behind one of this item, by ingredient id: a sandwich is 1 bread, 1 ham, 1 cheese.</summary>
	public Dictionary<string, int> RawNeeds(ItemData item)
	{
		var needs = new Dictionary<string, int>();
		AddRawNeeds(item, 1, needs, 0);
		return needs;
	}

	private void AddRawNeeds(ItemData item, int times, Dictionary<string, int> needs, int depth)
	{
		if (item == null || depth > 8)
			return;
		if (item is IngredientData)
		{
			needs[item.Id] = needs.GetValueOrDefault(item.Id) + times;
			return;
		}
		var recipe = RecipeFor(item);
		if (recipe == null)
			return;
		foreach (var input in recipe.Inputs)
			AddRawNeeds(input, times, needs, depth + 1);
	}

	/// <summary>True if this item is on today's menu or goes into something that is.</summary>
	public bool IsNeededToday(ItemData item) => IsNeededToday(item, 0);

	private bool IsNeededToday(ItemData item, int depth)
	{
		if (item == null || depth > 8)
			return false;
		if (TodayMenu.Exists(i => i.Id == item.Id))
			return true;
		return _recipes.Exists(r => IsUnlocked(r) && r.Output != null
			&& r.Inputs.Any(i => i?.Id == item.Id) && IsNeededToday(r.Output, depth + 1));
	}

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
		Today = new DayStats { StartRating = Rating };
		EmitSignal(SignalName.DayChanged, Day);
	}
}

/// <summary>Tallies for one day of service, shown on the end-of-day summary.</summary>
public class DayStats
{
	public int Earnings;
	public int Served;

	/// <summary>Coins spent at the market today.</summary>
	public int Spent;

	/// <summary>Served fast enough to raise the rating.</summary>
	public int FastServed;

	/// <summary>Came in, but nothing on the menu was left in stock.</summary>
	public int SoldOut;

	/// <summary>Net rating change today, in stars.</summary>
	public float RatingChange;

	/// <summary>Rating when the day started, which sets how many came today.</summary>
	public float StartRating;

	/// <summary>Ingredients whose shelf emptied today, by id, with the time it happened.</summary>
	public readonly Dictionary<string, string> RanOut = new();

	/// <summary>Left the queue because they waited too long.</summary>
	public int GaveUp;

	/// <summary>Arrived to a full queue and never came in.</summary>
	public int TurnedAway;

	/// <summary>Net friendship change today, by townsperson id.</summary>
	public readonly Dictionary<string, int> FriendshipChange = new();

	/// <summary>Recipes unlocked today and who shared them.</summary>
	public readonly List<(RecipeData Recipe, TownspersonData From)> Unlocks = new();

	public int Lost => GaveUp + TurnedAway + SoldOut;
}
