using System.Collections.Generic;
using Godot;

namespace Kopitiam;

/// <summary>
/// Side panel listing each townsperson with their friendship meter and favourite item.
/// Reads the townsfolk from the CustomerManager and updates when GameState reports a change.
/// </summary>
[GlobalClass]
public partial class FriendshipPanel : PanelContainer
{
	[Export] public CustomerManager Customers { get; set; }

	private readonly Dictionary<string, ProgressBar> _bars = new();

	public override void _Ready()
	{
		AddThemeStyleboxOverride("panel", Ui.PanelStyle(10));

		var list = new VBoxContainer();
		list.AddThemeConstantOverride("separation", 6);
		AddChild(list);
		list.AddChild(Ui.MakeLabel("Friends", 20, Palette.Friendship));

		if (Customers != null)
		{
			foreach (var person in Customers.Townsfolk)
			{
				if (person != null && person.IsRegular)
					list.AddChild(MakeRow(person));
			}
		}

		if (GameState.Instance != null)
			GameState.Instance.FriendshipChanged += OnFriendshipChanged;
	}

	public override void _ExitTree()
	{
		if (GameState.Instance != null)
			GameState.Instance.FriendshipChanged -= OnFriendshipChanged;
	}

	private Control MakeRow(TownspersonData person)
	{
		var row = new VBoxContainer();
		row.AddThemeConstantOverride("separation", 2);

		var top = new HBoxContainer();
		top.AddThemeConstantOverride("separation", 6);
		top.AddChild(Ui.MakeLabel(person.DisplayName, 16, person.Colour));
		if (person.FavouriteItem?.Icon != null)
		{
			top.AddChild(new TextureRect
			{
				Texture = person.FavouriteItem.Icon,
				ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
				StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
				CustomMinimumSize = new Vector2(18, 18),
				Modulate = Palette.Item,
				TooltipText = $"Favourite: {person.FavouriteItem.DisplayName}",
			});
		}
		row.AddChild(top);

		var bar = new ProgressBar
		{
			MaxValue = GameState.MaxFriendship,
			Value = GameState.Instance?.GetFriendship(person.Id) ?? 0,
			ShowPercentage = false,
			CustomMinimumSize = new Vector2(140, 10),
		};
		bar.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = Palette.Floor });
		bar.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = Palette.Friendship });
		row.AddChild(bar);
		_bars[person.Id] = bar;

		return row;
	}

	private void OnFriendshipChanged(string personId, int value)
	{
		if (!_bars.TryGetValue(personId, out var bar))
			return;

		bar.CreateTween().TweenProperty(bar, "value", (double)value, 0.4)
			.SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
	}
}
