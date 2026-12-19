using System.Collections.Generic;
using Godot;

namespace Kopitiam;

public enum TileKind { Wall, Floor, Counter, Station, Seat, Door, OrderSpot }

/// <summary>
/// The café floor plan: draws the room and owns the AStarGrid2D used for paths.
/// Cells are Vector2I grid coordinates; positions are local to this node.
/// </summary>
[GlobalClass]
public partial class CafeGrid : Node2D
{
	public const int TileSize = 64;

	// # wall   . floor   K counter
	// h seat   D door    o where customers stand to order (floor)
	// Stations are not in the map: each KitchenStation, IngredientShelf or Bin node claims its own cell with AddStation.
	private static readonly string[] Layout =
	{
		"############",
		"#..........#",
		"#..........#",
		"#KKKK.KK...#",
		"#.o........#",
		"#.....h.h.h#",
		"#......h.h.#",
		"#####D######",
	};

	/// <summary>Draws paths from the door to the order spot and each seat.</summary>
	[Export] public bool ShowDebugPaths { get; set; }

	public Vector2I Size { get; private set; }
	public Vector2I DoorCell { get; private set; }
	public Vector2I OrderCell { get; private set; }
	public IReadOnlyList<Vector2I> SeatCells => _seats;
	public IReadOnlyList<Vector2I> CounterCells => _counter;

	private readonly List<Vector2I> _seats = new();
	private readonly List<Vector2I> _counter = new();
	private readonly AStarGrid2D _astar = new();
	private readonly Dictionary<Vector2I, IInteractable> _interactables = new();
	private readonly HashSet<Vector2I> _stations = new();
	private bool _built;

	private Texture2D _seatIcon;
	private Texture2D _doorIcon;

	// Built on entering the tree (not in _Ready) so child nodes can use the layout in their own _Ready,
	// which Godot runs before the parent's.
	public override void _EnterTree()
	{
		if (_built)
			return;
		_built = true;

		_seatIcon = GD.Load<Texture2D>("res://assets/icons/seat.svg");
		_doorIcon = GD.Load<Texture2D>("res://assets/icons/door.svg");

		Size = new Vector2I(Layout[0].Length, Layout.Length);
		_astar.Region = new Rect2I(Vector2I.Zero, Size);
		_astar.CellSize = new Vector2(TileSize, TileSize);
		_astar.Offset = _astar.CellSize / 2; // point paths land on cell centres
		_astar.DiagonalMode = AStarGrid2D.DiagonalModeEnum.Never;
		_astar.Update();

		for (int y = 0; y < Size.Y; y++)
		{
			for (int x = 0; x < Size.X; x++)
			{
				var cell = new Vector2I(x, y);
				switch (TileAt(cell))
				{
					case '#':
						_astar.SetPointSolid(cell);
						break;
					case 'K':
						_counter.Add(cell);
						_astar.SetPointSolid(cell);
						break;
					case 'h':
						_seats.Add(cell);
						break;
					case 'D':
						DoorCell = cell;
						break;
					case 'o':
						OrderCell = cell;
						break;
				}
			}
		}

		QueueRedraw();
	}

	/// <summary>Marks a floor cell as a station: solid, and highlighted when the owner faces it.</summary>
	public void AddStation(Vector2I cell)
	{
		if (TileAt(cell) != '.')
			GD.PushWarning($"Station placed on {KindAt(cell)} at {cell}; stations belong on plain floor.");
		_stations.Add(cell);
		_astar.SetPointSolid(cell);
	}

	public void RemoveStation(Vector2I cell)
	{
		if (!_stations.Remove(cell))
			return;
		_astar.SetPointSolid(cell, TileAt(cell) is '#' or 'K');
	}

	/// <summary>Registers what the owner uses when facing this cell. Replaces anything already there.</summary>
	public void SetInteractable(Vector2I cell, IInteractable thing) => _interactables[cell] = thing;

	/// <summary>Removes a registration, but only if it still belongs to this thing.</summary>
	public void ClearInteractable(Vector2I cell, IInteractable thing)
	{
		if (_interactables.TryGetValue(cell, out var current) && current == thing)
			_interactables.Remove(cell);
	}

	public IInteractable InteractableAt(Vector2I cell) => _interactables.GetValueOrDefault(cell);

	public bool IsInside(Vector2I cell) => _astar.IsInBoundsv(cell);

	public bool IsWalkable(Vector2I cell) => IsInside(cell) && !_astar.IsPointSolid(cell);

	public Vector2 CellToLocal(Vector2I cell) => (Vector2)cell * TileSize + new Vector2(TileSize, TileSize) / 2;

	public Vector2I LocalToCell(Vector2 local) => (Vector2I)(local / TileSize).Floor();

	/// <summary>Cells from start to goal, both included. Empty if there is no path.</summary>
	public Godot.Collections.Array<Vector2I> FindPath(Vector2I from, Vector2I to) => _astar.GetIdPath(from, to);

	/// <summary>Cell centres (local to this node) from start to goal. Empty if there is no path.</summary>
	public Vector2[] FindPathPoints(Vector2I from, Vector2I to) => _astar.GetPointPath(from, to);

	/// <summary>What is on a cell. Anything outside the grid counts as wall.</summary>
	public TileKind KindAt(Vector2I cell)
	{
		if (!IsInside(cell))
			return TileKind.Wall;
		if (_stations.Contains(cell))
			return TileKind.Station;

		return TileAt(cell) switch
		{
			'#' => TileKind.Wall,
			'K' => TileKind.Counter,
			'h' => TileKind.Seat,
			'D' => TileKind.Door,
			'o' => TileKind.OrderSpot,
			_ => TileKind.Floor,
		};
	}

	private char TileAt(Vector2I cell) => Layout[cell.Y][cell.X];

	public override void _Draw()
	{
		var tile = new Vector2(TileSize, TileSize);
		var floorAlt = Palette.Floor.Lightened(0.05f);

		for (int y = 0; y < Size.Y; y++)
		{
			for (int x = 0; x < Size.X; x++)
			{
				var cell = new Vector2I(x, y);
				var rect = new Rect2((Vector2)cell * TileSize, tile);
				char c = TileAt(cell);

				if (c == '#')
				{
					DrawRect(rect, Palette.Wall);
					continue;
				}

				DrawRect(rect, (x + y) % 2 == 0 ? Palette.Floor : floorAlt);

				switch (c)
				{
					case 'K':
						DrawRect(rect.Grow(-4), Palette.Furniture);
						break;
					case 'h':
						DrawTextureRect(_seatIcon, rect.Grow(-8), false, Palette.Furniture);
						break;
					case 'D':
						DrawTextureRect(_doorIcon, rect.Grow(-4), false, Palette.Furniture);
						break;
				}
			}
		}

		if (ShowDebugPaths)
		{
			DrawDebugPath(DoorCell, OrderCell);
			foreach (var seat in _seats)
				DrawDebugPath(DoorCell, seat);
		}
	}

	private void DrawDebugPath(Vector2I from, Vector2I to)
	{
		var points = FindPathPoints(from, to);
		if (points.Length > 1)
			DrawPolyline(points, Palette.Customer, 3f);
	}
}
