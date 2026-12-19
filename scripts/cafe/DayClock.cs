using Godot;

namespace Kopitiam;

/// <summary>
/// Runs one day of service. The doors open for ServiceSeconds of real time, shown as an
/// in-game clock from OpenHour to CloseHour. Then the doors close, the last customers finish,
/// and DayFinished fires so the summary can show. Call StartDay to run the next one.
/// </summary>
[GlobalClass]
public partial class DayClock : Node
{
	public enum Phase { Open, Closing, Closed }

	[Signal] public delegate void DoorsClosedEventHandler();
	[Signal] public delegate void DayFinishedEventHandler(int day);

	[Export] public CustomerManager Customers { get; set; }

	/// <summary>Real seconds the doors stay open each day (BalanceData.ServiceSeconds).</summary>
	public float ServiceSeconds => GameState.Instance?.Balance.ServiceSeconds ?? 180f;

	[Export(PropertyHint.Range, "0,24")] public int OpenHour { get; set; } = 7;
	[Export(PropertyHint.Range, "0,24")] public int CloseHour { get; set; } = 14;

	/// <summary>Open the first day as soon as the scene starts. Off when a preparation screen starts each day.</summary>
	[Export] public bool AutoStart { get; set; }

	public Phase Current { get; private set; } = Phase.Closed;
	public float Elapsed { get; private set; }

	/// <summary>0 when the doors open, 1 when they close.</summary>
	public float Progress => ServiceSeconds <= 0f ? 1f : Mathf.Clamp(Elapsed / ServiceSeconds, 0f, 1f);

	/// <summary>The in-game time of day, such as "09:30", in steps of 10 minutes.</summary>
	public string TimeText
	{
		get
		{
			float hours = Mathf.Lerp(OpenHour, CloseHour, Progress);
			int minutes = (int)(hours * 60f) / 10 * 10;
			return $"{minutes / 60:00}:{minutes % 60:00}";
		}
	}

	public override void _Ready()
	{
		if (AutoStart)
			CallDeferred(MethodName.StartDay);
	}

	public void StartDay()
	{
		Elapsed = 0f;
		Current = Phase.Open;
		Customers?.OpenDoors(GameState.Instance?.Day ?? 1);
	}

	public override void _Process(double delta)
	{
		switch (Current)
		{
			case Phase.Open:
				Elapsed += (float)delta;
				if (Elapsed >= ServiceSeconds)
				{
					Current = Phase.Closing;
					Customers?.CloseDoors();
					EmitSignal(SignalName.DoorsClosed);
				}
				break;
			case Phase.Closing when Customers == null || Customers.IsEmpty:
				Current = Phase.Closed;
				EmitSignal(SignalName.DayFinished, GameState.Instance?.Day ?? 1);
				break;
		}
	}

	/// <summary>Developer shortcut: F4 skips to closing time.</summary>
	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.F4 } && Current == Phase.Open)
		{
			Elapsed = ServiceSeconds;
			GetViewport().SetInputAsHandled();
		}
	}
}
