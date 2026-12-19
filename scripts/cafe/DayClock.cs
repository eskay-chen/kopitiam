using Godot;

namespace Kopitiam;

/// <summary>
/// Runs one day, from DayStartHour (6am) to DayEndHour (2am), at RealSecondsPerHour real seconds
/// per in-game hour (all in BalanceData). The doors open at OpenHour and close at CloseHour;
/// after that the last customers finish, and the day runs on until DayEndHour, when DayFinished
/// fires so the summary can show. Call StartDay to run the next one.
/// Developer keys: F4 skips to opening, then closing, then the end of the day; F5 toggles 4x speed.
/// </summary>
[GlobalClass]
public partial class DayClock : Node
{
	public enum Phase
	{
		/// <summary>Morning, before the doors open.</summary>
		BeforeOpening,
		/// <summary>Doors open, customers arriving.</summary>
		Open,
		/// <summary>Doors closed, the last customers are finishing.</summary>
		Closing,
		/// <summary>Everyone has gone; the evening runs on until the day ends.</summary>
		AfterHours,
		/// <summary>The day is over (summary showing, or not started yet).</summary>
		Ended,
	}

	[Signal] public delegate void DoorsOpenedEventHandler();
	[Signal] public delegate void DoorsClosedEventHandler();
	[Signal] public delegate void DayFinishedEventHandler(int day);

	[Export] public CustomerManager Customers { get; set; }

	/// <summary>The clock in the running scene, for anything that wants the time of day.</summary>
	public static DayClock Instance { get; private set; }

	/// <summary>Open the first day as soon as the scene starts. Off when a preparation screen starts each day.</summary>
	[Export] public bool AutoStart { get; set; }

	/// <summary>How much faster than normal time runs while fast-forward (F5) is on.</summary>
	public const float FastForwardScale = 4f;

	private static BalanceData Balance => GameState.Instance?.Balance ?? _defaultBalance;
	private static readonly BalanceData _defaultBalance = new();

	public Phase Current { get; private set; } = Phase.Ended;

	/// <summary>Real seconds since the day started (at normal speed).</summary>
	public float Elapsed { get; private set; }

	/// <summary>The in-game hour as a fraction, from DayStartHour up to DayEndHour (may be past 24).</summary>
	public float Hour => Balance.DayStartHour + Elapsed / Mathf.Max(Balance.RealSecondsPerHour, 0.01f);

	/// <summary>0 when the day starts, 1 when it ends.</summary>
	public float DayProgress => Mathf.Clamp(
		(Hour - Balance.DayStartHour) / Mathf.Max(Balance.DayEndHour - Balance.DayStartHour, 0.01f), 0f, 1f);

	/// <summary>The in-game time of day, such as "09:37", to the minute.</summary>
	public string TimeText => FormatHour(Hour);

	public bool FastForward => Engine.TimeScale > 1.0;

	/// <summary>"21:00" for 21, "02:00" for 26.</summary>
	public static string FormatHour(float hour)
	{
		int minutes = (int)(hour * 60f);
		return $"{minutes / 60 % 24:00}:{minutes % 60:00}";
	}

	public override void _Ready()
	{
		if (AutoStart)
			CallDeferred(MethodName.StartDay);
	}

	public override void _EnterTree() => Instance = this;

	public override void _ExitTree()
	{
		Engine.TimeScale = 1.0;
		if (Instance == this)
			Instance = null;
	}

	/// <summary>The market is open before the doors open and after they close.</summary>
	public bool MarketOpen => Current is Phase.BeforeOpening or Phase.Closing or Phase.AfterHours;

	public void StartDay()
	{
		Elapsed = 0f;
		Current = Phase.BeforeOpening;
	}

	public override void _Process(double delta)
	{
		if (Current == Phase.Ended)
			return;

		Elapsed += (float)delta;
		var b = Balance;

		if (Current == Phase.BeforeOpening && Hour >= b.OpenHour)
		{
			Current = Phase.Open;
			Customers?.OpenDoors(GameState.Instance?.Day ?? 1);
			EmitSignal(SignalName.DoorsOpened);
		}

		if (Current == Phase.Open && Hour >= b.CloseHour)
		{
			Current = Phase.Closing;
			Customers?.CloseDoors();
			EmitSignal(SignalName.DoorsClosed);
		}

		if (Current == Phase.Closing && (Customers == null || Customers.IsEmpty))
			Current = Phase.AfterHours;

		if (Current == Phase.AfterHours && Hour >= b.DayEndHour)
			FinishDay();
	}

	private void FinishDay()
	{
		Current = Phase.Ended;
		EmitSignal(SignalName.DayFinished, GameState.Instance?.Day ?? 1);
	}

	/// <summary>
	/// F4: before opening, skip to opening time; while open, skip to closing time (the last
	/// customers still finish); after closing, end the day now. Anyone still inside then
	/// goes home at once and isn't counted as lost.
	/// </summary>
	private void SkipAhead()
	{
		switch (Current)
		{
			case Phase.BeforeOpening:
				SetHour(Balance.OpenHour);
				break;
			case Phase.Open:
				SetHour(Balance.CloseHour);
				break;
			default:
				Customers?.CloseDoors();
				Customers?.SendEveryoneHome();
				FinishDay();
				break;
		}
	}

	/// <summary>Jumps the clock to this hour. _Process opens or closes the doors on the next frame.</summary>
	private void SetHour(float hour) =>
		Elapsed = Mathf.Max(Elapsed, (hour - Balance.DayStartHour) * Balance.RealSecondsPerHour);

	/// <summary>Developer keys: F4 skips ahead (see SkipAhead), F5 toggles fast-forward.</summary>
	public override void _UnhandledInput(InputEvent @event)
	{
		if (@event is not InputEventKey { Pressed: true, Echo: false } key)
			return;

		switch (key.Keycode)
		{
			case Key.F4 when Current != Phase.Ended:
				SkipAhead();
				GetViewport().SetInputAsHandled();
				break;
			case Key.F5:
				Engine.TimeScale = FastForward ? 1.0 : FastForwardScale;
				GetViewport().SetInputAsHandled();
				break;
		}
	}
}
