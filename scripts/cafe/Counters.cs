using System.Collections.Generic;
using Godot;

namespace Kopitiam;

/// <summary>
/// Makes every counter tile (except ones something else already uses, like the cash register) a place to
/// set one item down: interact holding something to put it down, with empty hands to pick it up.
/// Handy for getting sliced ham ready before the orders come in. Draws the items on the tiles.
/// Must come after the CashRegister in the scene, so the register's tile is already taken.
/// </summary>
[GlobalClass]
public partial class Counters : Node2D, IDebugInfo
{
	public const string Group = "counters";

	private CafeGrid _grid;
	private readonly Dictionary<Vector2I, ItemData> _items = new();

	/// <summary>Everything set down on the counters right now.</summary>
	public IEnumerable<ItemData> Items => _items.Values;

	public override void _Ready()
	{
		_grid = GetParent<CafeGrid>();
		Position = Vector2.Zero;
		AddToGroup(Group);
		AddToGroup(IDebugInfo.Group);
		foreach (var cell in _grid.CounterCells)
		{
			if (_grid.InteractableAt(cell) == null)
				_grid.SetInteractable(cell, new Spot(this, cell));
		}
	}

	public string DebugText => $"Counters: {_items.Count} items";

	private void Use(Vector2I cell, CafeOwner owner)
	{
		if (owner.HeldItem != null && !_items.ContainsKey(cell))
		{
			_items[cell] = owner.HeldItem;
			owner.HeldItem = null;
		}
		else if (owner.HeldItem == null && _items.Remove(cell, out var item))
		{
			owner.HeldItem = item;
		}
		QueueRedraw();
	}

	public override void _Draw()
	{
		foreach (var (cell, item) in _items)
		{
			if (item.Icon == null)
				continue;
			var at = _grid.CellToLocal(cell);
			DrawCircle(at, 19, Palette.Wall with { A = 0.6f });
			DrawTextureRect(item.Icon, new Rect2(at - new Vector2(15, 15), new Vector2(30, 30)), false, Palette.Item);
		}
	}

	private sealed class Spot : IInteractable
	{
		private readonly Counters _counters;
		private readonly Vector2I _cell;
		public Spot(Counters counters, Vector2I cell) { _counters = counters; _cell = cell; }
		public void Interact(CafeOwner owner) => _counters.Use(_cell, owner);
	}
}
