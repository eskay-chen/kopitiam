using Godot;

namespace Kopitiam;

/// <summary>
/// Someone who can visit the café. Regulars (IsRegular) are the named townsfolk
/// you build friendship with; a non-regular is a template for one-off travellers.
/// </summary>
[GlobalClass]
public partial class TownspersonData : Resource
{
	[Export] public string Id { get; set; } = "";
	[Export] public string DisplayName { get; set; } = "";
	[Export] public Texture2D Icon { get; set; }

	/// <summary>Tint for their icon and their name in the friendship panel.</summary>
	[Export] public Color Colour { get; set; } = Color.FromHtml("#3fa7a0");

	/// <summary>How long they wait, in seconds, before leaving.</summary>
	[Export] public float Patience { get; set; } = 30f;

	/// <summary>What they usually order. Serving it to a regular fills their friendship meter.
	/// Leave empty for travellers, who pick from the menu.</summary>
	[Export] public ItemData FavouriteItem { get; set; }

	/// <summary>Said in a speech bubble when they order.</summary>
	[Export(PropertyHint.MultilineText)] public string FlavourLine { get; set; } = "";

	[Export] public bool IsRegular { get; set; }

	/// <summary>A recipe this regular shares once they are friends enough and your cooking is good enough
	/// (thresholds in BalanceData). Shown blurred next to their meter until then.</summary>
	[Export] public RecipeData RewardRecipe { get; set; }
}
