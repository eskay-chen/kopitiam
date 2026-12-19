using Godot;

namespace Kopitiam;

/// <summary>
/// A raw ingredient you buy at the market and keep in stock, such as bread or coffee beans.
/// Taken from its shelf one at a time and carried to a station. Ingredients are never sold as they are,
/// so Price stays 0; Cost is what one unit costs at the market.
/// </summary>
[GlobalClass]
public partial class IngredientData : ItemData
{
	/// <summary>Coins for one unit at the market.</summary>
	[Export] public int Cost { get; set; } = 1;

	/// <summary>Units in stock on day 1.</summary>
	[Export] public int StartingStock { get; set; } = 10;
}
