using System.Linq;
using Godot;

[GlobalClass]
public partial class Tutorial : Panel
{
    private GameManager _gameManager;
    private bool _started;
    private TutorialStep[] _steps;

    private TutorialStep CurrentStep =>
        GlobalState.Instance.TutorialStepIndex < _steps.Length ? _steps[GlobalState.Instance.TutorialStepIndex] : null;

    public override void _Ready()
    {
        _gameManager = GetNode<GameManager>("%GameManager");
        if (GlobalState.Instance.FoundEndings.Count > 0)
        {
            _gameManager.TutorialPause = false;
            QueueFree();
            return;
        }

        _steps = [.. GetChildren().OfType<TutorialStep>()];

        UpdateSteps();
    }

    public override void _Process(double delta)
    {
        Visible = CurrentStep?.IsTriggered() ?? false;
        CurrentStep?.SetActive(Visible);
        _gameManager.TutorialPause = Visible;
    }

    private void UpdateSteps()
    {
        foreach (var step in _steps)
            step.SetActive(false);
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event.IsActionPressed("Click"))
        {
            GameAudio.Play(this, "UI_Click");
            GlobalState.Instance.TutorialStepIndex++;
            if (GlobalState.Instance.TutorialStepIndex >= _steps.Length)
            {
                _gameManager.TutorialPause = false;
                QueueFree();
                return;
            }

            UpdateSteps();
        }
    }
}
