using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Kopitiam;

/// <summary>
/// The end-of-day card: earnings and market spending, customers served and lost, the rating change,
/// ingredients that ran out and when, recipes unlocked, and how each friendship changed. Appears when the DayClock finishes a day.
/// "Next day" (or Enter) opens the PrepScreen; once the chapter is complete it opens the EndCard instead.
/// </summary>
[GlobalClass]
public partial class DaySummary : CenterContainer
{
	[Export] public DayClock Clock { get; set; }
	[Export] public CustomerManager Customers { get; set; }
	[Export] public PrepScreen Prep { get; set; }
	[Export] public EndCard End { get; set; }

	private VBoxContainer _lines;
	private Label _title;
	private Button _next;

	public override void _Ready()
	{
		SetAnchorsPreset(LayoutPreset.FullRect);
		MouseFilter = MouseFilterEnum.Stop;
		ProcessMode = ProcessModeEnum.Always;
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
		if (today.Spent > 0)
			AddLine($"    Spent {today.Spent} at the market", Palette.Text, 15);
		AddLine($"Customers served: {today.Served}   ({today.FastServed} fast)");
		AddLine($"Customers lost: {today.Lost}", today.Lost > 0 ? Palette.PatienceBad : Palette.Text);
		if (today.Lost > 0)
			AddLine($"    {today.GaveUp} gave up waiting, {today.TurnedAway} found the queue full, {today.SoldOut} found us sold out",
				Palette.Text, 15);

		float change = today.RatingChange;
		string ratingDelta = Mathf.Abs(change) < 0.05f ? "no change" : change > 0 ? $"+{change:0.0}" : $"{change:0.0}";
		AddLine($"Rating: {state.Rating:0.0} stars  ({ratingDelta})",
			change >= 0.05f ? Palette.Money : change <= -0.05f ? Palette.PatienceBad : Palette.Text);

		// Word of mouth: how busy tomorrow will be compared with today.
		int before = state.ExpectedCustomers(today.StartRating);
		int after = state.ExpectedCustomers(state.Rating);
		if (after > before)
			AddLine($"Word is spreading: about {after} customers tomorrow (about {before} today)", Palette.Customer, 17);
		else if (after < before)
			AddLine($"Fewer people will come: about {after} tomorrow (about {before} today)", Palette.PatienceBad, 17);

		if (today.RanOut.Count > 0)
		{
			var names = today.RanOut.Select(r =>
				$"{state.Ingredients.FirstOrDefault(i => i.Id == r.Key)?.DisplayName ?? r.Key} at {r.Value}");
			AddLine($"Ran out of: {string.Join(", ", names)}", Palette.PatienceLow, 17);
		}

		var popUps = new List<Control>();
		foreach (var (recipe, from) in today.Unlocks)
			popUps.Add(AddLine($"New recipe: {recipe.Output?.DisplayName}!  {from.DisplayName} shared it with you", Palette.Money, 21));

		AddLine("Friendship", Palette.Friendship, 20);
		if (Customers != null)
		{
			foreach (var person in Customers.Townsfolk)
			{
				if (person == null || !person.IsRegular)
					continue;
				int friendship = today.FriendshipChange.GetValueOrDefault(person.Id);
				string delta = friendship > 0 ? $"+{friendship}" : friendship < 0 ? friendship.ToString() : "no change";
				AddLine($"    {person.DisplayName}: {delta}  ({state.GetFriendship(person.Id)}/{GameState.MaxFriendship})",
					friendship > 0 ? person.Colour : friendship < 0 ? Palette.PatienceBad : Palette.Text, 17);
			}
		}

		if (state.ChapterComplete)
		{
			popUps.Add(AddLine("The queue overflowed and you can afford a helper...", Palette.Money, 19));
			_next.Text = "Continue";
		}
		else
		{
			_next.Text = "Next day";
		}

		GetTree().Paused = true;
		Visible = true;
		_next.GrabFocus();
		PopIn(popUps);
	}

	private Label AddLine(string text, Color? colour = null, int size = 19)
	{
		var label = Ui.MakeLabel(text, size, colour);
		_lines.AddChild(label);
		return label;
	}

	/// <summary>Big news lines (unlocks, chapter end) pop in one after another once the card is up.</summary>
	private void PopIn(List<Control> lines)
	{
		for (int i = 0; i < lines.Count; i++)
		{
			var line = lines[i];
			line.Modulate = Colors.Transparent;
			var tween = line.CreateTween().SetPauseMode(Tween.TweenPauseMode.Process);
			tween.TweenInterval(0.4 + 0.5 * i);
			tween.TweenCallback(Callable.From(() =>
			{
				line.PivotOffset = new Vector2(0, line.Size.Y / 2f);
				line.Scale = new Vector2(1.4f, 1.4f);
			}));
			tween.TweenProperty(line, "modulate", Colors.White, 0.15);
			tween.Parallel().TweenProperty(line, "scale", Vector2.One, 0.45)
				.SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out);
		}
	}

	private void OnNextDay()
	{
		if (!Visible)
			return;
		Visible = false;
		var state = GameState.Instance;
		if (state != null && state.ChapterComplete && End != null)
		{
			End.Open();
			return;
		}

		state?.StartNextDay();
		if (Prep != null)
			Prep.Open();
		else
		{
			GetTree().Paused = false;
			Clock?.StartDay();
		}
	}
}
