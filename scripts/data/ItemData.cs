using Godot;

namespace Kopitiam;

/// <summary>Something that can be carried, served and sold, such as a coffee.</summary>
[GlobalClass]
public partial class ItemData : Resource
{
	[Export] public string Id { get; set; } = "";
	[Export] public string DisplayName { get; set; } = "";
	[Export] public Texture2D Icon { get; set; }
	[Export] public int Price { get; set; }
}
