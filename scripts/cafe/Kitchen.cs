using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Kopitiam;

/// <summary>
/// Works out how many more of a dish the café can promise, so customers only order what can be made.
/// Counts every ingredient as raw units: what is on the shelves, plus what is already out in the kitchen
/// (held by the owner, on a station or on a counter, in any form), minus what customers waiting for food have ordered.
/// A sliced ham on the board still counts as one ham; a sandwich someone is waiting for uses one of each.
/// </summary>
public static class Kitchen
{
	/// <summary>Raw ingredient units not yet promised to a waiting customer, by ingredient id.</summary>
	public static Dictionary<string, int> FreeStock(SceneTree tree)
	{
		var state = GameState.Instance;
		var free = new Dictionary<string, int>();
		if (state == null)
			return free;

		foreach (var ingredient in state.Ingredients)
			free[ingredient.Id] = state.GetStock(ingredient.Id);

		void Add(ItemData item, int sign)
		{
			foreach (var (id, count) in state.RawNeeds(item))
				free[id] = free.GetValueOrDefault(id) + sign * count;
		}

		foreach (var owner in tree.GetNodesInGroup(CafeOwner.Group).OfType<CafeOwner>())
			if (owner.HeldItem != null)
				Add(owner.HeldItem, +1);
		foreach (var station in tree.GetNodesInGroup(KitchenStation.Group).OfType<KitchenStation>())
			foreach (var item in station.Items)
				Add(item, +1);
		foreach (var counters in tree.GetNodesInGroup(Counters.Group).OfType<Counters>())
			foreach (var item in counters.Items)
				Add(item, +1);
		foreach (var customer in tree.GetNodesInGroup(Customer.Group).OfType<Customer>())
			if (customer.IsAwaitingFood && customer.Order != null)
				Add(customer.Order, -1);

		return free;
	}

	/// <summary>How many more of this dish can be promised. int.MaxValue if it needs no ingredients.</summary>
	public static int PortionsLeft(SceneTree tree, ItemData dish) => PortionsLeft(FreeStock(tree), dish);

	public static int PortionsLeft(Dictionary<string, int> free, ItemData dish)
	{
		var needs = GameState.Instance?.RawNeeds(dish);
		if (needs == null || needs.Count == 0)
			return int.MaxValue;
		return Mathf.Max(0, needs.Min(n => free.GetValueOrDefault(n.Key) / n.Value));
	}

	/// <summary>Portions left from the shelves alone, ignoring the kitchen and customers. For the market and prep screen.</summary>
	public static int PortionsInStock(ItemData dish)
	{
		var state = GameState.Instance;
		if (state == null)
			return 0;
		var free = state.Ingredients.ToDictionary(i => i.Id, i => state.GetStock(i.Id));
		return PortionsLeft(free, dish);
	}
}
