using Godot;

namespace Kopitiam;

/// <summary>Coin icon plus the current money from GameState, kept up to date.</summary>
[GlobalClass]
public partial class MoneyDisplay : HBoxContainer
{
	private Label _label;

	public override void _Ready()
	{
		AddThemeConstantOverride("separation", 8);

		AddChild(new TextureRect
		{
			Texture = GD.Load<Texture2D>("res://assets/icons/coin.svg"),
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			CustomMinimumSize = new Vector2(36, 36),
			Modulate = Palette.Money,
		});

		_label = new Label();
		_label.AddThemeFontSizeOverride("font_size", 30);
		_label.AddThemeColorOverride("font_color", Palette.Text);
		_label.AddThemeColorOverride("font_outline_color", Palette.Wall);
		_label.AddThemeConstantOverride("outline_size", 6);
		AddChild(_label);

		var state = GameState.Instance;
		if (state == null)
		{
			_label.Text = "-";
			return;
		}
		state.MoneyChanged += OnMoneyChanged;
		OnMoneyChanged(state.Money);
	}

	public override void _ExitTree()
	{
		if (GameState.Instance != null)
			GameState.Instance.MoneyChanged -= OnMoneyChanged;
	}

	private void OnMoneyChanged(int money) => _label.Text = money.ToString();
}
