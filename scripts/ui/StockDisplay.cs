using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Kopitiam;

/// <summary>
/// HUD panel: how many more of each dish on today's menu can be promised (red "sold out" at zero),
/// clean dishes left and seats waiting to be cleared, and a Market button that shows only while the market
/// is open (before opening, after closing).
/// Shelf counts are drawn on the shelves themselves.
/// </summary>
[GlobalClass]
public partial class StockDisplay : VBoxContainer
{
	[Export] public DayClock Clock { get; set; }
	[Export] public MarketPanel Market { get; set; }
	[Export] public CustomerManager Customers { get; set; }

	private const float RefreshEvery = 0.2f;

	private Label _title;
	private VBoxContainer _dishes;
	private Label _washing;
	private Button _market;
	private float _timer;
	private readonly Dictionary<string, Label> _labels = new();

	public override void _Ready()
	{
		AddThemeConstantOverride("separation", 2);
		_title = Ui.MakeLabel("Can still serve", 16);
		_title.Modulate = new Color(1, 1, 1, 0.75f);
		AddChild(_title);

		_dishes = new VBoxContainer();
		_dishes.AddThemeConstantOverride("separation", 0);
		AddChild(_dishes);

		_market = new Button { Text = "Market", CustomMinimumSize = new Vector2(150, 0), FocusMode = FocusModeEnum.None };
		_market.AddThemeFontSizeOverride("font_size", 18);
		_market.Pressed += () => Market?.Open();
		_washing = Ui.MakeLabel(size: 16);
		AddChild(_washing);

		var gap = new Control { CustomMinimumSize = new Vector2(0, 6) };
		AddChild(gap);
		AddChild(_market);
	}

	public override void _Process(double delta)
	{
		_market.Visible = Clock == null || Clock.MarketOpen;

		_timer -= (float)delta;
		if (_timer > 0f)
			return;
		_timer = RefreshEvery;

		var state = GameState.Instance;
		if (state == null)
			return;

		var menu = state.TodayMenu;
		foreach (var id in _labels.Keys.Where(id => menu.All(d => d.Id != id)).ToList())
		{
			_labels[id].QueueFree();
			_labels.Remove(id);
		}

		var free = Kitchen.FreeStock(GetTree());
		foreach (var dish in menu)
		{
			if (!_labels.TryGetValue(dish.Id, out var label))
			{
				label = Ui.MakeLabel(size: 18);
				_dishes.AddChild(label);
				_labels[dish.Id] = label;
			}
			int left = Kitchen.PortionsLeft(free, dish);
			label.Text = left == 0 ? $"{dish.DisplayName}: sold out" : $"{dish.DisplayName}: {(left == int.MaxValue ? "any" : left)}";
			label.AddThemeColorOverride("font_color",
				left == 0 ? Palette.PatienceBad : left <= 3 ? Palette.PatienceLow : Palette.Text);
		}
		_title.Visible = menu.Count > 0;

		int clean = state.CleanDishes;
		int dirty = Customers?.DirtySeatCount ?? 0;
		_washing.Text = dirty > 0 ? $"Clean dishes: {clean}\nDirty seats: {dirty}" : $"Clean dishes: {clean}";
		_washing.AddThemeColorOverride("font_color", clean == 0 ? Palette.PatienceBad : clean <= 2 ? Palette.PatienceLow : Palette.Text);
	}
}
