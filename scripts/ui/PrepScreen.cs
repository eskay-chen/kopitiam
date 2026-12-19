using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Kopitiam;

/// <summary>
/// The card before each day: pick which dishes go on today's menu (only BalanceData.MenuSlots fit),
/// see the current goal and the controls, then press Start Service (or Enter) to open the doors.
/// The dishes offered are the recipes of the BrewStations in the scene; locked ones show as "???".
/// The game is paused while it is up.
/// </summary>
[GlobalClass]
public partial class PrepScreen : CenterContainer
{
	[Export] public DayClock Clock { get; set; }

	private Label _title;
	private Label _objective;
	private Label _slots;
	private VBoxContainer _dishes;
	private Button _start;

	/// <summary>Dish ids picked on this screen, in the order they were picked.</summary>
	private readonly List<ItemData> _picked = new();
	private readonly Dictionary<string, Button> _buttons = new();

	public override void _Ready()
	{
		SetAnchorsPreset(LayoutPreset.FullRect);
		MouseFilter = MouseFilterEnum.Stop;
		ProcessMode = ProcessModeEnum.Always;
		Visible = false;

		var panel = new PanelContainer { CustomMinimumSize = new Vector2(460, 0) };
		panel.AddThemeStyleboxOverride("panel", Ui.PanelStyle(20));
		AddChild(panel);

		var column = new VBoxContainer();
		column.AddThemeConstantOverride("separation", 10);
		panel.AddChild(column);

		_title = Ui.MakeLabel(size: 32, colour: Palette.Money);
		_title.HorizontalAlignment = HorizontalAlignment.Center;
		column.AddChild(_title);

		_objective = Ui.MakeLabel(size: 17, colour: Palette.Friendship);
		_objective.HorizontalAlignment = HorizontalAlignment.Center;
		_objective.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		column.AddChild(_objective);

		_slots = Ui.MakeLabel(size: 20);
		column.AddChild(_slots);

		_dishes = new VBoxContainer();
		_dishes.AddThemeConstantOverride("separation", 6);
		column.AddChild(_dishes);

		var help = Ui.MakeLabel(
			"WASD / arrows: move     E / Space: use what you face\n" +
			"Take an order at the counter, cook it at its station,\n" +
			"pick it up, then hand it over before patience runs out.",
			14);
		help.HorizontalAlignment = HorizontalAlignment.Center;
		help.Modulate = new Color(1, 1, 1, 0.75f);
		column.AddChild(help);

		_start = new Button { Text = "Start Service" };
		_start.AddThemeFontSizeOverride("font_size", 22);
		_start.Pressed += OnStart;
		column.AddChild(_start);

		CallDeferred(MethodName.Open);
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
		_title.Text = $"Day {state.Day}: prepare";
		_objective.Text = $"Goal: {state.ObjectiveText}";

		var dishes = Stations().ToList();
		var unlocked = dishes.Where(s => s.IsUnlocked).Select(s => s.Recipe.Output).ToList();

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
		foreach (var station in dishes)
			_dishes.AddChild(MakeDishButton(station, state));

		Refresh();
		Visible = true;
		_start.GrabFocus();
	}

	private int Slots => Mathf.Max(1, GameState.Instance?.Balance.MenuSlots ?? 2);

	/// <summary>Stations in the café, left to right, one per dish.</summary>
	private IEnumerable<BrewStation> Stations() =>
		GetTree().GetNodesInGroup(BrewStation.Group).OfType<BrewStation>()
			.Where(s => s.Recipe?.Output != null)
			.GroupBy(s => s.Recipe.Output.Id).Select(g => g.First())
			.OrderBy(s => s.Cell.X);

	private Button MakeDishButton(BrewStation station, GameState state)
	{
		var recipe = station.Recipe;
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

		if (!station.IsUnlocked)
		{
			button.Text = "???   (not learned yet: maybe a friend knows it)";
			button.Disabled = true;
			return button;
		}

		button.Icon = item.Icon;
		button.Text = $"{item.DisplayName}   {item.Price} coins, cooks in {recipe.BrewTime:0.#}s";
		button.Toggled += on => OnToggled(item, on);
		_buttons[item.Id] = button;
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
		foreach (var (id, button) in _buttons)
			button.SetPressedNoSignal(_picked.Any(p => p.Id == id));
		_slots.Text = $"Today's menu: {_picked.Count}/{Slots} slots";
		_start.Disabled = _picked.Count == 0;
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
		if (!Visible)
			return;
		if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Enter or Key.KpEnter })
		{
			OnStart();
			GetViewport().SetInputAsHandled();
		}
	}
}
