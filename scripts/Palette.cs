using Godot;

namespace Kopitiam;

/// <summary>
/// One colour per category for placeholder art.
/// The icons are white SVGs, so tint them by setting Modulate, for example:
/// sprite.Modulate = Palette.Customer;
/// </summary>
public static class Palette
{
	// World
	public static readonly Color Floor = Color.FromHtml("#3b3433");
	public static readonly Color Wall = Color.FromHtml("#241f1e");

	// Stations and furniture: counter, coffee station, seats, door
	public static readonly Color Furniture = Color.FromHtml("#a0714f");

	// Items you can carry: coffee and future dishes
	public static readonly Color Item = Color.FromHtml("#f2e3c6");

	// People
	public static readonly Color Customer = Color.FromHtml("#3fa7a0");
	public static readonly Color Owner = Color.FromHtml("#e8833a");

	// Money, rewards and UI highlights
	public static readonly Color Money = Color.FromHtml("#e8c547");

	// UI
	public static readonly Color Text = Color.FromHtml("#fdf6e3");
	public static readonly Color PatienceGood = Color.FromHtml("#7bc96f");
	public static readonly Color PatienceLow = Color.FromHtml("#e8c547");
	public static readonly Color PatienceBad = Color.FromHtml("#d9534f");
	public static readonly Color Friendship = Color.FromHtml("#e86a92");
	public static readonly Color Panel = Color.FromHtml("#241f1ee6");
}
