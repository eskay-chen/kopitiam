using Godot;

namespace Kopitiam;

/// <summary>A customer who can visit the café.</summary>
[GlobalClass]
public partial class TownspersonData : Resource
{
	[Export] public string Id { get; set; } = "";
	[Export] public string DisplayName { get; set; } = "";
	[Export] public Texture2D Icon { get; set; }

	/// <summary>How long they wait, in seconds, before leaving.</summary>
	[Export] public float Patience { get; set; } = 30f;

	[Export] public ItemData FavouriteItem { get; set; }
	[Export] public bool IsRegular { get; set; }
}
