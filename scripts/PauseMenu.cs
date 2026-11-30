using Godot;

[GlobalClass]
public partial class PauseMenu : Panel
{
    private GameManager _gameManager;

    public override void _Ready()
    {
        _gameManager = GetNode<GameManager>("%GameManager");
        var quit = GetNode<Button>("%QuitButton");
        GameAudio.BindButton(quit, "UI_Click");
        quit.Pressed += () => GlobalState.Instance.QuitToMenu();
    }

    public override void _Process(double delta)
    {
        if (Input.IsActionJustPressed("Pause"))
        {
            Visible = !Visible;
            _gameManager.PlayerPause = Visible;
        }
    }
}
