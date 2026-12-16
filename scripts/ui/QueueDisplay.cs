using Godot;

namespace Kopitiam;

/// <summary>
/// How many people are waiting in the queue, and how many walked off today because it was full.
/// Turns yellow when the queue is nearly full and red when it is full, so you can see when you can't keep up.
/// </summary>
[GlobalClass]
public partial class QueueDisplay : VBoxContainer
{
	[Export] public CustomerManager Customers { get; set; }

	private Label _queue;
	private Label _lost;

	public override void _Ready()
	{
		AddThemeConstantOverride("separation", 0);
		_queue = Ui.MakeLabel(size: 20);
		_lost = Ui.MakeLabel(size: 15, colour: Palette.PatienceBad);
		AddChild(_queue);
		AddChild(_lost);
	}

	public override void _Process(double delta)
	{
		if (Customers == null)
			return;

		int length = Customers.QueueLength;
		int capacity = Customers.QueueCapacity;
		_queue.Text = $"Queue {length}/{capacity}";
		var colour = length >= capacity ? Palette.PatienceBad
			: length >= capacity - 2 ? Palette.PatienceLow
			: Palette.Text;
		_queue.AddThemeColorOverride("font_color", colour);

		var today = GameState.Instance?.Today;
		int lost = today?.Lost ?? 0;
		_lost.Visible = lost > 0;
		_lost.Text = $"Lost today: {lost}";
	}
}
