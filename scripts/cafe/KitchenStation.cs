using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Kopitiam;

/// <summary>
/// A kitchen station: the coffee machine, the chopping board, the assembly board, the toaster.
/// Carry an item to it and interact to put it on. Once everything one of its Recipes needs is on the
/// station, it works for the recipe's BrewTime: on its own for a machine, or, for a NeedsHands station
/// like the chopping board, only while the owner stands facing it holding interact; then interact with empty hands to pick up
/// the result. Interact with empty hands before then to take the last item back off.
/// Something the station has no use for is refused (a red flash).
/// A finished dish (one customers order) can only be picked up onto a clean dish carried from the DishRack;
/// with empty hands it stays on the station and "Bring a clean dish" shows. In-between items (sliced ham)
/// are picked up with empty hands.
/// Claims its Cell on the parent CafeGrid and draws itself: what is on it, missing inputs as faint icons,
/// a progress bar, and the finished item. Drawn dimmed when nothing it makes is needed for today's menu,
/// and with a "?" while none of its recipes are unlocked.
/// </summary>
[GlobalClass]
public partial class KitchenStation : Node2D, IInteractable, IDebugInfo
{
	public enum StationState { Idle, Working, Ready }

	/// <summary>What this station can make. Each starts when exactly its inputs are on the station.</summary>
	[Export] public Godot.Collections.Array<RecipeData> Recipes { get; set; } = new();

	/// <summary>Grid cell the station stands on. Must be plain floor next to where the owner can stand.</summary>
	[Export] public Vector2I Cell { get; set; } = new(4, 1);

	/// <summary>Picture on the station. Leave empty to show the first recipe's output icon.</summary>
	[Export] public Texture2D StationIcon { get; set; }

	/// <summary>Known from day 1. Leave off for a station whose recipe a townsperson shares later.</summary>
	[Export] public bool StartsUnlocked { get; set; } = true;

	/// <summary>Works only while the owner holds interact facing it (chopping), not by itself (a coffee machine).</summary>
	[Export] public bool NeedsHands { get; set; }

	public const string Group = "kitchen_stations";

	public StationState State { get; private set; } = StationState.Idle;

	/// <summary>The recipe being worked on or finished, or null while idle.</summary>
	public RecipeData Current { get; private set; }

	/// <summary>0 to 1 while working.</summary>
	public float Progress => _cookTime <= 0f ? 1f : Mathf.Clamp(_elapsed / _cookTime, 0f, 1f);

	/// <summary>True once at least one of its recipes is unlocked.</summary>
	public bool IsUnlocked => UnlockedRecipes.Any();

	public IEnumerable<RecipeData> UnlockedRecipes =>
		Recipes.Where(r => r?.Output != null && (GameState.Instance?.IsUnlocked(r) ?? true));

	/// <summary>Something it makes is on today's menu, or goes into something that is.</summary>
	public bool NeededToday
	{
		get
		{
			var state = GameState.Instance;
			return state == null || UnlockedRecipes.Any(r => state.IsNeededToday(r.Output));
		}
	}

	/// <summary>Items on the station right now: its inputs, or the finished output.</summary>
	public IEnumerable<ItemData> Items => State == StationState.Ready && Current != null
		? new[] { Current.Output }
		: _contents;

	private const float RejectFlashTime = 0.35f;
	private const float NoDishTime = 1.5f;

	private readonly List<ItemData> _contents = new();
	private CafeGrid _grid;
	private float _elapsed;
	private float _cookTime;
	private float _rejectTimer;
	private float _noDishTimer;
	private Font _font;
	private bool _wasNeeded = true;
	private bool _wasUnlocked = true;

	public override void _Ready()
	{
		_grid = GetParent<CafeGrid>();
		Position = _grid.CellToLocal(Cell);
		_grid.AddStation(Cell);
		_grid.SetInteractable(Cell, this);
		_font = GD.Load<Font>("res://assets/fonts/Fredoka-VariableFont_wdth,wght.ttf");
		AddToGroup(IDebugInfo.Group);
		AddToGroup(Group);

		var state = GameState.Instance;
		foreach (var recipe in Recipes)
		{
			state?.RegisterRecipe(recipe);
			if (StartsUnlocked)
				state?.UnlockQuietly(recipe);
		}
	}

