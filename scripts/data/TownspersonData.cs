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

	[Export] public bool IsRegular { get; set; }

	/// <summary>Days of the week a regular comes in. None ticked means every day.</summary>
	[Export(PropertyHint.Flags, "Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday")]
	public int VisitDays { get; set; }

	/// <summary>True if they come in on this weekday (0 = Monday).</summary>
	public bool VisitsOn(int weekday) => VisitDays == 0 || (VisitDays & (1 << weekday)) != 0;

	/// <summary>"Mon, Wed, Fri", or "every day".</summary>
	public string VisitDaysText
	{
		get
		{
			if (VisitDays == 0 || VisitDays == 0b1111111)
				return "every day";
			var days = new System.Collections.Generic.List<string>();
			for (int i = 0; i < 7; i++)
				if ((VisitDays & (1 << i)) != 0)
					days.Add(GameState.WeekdayNames[i][..3]);
			return string.Join(", ", days);
		}
	}

	/// <summary>A recipe this regular shares once they are friends enough and your cooking is good enough
	/// (thresholds in BalanceData). Shown blurred next to their meter until then.</summary>
	[Export] public RecipeData RewardRecipe { get; set; }
}
