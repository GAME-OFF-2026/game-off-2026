using Godot;

[GlobalClass]
public partial class EndScreen : CanvasLayer
{
    private RichTextLabel _endingsLabel;
    private Button _quitButton;
    private double _elapsedTime;

    public override void _Ready()
    {
        GameAudio.SetMixState(this, "EndScreen");
        _endingsLabel = GetNode<RichTextLabel>("%EndingsLabel");
        _endingsLabel.Text = $"{GlobalState.Instance.FoundEndings.Count}/4 endings found";

        _quitButton = GetNode<Button>("%QuitButton");
        GameAudio.BindButton(_quitButton, "UI_Click");
        _quitButton.Pressed += () => GlobalState.Instance.QuitToMenu();
    }

    public override void _Process(double delta)
    {
        _elapsedTime += delta;

        _endingsLabel.Visible = _elapsedTime > 2;

        _quitButton.Visible = _elapsedTime > 4;
    }
}
