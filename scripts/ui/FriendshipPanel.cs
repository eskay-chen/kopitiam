using System.Collections.Generic;
using Godot;

namespace Kopitiam;

/// <summary>
/// Side panel listing each townsperson with their friendship meter and favourite item.
/// A townsperson with a reward recipe shows it blurred beside their meter until it unlocks.
/// Under each name: the days they visit, highlighted when today is one of them.
/// Reads the townsfolk from the CustomerManager and updates when GameState reports a change.
/// </summary>
[GlobalClass]
public partial class FriendshipPanel : PanelContainer
{
	[Export] public CustomerManager Customers { get; set; }

	private readonly Dictionary<string, ProgressBar> _bars = new();
	private readonly Dictionary<string, TextureRect> _rewards = new();
	private readonly Dictionary<string, Label> _days = new();
	private Shader _blur;

	public override void _Ready()
	{
		AddThemeStyleboxOverride("panel", Ui.PanelStyle(10));
		_blur = GD.Load<Shader>("res://assets/shaders/blur.gdshader");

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
		{
			GameState.Instance.FriendshipChanged += OnFriendshipChanged;
			GameState.Instance.RecipeUnlocked += OnRecipeUnlocked;
			GameState.Instance.DayChanged += OnDayChanged;
		}
		OnDayChanged(GameState.Instance?.Day ?? 1);
	}

	/// <summary>Marks who comes in today.</summary>
	private void OnDayChanged(int day)
	{
		int weekday = GameState.Instance?.Weekday ?? 0;
		foreach (var person in Customers?.Townsfolk ?? new())
		{
			if (person == null || !_days.TryGetValue(person.Id, out var label))
				continue;
			bool today = person.VisitsOn(weekday);
			label.Text = today ? $"Here today  ({person.VisitDaysText})" : $"Visits {person.VisitDaysText}";
			label.AddThemeColorOverride("font_color", today ? Palette.PatienceGood : Palette.Text);
			label.Modulate = new Color(1, 1, 1, today ? 1f : 0.6f);
		}
	}

	public override void _ExitTree()
	{
		if (GameState.Instance != null)
		{
			GameState.Instance.FriendshipChanged -= OnFriendshipChanged;
			GameState.Instance.RecipeUnlocked -= OnRecipeUnlocked;
			GameState.Instance.DayChanged -= OnDayChanged;
		}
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

		var days = Ui.MakeLabel(size: 13);
		row.AddChild(days);
		_days[person.Id] = days;

		var bar = new ProgressBar
		{
			MaxValue = GameState.MaxFriendship,
			Value = GameState.Instance?.GetFriendship(person.Id) ?? 0,
			ShowPercentage = false,
			CustomMinimumSize = new Vector2(140, 10),
		};
		bar.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = Palette.Floor });
		bar.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = Palette.Friendship });
		bar.SizeFlagsVertical = SizeFlags.ShrinkCenter;
		_bars[person.Id] = bar;

		if (person.RewardRecipe?.Output?.Icon != null)
		{
			var meter = new HBoxContainer();
			meter.AddThemeConstantOverride("separation", 6);
			bar.CustomMinimumSize = new Vector2(112, 10);
			meter.AddChild(bar);
			var reward = new TextureRect
			{
				Texture = person.RewardRecipe.Output.Icon,
				ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
				StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
				CustomMinimumSize = new Vector2(22, 22),
				MouseFilter = MouseFilterEnum.Pass,
			};
			meter.AddChild(reward);
			row.AddChild(meter);
			_rewards[person.Id] = reward;
			ShowReward(person);
		}
		else
		{
			row.AddChild(bar);
		}

		return row;
	}

	/// <summary>Blurred mystery while locked, a clear gold icon once shared.</summary>
	private void ShowReward(TownspersonData person)
	{
		if (!_rewards.TryGetValue(person.Id, out var icon))
			return;
		var state = GameState.Instance;
		bool unlocked = state != null && state.IsUnlocked(person.RewardRecipe);
		if (unlocked)
		{
			icon.Material = null;
			icon.Modulate = Palette.Money;
			icon.TooltipText = $"{person.DisplayName} taught you {person.RewardRecipe.Output.DisplayName}";
		}
		else
		{
			var material = new ShaderMaterial { Shader = _blur };
			material.SetShaderParameter("tint", Palette.Money);
			icon.Material = material;
			icon.Modulate = Colors.White;
			var b = state?.Balance;
			icon.TooltipText = b == null ? "A secret recipe"
				: $"A secret recipe. {person.DisplayName} shares it at {b.RewardFriendship} friendship";
		}
	}

	private void OnRecipeUnlocked(string recipeId, string personId)
	{
		foreach (var person in Customers?.Townsfolk ?? new())
		{
			if (person?.Id != personId || !_rewards.TryGetValue(personId, out var icon))
				continue;
			ShowReward(person);
			icon.PivotOffset = icon.Size / 2f;
			icon.Scale = new Vector2(1.8f, 1.8f);
			icon.CreateTween().TweenProperty(icon, "scale", Vector2.One, 0.6)
				.SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out);
		}
	}

	private void OnFriendshipChanged(string personId, int value)
	{
		if (!_bars.TryGetValue(personId, out var bar))
			return;

		bar.CreateTween().TweenProperty(bar, "value", (double)value, 0.4)
			.SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
	}
}
