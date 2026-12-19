using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Kopitiam;

/// <summary>
/// The card before each day: pick which dishes go on today's menu (only BalanceData.MenuSlots fit),
/// see the current goal and the controls, then press Start Service (or Enter) to open the doors.
/// The dishes offered are the dish recipes of the KitchenStations in the scene; locked ones show as "???".
/// Each dish shows how many portions the shelves could make, and the Market button opens the market.
/// The game is paused while it is up.
/// </summary>
[GlobalClass]
public partial class PrepScreen : CenterContainer
{
	[Export] public DayClock Clock { get; set; }
	[Export] public MarketPanel Market { get; set; }

	private Label _title;
	private Label _objective;
	private Label _visitors;
	private Label _slots;
	private VBoxContainer _dishes;
	private Button _start;

	/// <summary>Dish ids picked on this screen, in the order they were picked.</summary>
	private readonly List<ItemData> _picked = new();
	private readonly Dictionary<string, (Button Button, RecipeData Recipe)> _buttons = new();

	public override void _Ready()
	{
		SetAnchorsPreset(LayoutPreset.FullRect);
		MouseFilter = MouseFilterEnum.Stop;
		ProcessMode = ProcessModeEnum.Always;
		Visible = false;

		var panel = new PanelContainer { CustomMinimumSize = new Vector2(460, 0) };
		panel.AddThemeStyleboxOverride("panel", Ui.PanelStyle(16));
		AddChild(panel);

		var column = new VBoxContainer();
		column.AddThemeConstantOverride("separation", 7);
		panel.AddChild(column);

		_title = Ui.MakeLabel(size: 32, colour: Palette.Money);
		_title.HorizontalAlignment = HorizontalAlignment.Center;
		column.AddChild(_title);

		_objective = Ui.MakeLabel(size: 17, colour: Palette.Friendship);
		_objective.HorizontalAlignment = HorizontalAlignment.Center;
		_objective.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		column.AddChild(_objective);

		_visitors = Ui.MakeLabel(size: 16);
		_visitors.HorizontalAlignment = HorizontalAlignment.Center;
		_visitors.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		column.AddChild(_visitors);

		_slots = Ui.MakeLabel(size: 20);
		column.AddChild(_slots);

		_dishes = new VBoxContainer();
		_dishes.AddThemeConstantOverride("separation", 6);
		column.AddChild(_dishes);

		var market = new Button { Text = "Market: buy ingredients" };
		market.AddThemeFontSizeOverride("font_size", 18);
		market.Pressed += () => Market?.Open();
		column.AddChild(market);

		var help = Ui.MakeLabel(
			"WASD / arrows: move     E / Space: use what you face, hold to chop or wash\n" +
			"Take orders at the register; customers sit and wait for their dish.\n" +
			"Carry a clean dish from the rack to pick up a finished dish.\n" +
			"Clear dirty seats and wash at the sink. Serve fast to earn stars.",
			14);
		help.HorizontalAlignment = HorizontalAlignment.Center;
		help.Modulate = new Color(1, 1, 1, 0.75f);
		column.AddChild(help);

		_start = new Button { Text = "Start Service" };
		_start.AddThemeFontSizeOverride("font_size", 22);
		_start.Pressed += OnStart;
		column.AddChild(_start);

		if (GameState.Instance != null)
			GameState.Instance.StockChanged += OnStockChanged;

		CallDeferred(MethodName.Open);
	}

	public override void _ExitTree()
	{
		if (GameState.Instance != null)
			GameState.Instance.StockChanged -= OnStockChanged;
	}

	private void OnStockChanged(string id, int count)
	{
		if (Visible)
			Refresh();
	}

