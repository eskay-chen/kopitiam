using Godot;

namespace Kopitiam;

/// <summary>Shows the day number, the in-game time, and a line saying whether the doors are open,
/// and a bar for how much of the day is left.</summary>
[GlobalClass]
public partial class ClockDisplay : VBoxContainer
{
	[Export] public DayClock Clock { get; set; }

	private Label _day;
	private Label _time;
	private Label _status;
	private ProgressBar _bar;

	public override void _Ready()
	{
		AddThemeConstantOverride("separation", 2);
		_day = Ui.MakeLabel(size: 20);
		_time = Ui.MakeLabel(size: 30);
		_status = Ui.MakeLabel(size: 16);
		_bar = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new Vector2(150, 8), MaxValue = 1 };
		_bar.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = Palette.Wall });
		_bar.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = Palette.Money });
		AddChild(_day);
		AddChild(_time);
		AddChild(_status);
		AddChild(_bar);
	}

	public override void _Process(double delta)
	{
		if (Clock == null)
			return;

		var b = GameState.Instance?.Balance;
		var state = GameState.Instance;
		string day = state == null ? "Day 1" : $"Day {state.Day}, {state.WeekdayName[..3]}";
		_day.Text = Clock.FastForward ? $"{day}   {DayClock.FastForwardScale:0}x" : day;
		_time.Text = Clock.Current == DayClock.Phase.Ended ? "Closed" : Clock.TimeText;
		_bar.Value = 1f - Clock.DayProgress;

		// Yellow for the last hour before the doors close.
		bool closingSoon = Clock.Current == DayClock.Phase.Open && b != null && Clock.Hour >= b.CloseHour - 1f;
		_time.AddThemeColorOverride("font_color", closingSoon ? Palette.PatienceLow : Palette.Text);

		_status.Text = Clock.Current switch
		{
			DayClock.Phase.BeforeOpening when b != null => $"Opens at {DayClock.FormatHour(b.OpenHour)}",
			DayClock.Phase.Open when b != null => $"Open until {DayClock.FormatHour(b.CloseHour)}",
			DayClock.Phase.Closing => "Closing",
			DayClock.Phase.AfterHours => "Closed for the night",
			_ => "",
		};
	}
}
