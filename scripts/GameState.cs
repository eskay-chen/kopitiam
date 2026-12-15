using Godot;

namespace Kopitiam;

/// <summary>
/// Game-wide state that outlives any one scene. Registered as the GameState autoload,
/// so it is always at /root/GameState; use GameState.Instance from code.
/// </summary>
public partial class GameState : Node
{
	public static GameState Instance { get; private set; }

	[Signal] public delegate void MoneyChangedEventHandler(int money);

	public int Money { get; private set; }

	public override void _EnterTree() => Instance = this;

	public override void _ExitTree()
	{
		if (Instance == this)
			Instance = null;
	}

	public void AddMoney(int amount)
	{
		if (amount == 0)
			return;
		Money += amount;
		EmitSignal(SignalName.MoneyChanged, Money);
	}
}