	/// <summary>Shows the screen for the current day, starting from yesterday's menu.</summary>
	public void Open()
	{
		var state = GameState.Instance;
		if (state == null)
		{
			Clock?.StartDay();
			return;
		}

		GetTree().Paused = true;
		_title.Text = $"Day {state.Day} ({state.WeekdayName}): prepare";
		var regulars = state.Townsfolk.Where(p => p.VisitsOn(state.Weekday)).ToList();
		string crowd = state.Day == 1
			? $"Grand opening! Hardly anyone knows about you yet: expect about {state.ExpectedCustomers(state.Rating)} customers."
			: $"Expect about {state.ExpectedCustomers(state.Rating)} customers ({state.Rating:0.0} stars).";
		_visitors.Text = crowd + "\n" + (regulars.Count == 0
			? "No regulars come in today."
			: "Regulars today: " + string.Join(", ", regulars.Select(p =>
				p.FavouriteItem == null ? p.DisplayName : $"{p.DisplayName} (likes {p.FavouriteItem.DisplayName})")));
		_objective.Text = $"Goal: {state.ObjectiveText}";

		var dishes = DishRecipes().ToList();
		var unlocked = dishes.Where(r => state.IsUnlocked(r)).Select(r => r.Output).ToList();

		_picked.Clear();
		foreach (var item in state.TodayMenu)
		{
			if (unlocked.Any(u => u.Id == item.Id) && _picked.Count < Slots)
				_picked.Add(item);
		}
		foreach (var item in unlocked)
		{
			if (_picked.Count >= Slots)
				break;
			if (_picked.All(p => p.Id != item.Id))
				_picked.Add(item);
		}

		foreach (var child in _dishes.GetChildren())
			child.QueueFree();
		_buttons.Clear();
		foreach (var recipe in dishes)
			_dishes.AddChild(MakeDishButton(recipe, state));

		Refresh();
		Visible = true;
		_start.GrabFocus();
	}

	private int Slots => Mathf.Max(1, GameState.Instance?.Balance.MenuSlots ?? 2);

	/// <summary>Every dish the stations in the café can make, in station order left to right, one per dish.</summary>
	private IEnumerable<RecipeData> DishRecipes() =>
		GetTree().GetNodesInGroup(KitchenStation.Group).OfType<KitchenStation>()
			.OrderBy(s => s.Cell.X)
			.SelectMany(s => s.Recipes)
			.Where(r => r != null && r.IsDish)
			.GroupBy(r => r.Output.Id).Select(g => g.First());

	private Button MakeDishButton(RecipeData recipe, GameState state)
	{
		var item = recipe.Output;
		var button = new Button
		{
			ToggleMode = true,
			Alignment = HorizontalAlignment.Left,
			CustomMinimumSize = new Vector2(0, 44),
			ExpandIcon = false,
		};
		button.AddThemeFontSizeOverride("font_size", 19);
		button.AddThemeConstantOverride("icon_max_width", 30);

		if (!state.IsUnlocked(recipe))
		{
			button.Text = "???   (not learned yet: maybe a friend knows it)";
			button.Disabled = true;
			return button;
		}

		button.Icon = item.Icon;
		button.Toggled += on => OnToggled(item, on);
		_buttons[item.Id] = (button, recipe);
		return button;
	}

	private void OnToggled(ItemData item, bool on)
	{
		if (on && _picked.All(p => p.Id != item.Id))
		{
			// Full menu: the oldest pick makes way for the new one.
			if (_picked.Count >= Slots)
				_picked.RemoveAt(0);
			_picked.Add(item);
		}
		else if (!on)
		{
			_picked.RemoveAll(p => p.Id == item.Id);
		}
		Refresh();
	}

	private void Refresh()
	{
		foreach (var (id, (button, recipe)) in _buttons)
		{
			var item = recipe.Output;
			int portions = Kitchen.PortionsInStock(item);
			button.SetPressedNoSignal(_picked.Any(p => p.Id == id));
			button.Text = $"{item.DisplayName}   {item.Price} coins,  {Steps(recipe)},  " +
				(portions == 0 ? "no stock!" : $"stock for {portions}");
			button.AddThemeColorOverride("font_color", portions == 0 ? Palette.PatienceBad : Palette.Text);
		}
		_slots.Text = $"Today's menu: {_picked.Count}/{Slots} slots";
		_start.Disabled = _picked.Count == 0;
	}

	/// <summary>"1 step" for coffee, "3 steps" for a sandwich (chop, chop, assemble).</summary>
	private static string Steps(RecipeData recipe)
	{
		int steps = CountSteps(recipe, 0);
		return steps == 1 ? "1 step" : $"{steps} steps";
	}

	private static int CountSteps(RecipeData recipe, int depth)
	{
		if (recipe == null || depth > 8)
			return 0;
		int steps = 1;
		foreach (var input in recipe.Inputs)
			steps += CountSteps(GameState.Instance?.RecipeFor(input), depth + 1);
		return steps;
	}

	private void OnStart()
	{
		if (!Visible || _picked.Count == 0)
			return;
		var state = GameState.Instance;
		state.TodayMenu.Clear();
		state.TodayMenu.AddRange(_picked);
		Visible = false;
		GetTree().Paused = false;
		Clock?.StartDay();
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!Visible || (Market?.Visible ?? false))
			return;
		if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Enter or Key.KpEnter })
		{
			OnStart();
			GetViewport().SetInputAsHandled();
		}
	}
}
