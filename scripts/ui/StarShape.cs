using Godot;

namespace Kopitiam;

/// <summary>A five-pointed star outline for DrawColoredPolygon, used for the rating.</summary>
public static class StarShape
{
	public static Vector2[] Points(Vector2 centre, float radius)
	{
		var points = new Vector2[10];
		for (int i = 0; i < 10; i++)
		{
			float r = i % 2 == 0 ? radius : radius * 0.45f;
			float angle = -Mathf.Pi / 2f + i * Mathf.Pi / 5f;
			points[i] = centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r;
		}
		return points;
	}
}
