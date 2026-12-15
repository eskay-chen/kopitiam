using Godot;
using Godot.Collections;

namespace Kopitiam;

/// <summary>How a station turns inputs into an output item.</summary>
[GlobalClass]
public partial class RecipeData : Resource
{
	[Export] public string Id { get; set; } = "";
	[Export] public ItemData Output { get; set; }

	/// <summary>Items consumed by the recipe. Empty means it needs nothing.</summary>
	[Export] public Array<ItemData> Inputs { get; set; } = new();

	/// <summary>Brew time in seconds.</summary>
	[Export] public float BrewTime { get; set; } = 1f;

	/// <summary>Which station makes this, e.g. "coffee_station".</summary>
	[Export] public string Station { get; set; } = "";
}
