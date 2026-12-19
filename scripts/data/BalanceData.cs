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
	/// <summary>Real seconds the doors stay open each day.</summary>
	[Export] public float ServiceSeconds { get; set; } = 120f;

	/// <summary>How many dishes can be on the menu in one day.</summary>
	[Export] public int MenuSlots { get; set; } = 2;

	[ExportGroup("Customers")]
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

	/// <summary>Chance that a new arrival is a townsperson (if one is free) rather than a traveller.</summary>
	[Export(PropertyHint.Range, "0,1,0.05")] public float TownsfolkChance { get; set; } = 0.3f;

	/// <summary>Chance that a townsperson orders their favourite (when it is on the menu) instead of something random.</summary>
	[Export(PropertyHint.Range, "0,1,0.05")] public float FavouriteChance { get; set; } = 0.75f;

	/// <summary>Seconds a customer spends eating or drinking at a seat.</summary>
	[Export] public float EatTime { get; set; } = 5f;

	[ExportGroup("Friendship")]
	[Export] public int FriendshipPerFavourite { get; set; } = 10;
	[Export] public int FriendshipLostOnGiveUp { get; set; } = 5;

	[ExportGroup("Recipe reward")]
	/// <summary>Friendship a townsperson needs before they share their RewardRecipe.</summary>
	[Export] public int RewardFriendship { get; set; } = 40;

	[ExportGroup("Chapter end")]
	/// <summary>Money needed to afford the first hire.</summary>
	[Export] public int HireCost { get; set; } = 250;

	/// <summary>Customers turned away by a full queue in one day that count as "overflowing".</summary>
	[Export] public int OverflowTurnedAway { get; set; } = 3;
}