	public string DebugText
	{
		get
		{
			if (!IsUnlocked)
				return $"{Name}\nLocked";
			string on = _contents.Count == 0 ? "empty" : string.Join(", ", _contents.Select(i => i.DisplayName));
			return State switch
			{
				StationState.Working => $"{Name}\n{Current.Id} {Progress:P0} of {_cookTime:0.0}s",
				StationState.Ready => $"{Name}\n{Current.Output.DisplayName} ready",
				_ => $"{Name}\n{on}{(NeededToday ? "" : " (not needed today)")}",
			};
		}
	}

	public override void _ExitTree()
	{
		_grid?.ClearInteractable(Cell, this);
		_grid?.RemoveStation(Cell);
	}

	public override void _Process(double delta)
	{
		bool needed = NeededToday;
		bool unlocked = IsUnlocked;
		if (needed != _wasNeeded || unlocked != _wasUnlocked)
		{
			_wasNeeded = needed;
			_wasUnlocked = unlocked;
			QueueRedraw();
		}

		if (_rejectTimer > 0f || _noDishTimer > 0f)
		{
			_rejectTimer -= (float)delta;
			_noDishTimer -= (float)delta;
			QueueRedraw();
		}

		if (State != StationState.Working)
			return;

		if (NeedsHands)
		{
			var owner = GetTree().GetFirstNodeInGroup(CafeOwner.Group) as CafeOwner;
			if (owner == null || !owner.IsWorkingAt(Cell))
				return;
			owner.MarkWorking();
		}

		_elapsed += (float)delta;
		if (_elapsed >= _cookTime)
			Finish();
		QueueRedraw();
	}

	public void Interact(CafeOwner owner)
	{
		if (!IsUnlocked)
		{
			Reject();
			return;
		}

		var held = owner.HeldItem;
		switch (State)
		{
			case StationState.Working when NeedsHands:
				break; // pressing again to carry on chopping
			case StationState.Ready when Current.IsDish && held?.Id == DishRack.CleanDishId:
				owner.HeldItem = Current.Output;
				State = StationState.Idle;
				Current = null;
				break;
			case StationState.Ready when Current.IsDish:
				Reject();
				_noDishTimer = NoDishTime;
				break;
			case StationState.Ready when held == null:
				owner.HeldItem = Current.Output;
				State = StationState.Idle;
				Current = null;
				break;
			case StationState.Idle when held != null && Accepts(held):
				_contents.Add(held);
				owner.HeldItem = null;
				TryStart();
				break;
			case StationState.Idle when held == null && _contents.Count > 0:
				owner.HeldItem = _contents[^1];
				_contents.RemoveAt(_contents.Count - 1);
				break;
			case StationState.Idle when held == null:
				// A recipe with no inputs starts from empty hands.
				if (!TryStart())
					Reject();
				break;
			default:
				Reject();
				break;
		}

		QueueRedraw();
	}

	/// <summary>True if adding this item still leaves the station on its way to some recipe.</summary>
	public bool Accepts(ItemData item) =>
		UnlockedRecipes.Any(r => FitsInto(_contents.Append(item), r));

	/// <summary>Every item in <paramref name="items"/> is an input of the recipe, counting repeats.</summary>
	private static bool FitsInto(IEnumerable<ItemData> items, RecipeData recipe)
	{
		var left = recipe.Inputs.Where(i => i != null).Select(i => i.Id).ToList();
		foreach (var item in items)
		{
			if (!left.Remove(item.Id))
				return false;
		}
		return true;
	}

	private static bool Matches(List<ItemData> items, RecipeData recipe) =>
		items.Count == recipe.Inputs.Count(i => i != null) && FitsInto(items, recipe);

