using Godot;

namespace Kopitiam;

/// <summary>
/// Week 1 stand-in customer: stands at the order spot and loops
/// wants to order → waiting for the item → paid (+ pop-up) → wants to order again.
/// The owner talks to it by facing the counter tile in front of it.
/// The real customer (walk in, queue, patience, seats) builds on this next.
/// </summary>
[GlobalClass]
public partial class Customer : Node2D, IInteractable
{
	public enum CustomerState { WantsToOrder, WaitingForItem, Paid }

	/// <summary>What this customer orders.</summary>
	[Export] public ItemData Wants { get; set; }

	/// <summary>Seconds the "+" pop-up shows before the customer orders again.</summary>
	[Export] public float ResetDelay { get; set; } = 1.5f;

	public CustomerState State { get; private set; } = CustomerState.WantsToOrder;

	private CafeGrid _grid;
	private Texture2D _icon;
	private Font _font;
	private Vector2I _counterCell;
	private float _timer;

	public override void _Ready()
	{
		_grid = GetParent<CafeGrid>();
		_icon = GD.Load<Texture2D>("res://assets/icons/customer.svg");
		_font = GD.Load<Font>("res://assets/fonts/Fredoka-VariableFont_wdth,wght.ttf");

		Position = _grid.CellToLocal(_grid.OrderCell);
		_counterCell = _grid.OrderCell + Vector2I.Up;
		_grid.SetInteractable(_counterCell, this);
	}

	public override void _ExitTree() => _grid?.ClearInteractable(_counterCell, this);

	public override void _Process(double delta)
	{
		if (State != CustomerState.Paid)
			return;

		_timer += (float)delta;
		if (_timer >= ResetDelay)
			State = CustomerState.WantsToOrder;
		QueueRedraw();
	}

	public void Interact(CafeOwner owner)
	{
		if (Wants == null)
		{
			GD.PushWarning($"{Name} has no Wants item set.");
			return;
		}

		switch (State)
		{
			case CustomerState.WantsToOrder:
				State = CustomerState.WaitingForItem;
				GD.Print($"Order taken: {Wants.DisplayName}");
				break;
			case CustomerState.WaitingForItem when owner.HeldItem?.Id == Wants.Id:
				owner.HeldItem = null;
				State = CustomerState.Paid;
				_timer = 0f;
				GD.Print($"Served {Wants.DisplayName} (+{Wants.Price})");
				break;
		}

		QueueRedraw();
	}

	public override void _Draw()
	{
		DrawTextureRect(_icon, new Rect2(-28, -28, 56, 56), false, Palette.Customer);

		var bubble = new Vector2(20, -24);
		switch (State)
		{
			case CustomerState.WantsToOrder:
				DrawCircle(bubble, 12, Palette.Text);
				DrawString(_font, bubble + new Vector2(-4, 7), "!", HorizontalAlignment.Left, -1, 20, Palette.Wall);
				break;
			case CustomerState.WaitingForItem when Wants?.Icon != null:
				DrawCircle(bubble, 14, Palette.Text);
				DrawTextureRect(Wants.Icon, new Rect2(bubble - new Vector2(10, 10), new Vector2(20, 20)), false, Palette.Wall);
				break;
			case CustomerState.Paid:
				float rise = _timer / ResetDelay * 20f;
				var at = new Vector2(-12, -30 - rise);
				string text = $"+{Wants.Price}";
				DrawStringOutline(_font, at, text, HorizontalAlignment.Left, -1, 26, 6, Palette.Wall);
				DrawString(_font, at, text, HorizontalAlignment.Left, -1, 26, Palette.Money);
				break;
		}
	}
}
