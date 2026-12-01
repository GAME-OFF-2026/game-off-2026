using Godot;

[GlobalClass]
public partial class PlayerActionButton : Button
{
    private PlayerActionData _action;
    private bool _isBonus;

    private TextureRect _textureRect;
    private TextureRect _plusIcon;
    private RichTextLabel _nameLabel;
    private RichTextLabel _usesLabel;

    private double _lifetime;

    public override void _Ready()
    {
        _textureRect = GetNode<TextureRect>("%Icon");
        _plusIcon = GetNode<TextureRect>("%PlusIcon");
        _nameLabel = GetNode<RichTextLabel>("%NameLabel");
        _usesLabel = GetNode<RichTextLabel>("%UsesLabel");
        MouseEntered += () =>
        {
            if (!Disabled)
                GameAudio.Play(this, "UI_Hoover");
        };
    }

    public void SetAction(PlayerActionData newAction, bool isBonus)
    {
        _action = newAction;
        _isBonus = isBonus;
        _textureRect.Texture = _action.Sprite;
        _usesLabel.Text = _action.Uses.ToString();
        _nameLabel.Text = Tr(_action.Name);
        _plusIcon.Visible = isBonus;
    }

    public override void _Process(double delta)
    {
        _lifetime += delta;

        if (_lifetime < 1.5 && Mathf.FloorToInt(10 * _lifetime) % 2 == 0)
            Modulate = new Color(1.5f, 1.5f, 1.5f);
        else
            Modulate = new Color(1, 1, 1);

        _usesLabel.Text = _isBonus ? "" : _action.Uses.ToString();
        Disabled = !_isBonus && _action.Uses <= 0;
        Visible = !Disabled;
    }
}