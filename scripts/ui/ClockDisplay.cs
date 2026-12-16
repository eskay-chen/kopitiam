using Godot;

namespace Kopitiam;

/// <summary>Shows the day number, the in-game time, and a bar for how much of service is left.</summary>
[GlobalClass]
public partial class ClockDisplay : VBoxContainer
{
	[Export] public DayClock Clock { get; set; }

	private Label _day;
	private Label _time;
	private ProgressBar _bar;

	public override void _Ready()
	{
		AddThemeConstantOverride("separation", 2);
		_day = Ui.MakeLabel(size: 20);
		_time = Ui.MakeLabel(size: 30);
		_bar = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new Vector2(150, 8), MaxValue = 1 };
		_bar.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = Palette.Wall });
		_bar.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = Palette.Money });
		AddChild(_day);
		AddChild(_time);
		AddChild(_bar);
	}

	public override void _Process(double delta)
	{
		if (Clock == null)
			return;

		_day.Text = $"Day {GameState.Instance?.Day ?? 1}";
		_bar.Value = 1f - Clock.Progress;
		switch (Clock.Current)
		{
			case DayClock.Phase.Open:
				_time.Text = Clock.TimeText;
				_time.AddThemeColorOverride("font_color", Clock.Progress > 0.85f ? Palette.PatienceLow : Palette.Text);
				break;
			case DayClock.Phase.Closing:
				_time.Text = "Closing";
				_time.AddThemeColorOverride("font_color", Palette.PatienceLow);
				break;
			default:
				_time.Text = "Closed";
				_time.AddThemeColorOverride("font_color", Palette.Text);
				break;
		}
	}
}
