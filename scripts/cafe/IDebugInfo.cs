using Godot;

namespace Kopitiam;

/// <summary>
/// An agent the debug overlay can describe. Implementers join the "debug_info" group
/// in _Ready; DebugOverlay draws their text under them.
/// </summary>
public interface IDebugInfo
{
	public const string Group = "debug_info";

	/// <summary>One or more lines describing the current state.</summary>
	string DebugText { get; }

	/// <summary>Where the agent is still walking to, as global points. Empty if standing still.</summary>
	Vector2[] DebugPath => System.Array.Empty<Vector2>();
}
