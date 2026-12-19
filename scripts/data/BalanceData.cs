using Godot;

namespace Kopitiam;

/// <summary>
/// Every tuning number for the chapter in one place, so balancing is editing values in
/// data/balance.tres rather than code. GameState loads it; read it through GameState.Instance.Balance.
/// Per-item numbers (price, cook time) stay on each ItemData and RecipeData.
/// </summary>
[GlobalClass]
public partial class BalanceData : Resource
{
	public const string Path = "res://data/balance.tres";

	[ExportGroup("Day")]
	/// <summary>Real seconds per in-game hour.</summary>
	[Export] public float RealSecondsPerHour { get; set; } = 60f;

	/// <summary>Hours on a 24-hour clock. DayEndHour may go past 24 (26 is 2am the next morning).</summary>
	[Export(PropertyHint.Range, "0,24")] public float DayStartHour { get; set; } = 6f;
	[Export(PropertyHint.Range, "0,24")] public float OpenHour { get; set; } = 11f;
	[Export(PropertyHint.Range, "0,30")] public float CloseHour { get; set; } = 21f;
	[Export(PropertyHint.Range, "0,30")] public float DayEndHour { get; set; } = 26f;

	/// <summary>How many dishes can be on the menu in one day.</summary>
	[Export] public int MenuSlots { get; set; } = 2;

	[ExportGroup("Customers")]
	/// <summary>Real seconds after the doors open before the first customer.</summary>
	[Export] public float FirstWaveDelay { get; set; } = 8f;

	/// <summary>Customers per in-game hour at 0 stars: the grand opening, when hardly anyone knows about you.</summary>
	[Export] public float BaseArrivalsPerHour { get; set; } = 1.2f;

	/// <summary>Extra customers per in-game hour for each star of rating, so word of mouth fills the café.</summary>
	[Export] public float ArrivalsPerHourPerStar { get; set; } = 1.4f;

	/// <summary>Stars for each extra person a group can have: at 0 stars people come alone,
	/// at 2 stars in ones and twos, at 4 stars up to three together.</summary>
	[Export] public float StarsPerExtraInGroup { get; set; } = 2f;

	/// <summary>Seconds between people within one group.</summary>
	[Export] public float ArrivalGap { get; set; } = 1.2f;

	/// <summary>Chance that a new arrival is a townsperson (if one is free) rather than a traveller.</summary>
	[Export(PropertyHint.Range, "0,1,0.05")] public float TownsfolkChance { get; set; } = 0.3f;

	/// <summary>Chance that a townsperson orders their favourite (when it is on the menu) instead of something random.</summary>
	[Export(PropertyHint.Range, "0,1,0.05")] public float FavouriteChance { get; set; } = 0.75f;

	/// <summary>Seconds a customer spends eating or drinking at a seat.</summary>
	[Export] public float EatTime { get; set; } = 5f;

	[ExportGroup("Friendship")]
	[Export] public int FriendshipPerFavourite { get; set; } = 10;
	[Export] public int FriendshipLostOnGiveUp { get; set; } = 5;

	[ExportGroup("Dishes")]
	/// <summary>Clean plates and cups on day 1. Each dish served takes one; washing a dirty one gives it back.</summary>
	[Export] public int StartingDishes { get; set; } = 5;

	/// <summary>Seconds of standing at the sink to wash one dirty dish.</summary>
	[Export] public float WashTime { get; set; } = 2f;

	[ExportGroup("Rating")]
	/// <summary>Stars (0 to MaxRating) on day 1. A new café starts with none.</summary>
	[Export] public float StartingRating { get; set; } = 0f;
	[Export] public float MaxRating { get; set; } = 5f;

	/// <summary>Served with at least this much patience left (0 to 1) counts as fast service.</summary>
	[Export(PropertyHint.Range, "0,1,0.05")] public float FastServicePatience { get; set; } = 0.5f;

	/// <summary>Stars gained for each fast service. Slower service leaves the rating where it is.</summary>
	[Export] public float RatingPerFastService { get; set; } = 0.06f;

	/// <summary>Stars lost when a customer runs out of patience.</summary>
	[Export] public float RatingLostOnGiveUp { get; set; } = 0.15f;

	[ExportGroup("Recipe reward")]
	/// <summary>Friendship a townsperson needs before they share their RewardRecipe.</summary>
	[Export] public int RewardFriendship { get; set; } = 40;

	[ExportGroup("Chapter end")]
	/// <summary>Money needed to afford the first hire.</summary>
	[Export] public int HireCost { get; set; } = 250;

	/// <summary>Customers turned away by a full queue in one day that count as "overflowing".</summary>
	[Export] public int OverflowTurnedAway { get; set; } = 3;
}
