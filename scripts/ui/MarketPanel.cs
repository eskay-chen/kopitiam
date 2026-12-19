using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Kopitiam;

/// <summary>
/// The market: buy ingredients with the money you have. Open before the doors open (for today)
/// or after they close (for tomorrow); see DayClock.MarketOpen. Stock keeps overnight.
/// Lists each ingredient with what is in stock, its cost, and buttons to buy 1 or 5,
/// and below that how many of each dish the shelves could make. Pauses the game while it is up.
/// </summary>
[GlobalClass]
public partial class MarketPanel : CenterContainer
{
	private Label _money;
	private VBoxContainer _rows;
	private Label _dishes;
	private Button _done;
	private bool _wasPaused;

	private readonly List<(IngredientData Ingredient, Label Stock, Button One, Button Five)> _rowWidgets = new();

	public override void _Ready()
	{
		SetAnchorsPreset(LayoutPreset.FullRect);
		MouseFilter = MouseFilterEnum.Stop;
		ProcessMode = ProcessModeEnum.Always;
		Visible = false;

		var panel = new PanelContainer { CustomMinimumSize = new Vector2(480, 0) };
		panel.AddThemeStyleboxOverride("panel", Ui.PanelStyle(20));
		AddChild(panel);

		var column = new VBoxContainer();
		column.AddThemeConstantOverride("separation", 10);
		panel.AddChild(column);

		var title = Ui.MakeLabel("Market", 32, Palette.Money);
		title.HorizontalAlignment = HorizontalAlignment.Center;
		column.AddChild(title);

		_money = Ui.MakeLabel(size: 20, colour: Palette.Money);
		_money.HorizontalAlignment = HorizontalAlignment.Center;
		column.AddChild(_money);

		_rows = new VBoxContainer();
		_rows.AddThemeConstantOverride("separation", 6);
		column.AddChild(_rows);

		_dishes = Ui.MakeLabel(size: 16);
		_dishes.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		column.AddChild(_dishes);

		var hint = Ui.MakeLabel("Stock keeps overnight. Buy before opening for today, or after closing for tomorrow.", 14);
		hint.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		hint.Modulate = new Color(1, 1, 1, 0.75f);
		column.AddChild(hint);

		_done = new Button { Text = "Done" };
		_done.AddThemeFontSizeOverride("font_size", 22);
		_done.Pressed += Close;
		column.AddChild(_done);

		if (GameState.Instance != null)
		{
			GameState.Instance.MoneyChanged += OnChanged;
			GameState.Instance.StockChanged += OnStockChanged;
		}
	}

	public override void _ExitTree()
	{
		if (GameState.Instance != null)
		{
			GameState.Instance.MoneyChanged -= OnChanged;
			GameState.Instance.StockChanged -= OnStockChanged;
		}
	}

	public void Open()
	{
		var state = GameState.Instance;
		if (state == null || Visible)
			return;

		foreach (var child in _rows.GetChildren())
			child.QueueFree();
		_rowWidgets.Clear();
		foreach (var ingredient in state.Ingredients)
			_rows.AddChild(MakeRow(ingredient));

		_wasPaused = GetTree().Paused;
		GetTree().Paused = true;
		Visible = true;
		Refresh();
		_done.GrabFocus();
	}

	public void Close()
	{
		if (!Visible)
			return;
		Visible = false;
		GetTree().Paused = _wasPaused;
	}

	private Control MakeRow(IngredientData ingredient)
	{
		var row = new HBoxContainer();
		row.AddThemeConstantOverride("separation", 10);

		row.AddChild(new TextureRect
		{
			Texture = ingredient.Icon,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			CustomMinimumSize = new Vector2(30, 30),
		});

		var name = Ui.MakeLabel($"{ingredient.DisplayName}  ({ingredient.Cost} each)", 18);
		name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		row.AddChild(name);

		var stock = Ui.MakeLabel(size: 18);
		stock.CustomMinimumSize = new Vector2(96, 0);
		row.AddChild(stock);

		var one = new Button { Text = "+1", CustomMinimumSize = new Vector2(48, 0) };
		one.Pressed += () => Buy(ingredient, 1);
		row.AddChild(one);

		var five = new Button { Text = "+5", CustomMinimumSize = new Vector2(48, 0) };
		five.Pressed += () => Buy(ingredient, 5);
		row.AddChild(five);

		_rowWidgets.Add((ingredient, stock, one, five));
		return row;
	}

	private void Buy(IngredientData ingredient, int units) => GameState.Instance?.BuyIngredient(ingredient, units);

	private void OnChanged(int _) => Refresh();
	private void OnStockChanged(string id, int count) => Refresh();

	private void Refresh()
	{
		var state = GameState.Instance;
		if (state == null || !Visible)
			return;

		_money.Text = $"You have {state.Money} coins" + (state.Today.Spent > 0 ? $"   (spent {state.Today.Spent} today)" : "");
		foreach (var (ingredient, stock, one, five) in _rowWidgets)
		{
			int count = state.GetStock(ingredient.Id);
			stock.Text = $"{count} in stock";
			stock.AddThemeColorOverride("font_color", count == 0 ? Palette.PatienceBad : Palette.Text);
			one.Disabled = !state.CanAfford(ingredient.Cost);
			five.Disabled = !state.CanAfford(ingredient.Cost * 5);
		}

		var dishes = state.Recipes.Where(r => r.IsDish && state.IsUnlocked(r))
			.Select(r => r.Output).GroupBy(i => i.Id).Select(g => g.First());
		_dishes.Text = "The shelves can make: " + string.Join(",  ",
			dishes.Select(d => $"{d.DisplayName} {Kitchen.PortionsInStock(d)}"));
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!Visible)
			return;
		if (@event.IsActionPressed("ui_cancel")
			|| @event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Enter or Key.KpEnter })
		{
			Close();
			GetViewport().SetInputAsHandled();
		}
	}
}
