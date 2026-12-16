using System.Collections.Generic;
using Godot;

namespace Kopitiam;

/// <summary>
/// The end-of-day card: earnings, customers served and lost, and how each friendship changed.
/// Appears when the DayClock finishes a day; "Next day" (or Enter) starts the next one.
/// </summary>
[GlobalClass]
public partial class DaySummary : CenterContainer
{
	[Export] public DayClock Clock { get; set; }
	[Export] public CustomerManager Customers { get; set; }

	private VBoxContainer _lines;
	private Label _title;
	private Button _next;

	public override void _Ready()
	{
		SetAnchorsPreset(LayoutPreset.FullRect);
		MouseFilter = MouseFilterEnum.Stop;
		Visible = false;

		var panel = new PanelContainer { CustomMinimumSize = new Vector2(380, 0) };
		panel.AddThemeStyleboxOverride("panel", Ui.PanelStyle(20));
		AddChild(panel);

		var column = new VBoxContainer();
		column.AddThemeConstantOverride("separation", 10);
		panel.AddChild(column);

		_title = Ui.MakeLabel(size: 32, colour: Palette.Money);
		_title.HorizontalAlignment = HorizontalAlignment.Center;
		column.AddChild(_title);

		_lines = new VBoxContainer();
		_lines.AddThemeConstantOverride("separation", 4);
		column.AddChild(_lines);

		_next = new Button { Text = "Next day" };
		_next.AddThemeFontSizeOverride("font_size", 22);
		_next.Pressed += OnNextDay;
		column.AddChild(_next);

		if (Clock != null)
			Clock.DayFinished += ShowSummary;
	}

	public override void _ExitTree()
	{
		if (Clock != null)
			Clock.DayFinished -= ShowSummary;
	}

	private void ShowSummary(int day)
	{
		var state = GameState.Instance;
		if (state == null)
			return;
		var today = state.Today;

		_title.Text = $"Day {day} done";
		foreach (var child in _lines.GetChildren())
			child.QueueFree();

		AddLine($"Earnings: +{today.Earnings}   (total {state.Money})", Palette.Money);
		AddLine($"Customers served: {today.Served}");
		AddLine($"Customers lost: {today.Lost}", today.Lost > 0 ? Palette.PatienceBad : Palette.Text);
		if (today.Lost > 0)
			AddLine($"    {today.GaveUp} gave up waiting, {today.TurnedAway} found the queue full", Palette.Text, 15);

		AddLine("Friendship", Palette.Friendship, 20);
		if (Customers != null)
		{
			foreach (var person in Customers.Townsfolk)
			{
				if (person == null || !person.IsRegular)
					continue;
				int change = today.FriendshipChange.GetValueOrDefault(person.Id);
				string delta = change > 0 ? $"+{change}" : change < 0 ? change.ToString() : "no change";
				AddLine($"    {person.DisplayName}: {delta}  ({state.GetFriendship(person.Id)}/{GameState.MaxFriendship})",
					change > 0 ? person.Colour : change < 0 ? Palette.PatienceBad : Palette.Text, 17);
			}
		}

		Visible = true;
		_next.GrabFocus();
	}

	private void AddLine(string text, Color? colour = null, int size = 19) => _lines.AddChild(Ui.MakeLabel(text, size, colour));

	private void OnNextDay()
	{
		if (!Visible)
			return;
		Visible = false;
		GameState.Instance?.StartNextDay();
		Clock?.StartDay();
	}
}