	private bool TryStart()
	{
		var recipe = UnlockedRecipes.FirstOrDefault(r => Matches(_contents, r));
		if (recipe == null)
			return false;

		Current = recipe;
		_elapsed = 0f;
		_cookTime = recipe.BrewTime;
		State = StationState.Working;
		if (_cookTime <= 0f)
			Finish();
		return true;
	}

	private void Finish()
	{
		_contents.Clear();
		State = StationState.Ready;
	}

	private void Reject() => _rejectTimer = RejectFlashTime;

	/// <summary>The inputs still missing, if only one recipe fits what is on the station so far.</summary>
	private List<ItemData> MissingInputs()
	{
		if (_contents.Count == 0 || State != StationState.Idle)
			return new List<ItemData>();
		var fits = UnlockedRecipes.Where(r => FitsInto(_contents, r)).ToList();
		if (fits.Count != 1)
			return new List<ItemData>();

		var missing = fits[0].Inputs.Where(i => i != null).ToList();
		foreach (var item in _contents)
			missing.RemoveAt(missing.FindIndex(i => i.Id == item.Id));
		return missing;
	}

	public override void _Draw()
	{
		const float half = CafeGrid.TileSize / 2f;

		var tile = new Rect2(-half, -half, CafeGrid.TileSize, CafeGrid.TileSize);
		DrawRect(tile.Grow(-4), Palette.Furniture.Darkened(0.3f));
		if (_rejectTimer > 0f)
			DrawRect(tile.Grow(-3), Palette.PatienceBad, false, 3f);

		if (!IsUnlocked)
		{
			// Not learned yet: an empty station with a question mark.
			DrawRect(tile.Grow(-4), Palette.Wall, false, 2f);
			DrawString(_font, new Vector2(-9, 13), "?", HorizontalAlignment.Left, -1, 36, Palette.Furniture);
			return;
		}

		var icon = StationIcon ?? Recipes.FirstOrDefault(r => r?.Output != null)?.Output.Icon;
		bool busy = State != StationState.Idle || _contents.Count > 0;
		var tint = NeededToday ? Palette.Item : Palette.Item with { A = 0.25f };
		if (busy)
			tint.A *= 0.35f; // fade the station picture behind what is on it
		if (icon != null)
			DrawTextureRect(icon, tile.Grow(-8), false, tint);

		// What is on the station, then any missing inputs as faint icons.
		var row = _contents.Select(i => (i, 1f)).Concat(MissingInputs().Select(i => (i, 0.3f))).ToList();
		if (State != StationState.Ready && row.Count > 0)
		{
			const float size = 20f;
			float x = -row.Count * size / 2f;
			var back = new Rect2(x - 3, -size / 2f - 3, row.Count * size + 6, size + 6);
			DrawRect(back, Palette.Wall with { A = 0.8f });
			foreach (var (item, alpha) in row)
			{
				if (item.Icon != null)
					DrawTextureRect(item.Icon, new Rect2(x, -size / 2f, size, size), false, Palette.Item with { A = alpha });
				x += size;
			}
		}

		if (State == StationState.Working)
		{
			var back = new Rect2(-24, half - 12, 48, 8);
			DrawRect(back, Palette.Wall);
			DrawRect(new Rect2(back.Position, new Vector2(back.Size.X * Progress, back.Size.Y)), Palette.Item);
		}
		else if (State == StationState.Ready && Current.Output.Icon != null)
		{
			// The finished item waiting on the station.
			DrawCircle(Vector2.Zero, 20, Palette.Money);
			DrawTextureRect(Current.Output.Icon, new Rect2(-15, -15, 30, 30), false, Palette.Wall);
		}

		if (_noDishTimer > 0f)
		{
			const string text = "Bring a clean dish";
			var size = _font.GetStringSize(text, HorizontalAlignment.Left, -1, 16);
			var at = new Vector2(-size.X / 2f, half + 16);
			DrawStringOutline(_font, at, text, HorizontalAlignment.Left, -1, 16, 5, Palette.Wall);
			DrawString(_font, at, text, HorizontalAlignment.Left, -1, 16, Palette.PatienceBad);
		}
	}
}
