using Godot;

namespace Kopitiam;

/// <summary>
/// The end of chapter one: shown instead of the next day once a hire is affordable
/// and the queue overflowed. Shows how the chapter went and how long it took to play.
/// </summary>
[GlobalClass]
public partial class EndCard : CenterContainer
{
	private VBoxContainer _lines;
	private Button _again;

	public override void _Ready()
	{
		SetAnchorsPreset(LayoutPreset.FullRect);
		MouseFilter = MouseFilterEnum.Stop;
		ProcessMode = ProcessModeEnum.Always;
		Visible = false;

		var panel = new PanelContainer { CustomMinimumSize = new Vector2(480, 0) };
		panel.AddThemeStyleboxOverride("panel", Ui.PanelStyle(28));
		AddChild(panel);

		var column = new VBoxContainer();
		column.AddThemeConstantOverride("separation", 12);
		panel.AddChild(column);

		var title = Ui.MakeLabel("You need help", 40, Palette.Money);
		title.HorizontalAlignment = HorizontalAlignment.Center;
		column.AddChild(title);

		_lines = new VBoxContainer();
		_lines.AddThemeConstantOverride("separation", 6);
		column.AddChild(_lines);

		_again = new Button { Text = "Play again" };
		_again.AddThemeFontSizeOverride("font_size", 22);
		_again.Pressed += OnPlayAgain;
		column.AddChild(_again);

		var quit = new Button { Text = "Quit" };
		quit.AddThemeFontSizeOverride("font_size", 18);
		quit.Pressed += () => GetTree().Quit();
		column.AddChild(quit);
	}

	public void Open()
	{
		var state = GameState.Instance;
		GetTree().Paused = true;

		foreach (var child in _lines.GetChildren())
			child.QueueFree();

		AddLine("The queue is spilling out of the door, and one pair of hands is not enough any more.", Palette.Text, 18);
		AddLine("You have saved enough to hire your first helper.", Palette.Text, 18);
		AddLine("End of chapter one", Palette.Friendship, 22);
		if (state != null)
		{
			int minutes = (int)(state.PlaySeconds / 60);
			int seconds = (int)state.PlaySeconds % 60;
			AddLine($"Days: {state.Day}     Coins: {state.Money}", Palette.Money, 18);
			AddLine($"Time played: {minutes}:{seconds:00}", Palette.Text, 18);
		}

		Visible = true;
		_again.GrabFocus();
	}

	private void AddLine(string text, Color colour, int size)
	{
		var label = Ui.MakeLabel(text, size, colour);
		label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		label.HorizontalAlignment = HorizontalAlignment.Center;
		_lines.AddChild(label);
	}

	private void OnPlayAgain()
	{
		GameState.Instance?.ResetChapter();
		GetTree().Paused = false;
		GetTree().ReloadCurrentScene();
	}
}
