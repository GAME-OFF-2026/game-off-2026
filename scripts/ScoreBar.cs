using Godot;

[GlobalClass]
public partial class ScoreBar : TextureRect
{
    [Export] private Texture2D[] _textures = [];
    private GameManager _gameManager;
    private Control _marker;
    private Vector2 _top;
    private Vector2 _bottom;

    public override void _Ready()
    {
        _gameManager = GetNode<GameManager>("%GameManager");
        _marker = GetNode<Control>("%Marker");
        _top = GetNode<Marker2D>("%Top").Position - new Vector2(_marker.Size.X, _marker.Size.Y / 2);
        _bottom = GetNode<Marker2D>("%Bottom").Position - new Vector2(_marker.Size.X, _marker.Size.Y / 2);

        Texture = _textures[Mathf.Clamp(GlobalState.Instance.Day, 0, _textures.Length - 1)];
    }

    public override void _Process(double delta)
    {
        _marker.Position = _bottom.Lerp(_top, GlobalState.Instance.GetDayProgress(_gameManager.ScoreFloored));
    }
}