using Godot;

namespace Kopitiam;

/// <summary>
/// Developer view: writes each agent's current state beside it and draws where
/// customers are still walking. Toggle with F3 (the toggle_debug action).
/// Put it after the café in the scene so it draws on top.
/// </summary>
[GlobalClass]
public partial class DebugOverlay : Node2D
{
	[Export] public bool StartVisible { get; set; }

	private const int FontSize = 14;
	private const int LineHeight = 16;
	private Font _font;

	public override void _Ready()
	{
		_font = GD.Load<Font>("res://assets/fonts/Fredoka-VariableFont_wdth,wght.ttf");
		Visible = StartVisible;
		ZIndex = 100;
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!@event.IsActionPressed("toggle_debug"))
			return;
		Visible = !Visible;
		GetViewport().SetInputAsHandled();
	}

	public override void _Process(double delta)
	{
		if (Visible)
			QueueRedraw();
	}

	public override void _Draw()
	{
		DrawLabel(new Vector2(16, GetViewportRect().Size.Y - 12), "Debug overlay (F3 to hide)");

		foreach (var node in GetTree().GetNodesInGroup(IDebugInfo.Group))
		{
			if (node is not (IDebugInfo info and Node2D agent))
				continue;

			var path = info.DebugPath;
			if (path.Length > 1)
			{
				var local = new Vector2[path.Length];
				for (int i = 0; i < path.Length; i++)
					local[i] = ToLocal(path[i]);
				DrawPolyline(local, Palette.Money, 2f);
			}

			// Beside the agent, vertically centred, so agents stacked in a column don't overlap.
			var lines = info.DebugText.Split('\n');
			var start = ToLocal(agent.GlobalPosition) + new Vector2(30, 5 - (lines.Length - 1) * LineHeight / 2f);
			for (int i = 0; i < lines.Length; i++)
				DrawLabel(start + new Vector2(0, i * LineHeight), lines[i]);
		}
	}

	private void DrawLabel(Vector2 at, string text)
	{
		DrawStringOutline(_font, at, text, HorizontalAlignment.Left, -1, FontSize, 4, Palette.Wall);
		DrawString(_font, at, text, HorizontalAlignment.Left, -1, FontSize, Palette.Text);
	}
}
