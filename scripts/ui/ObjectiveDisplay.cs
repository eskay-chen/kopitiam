using Godot;

namespace Kopitiam;

/// <summary>
/// One line at the top of the screen with the current goal (GameState.ObjectiveText),
/// such as "Win over Uncle Lim" then "Save for a hire".
/// Pulses when the goal changes, and briefly announces a newly unlocked recipe.
/// </summary>
[GlobalClass]
public partial class ObjectiveDisplay : CenterContainer
{
	private const float AnnounceTime = 4f;

	private Label _label;
	private PanelContainer _panel;
	private string _shown = "";
	private string _announcement;
	private float _announceTimer;

	public override void _Ready()
	{
		_panel = new PanelContainer();
		_panel.AddThemeStyleboxOverride("panel", Ui.PanelStyle(8));
		AddChild(_panel);

		_label = Ui.MakeLabel(size: 19);
		_panel.AddChild(_label);

		if (GameState.Instance != null)
			GameState.Instance.RecipeUnlocked += OnRecipeUnlocked;
	}

	public override void _ExitTree()
	{
		if (GameState.Instance != null)
			GameState.Instance.RecipeUnlocked -= OnRecipeUnlocked;
	}

	public override void _Process(double delta)
	{
		var state = GameState.Instance;
		if (state == null)
			return;

		string text;
		if (_announceTimer > 0f)
		{
			_announceTimer -= (float)delta;
			text = _announcement;
		}
		else
		{
			text = $"Goal: {state.ObjectiveText}";
		}

		if (text == _shown)
			return;

		// Only pulse when the goal itself moves on, not when its numbers tick up.
		bool newGoal = StripNumbers(text) != StripNumbers(_shown);
		_shown = text;
		_label.Text = text;
		_label.AddThemeColorOverride("font_color", _announceTimer > 0f ? Palette.Money : Palette.Text);
		if (newGoal)
			Pulse();
	}

	private void OnRecipeUnlocked(string recipeId, string personId)
	{
		var state = GameState.Instance;
		foreach (var (recipe, from) in state.Today.Unlocks)
		{
			if (recipe.Id != recipeId)
				continue;
			_announcement = $"{from.DisplayName} taught you {recipe.Output?.DisplayName}! Put it on tomorrow's menu.";
			_announceTimer = AnnounceTime;
		}
	}

	private void Pulse()
	{
		_panel.PivotOffset = _panel.Size / 2f;
		_panel.Scale = new Vector2(1.15f, 1.15f);
		_panel.CreateTween().TweenProperty(_panel, "scale", Vector2.One, 0.4)
			.SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
	}

	private static string StripNumbers(string text) => System.Text.RegularExpressions.Regex.Replace(text ?? "", @"\(.*\)", "");
}
