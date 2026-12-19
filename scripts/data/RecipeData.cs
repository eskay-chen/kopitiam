using Godot;
using Godot.Collections;

namespace Kopitiam;

/// <summary>
/// How a station turns inputs into an output item. Put every input on the station and it starts on its own:
/// ham on the chopping board makes sliced ham; bread, sliced ham and sliced cheese on the assembly board make a sandwich.
/// A recipe whose output has a price is a dish customers can order; the rest make in-between items.
/// </summary>
[GlobalClass]
public partial class RecipeData : Resource
{
	[Export] public string Id { get; set; } = "";
	[Export] public ItemData Output { get; set; }

	/// <summary>Items consumed by the recipe. Empty means it needs nothing.</summary>
	[Export] public Array<ItemData> Inputs { get; set; } = new();

	/// <summary>Brew time in seconds.</summary>
	[Export] public float BrewTime { get; set; } = 1f;

	/// <summary>Which station makes this, e.g. "chopping_board". A note for the editor; stations list their own recipes.</summary>
	[Export] public string Station { get; set; } = "";

	/// <summary>True if customers can order the output (it has a price).</summary>
	public bool IsDish => Output != null && Output is not IngredientData && Output.Price > 0;
}
