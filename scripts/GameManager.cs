using System.Linq;
using Godot;

[GlobalClass]
public partial class GameManager : Node
{
    [Signal]
    public delegate void PhaseChangedEventHandler(GamePhase phase);

    [Export] private uint _protestPhaseDuration = 120;
    [Export] private uint _eveningPhaseDuration = 120;

    private MobManager _mobManager;
    private RichTextLabel _scoreText;

    public uint SetupPhaseSpent = 0;

    public bool TutorialPause;
    public bool PlayerPause;
    private bool _endPause;
    private string _mixState;
    public double PhaseCurrentTime { get; private set; }

    public GamePhase GamePhase { get; private set; }

    public double Score { get; private set; }
    public int ScoreFloored => Mathf.Max(0, Mathf.FloorToInt(Score));
    public int TotalScore => GlobalState.Instance.TotalScore + ScoreFloored;


    public uint SetupPhaseBudget => 8;
    public double SetupPhaseCompletion => SetupPhaseSpent / (float)SetupPhaseBudget;

    public void SetGamePhase(GamePhase newGamePhase)
    {
        PhaseCurrentTime = 0;

        GamePhase = newGamePhase;
        EmitSignalPhaseChanged(GamePhase);
    }

    public override void _Ready()
    {
        _mobManager = GetNode<MobManager>("%MobManager");

        _scoreText = GetNode<RichTextLabel>("%ScoreText");

        var backToTheFuture = GetNode<Button>("%BackToTheFutureButton");
        GameAudio.BindButton(backToTheFuture, "UI_Click");
        backToTheFuture.Pressed += EndGamePhase;

        GameAudio.Play(this, "AMB_Street_LP");
        UpdateAudioMix();

        PhaseChanged += phase =>
        {
            if (phase == GamePhase.Protest)
            {
                GameAudio.Play(this, "UI_Button_Team_Press");
                GetNode<NavigationRegion2D>("%ProtesterNavmesh").BakeNavigationPolygon();
                GetNode<NavigationRegion2D>("%NonProtesterNavmesh").BakeNavigationPolygon();
            }

            if (phase == GamePhase.End)
            {
                _endPause = true;

                GetNode<RichTextLabel>("%FinalScoreLabel").Text =
                    $"Today's score: {ScoreFloored}\nTotal score: {TotalScore}";
                GetNode<Control>("%EndScreen").Visible = true;
            }
        };

        SetGamePhase(GamePhase.Setup);
    }

    public override void _ExitTree()
    {
        GameAudio.Stop(this, "AMB_Street_LP");
    }

    private void EndGamePhase()
    {
        GlobalState.Instance.EndGamePhase(ScoreFloored);
    }

    public override void _Process(double delta)
    {
        UpdateAudioMix();
        if (TutorialPause || PlayerPause || _endPause)
        {
            GetTree().Paused = true;
            return;
        }

        GetTree().Paused = false;

        if (GamePhase == GamePhase.Setup)
        {
            if (SetupPhaseSpent >= SetupPhaseBudget)
                SetGamePhase(GamePhase.Protest);
            return;
        }

        Score += delta * _mobManager.CurrentMobs.Sum(mob => mob.IsProtesting ? mob.Motivation : 0);
        _scoreText.Text = $"Score: {ScoreFloored}";

        PhaseCurrentTime += delta;
        if (GamePhase == GamePhase.Protest)
        {
            if (PhaseCurrentTime > _protestPhaseDuration)
                SetGamePhase(GamePhase.Evening);
        }
        else if (GamePhase == GamePhase.Evening)
        {
            if (!_mobManager.CurrentMobs.Any(mob => mob.IsProtesting))
                SetGamePhase(GamePhase.End);
        }
    }


    private void UpdateAudioMix()
    {
        var state = (_endPause, PlayerPause, TutorialPause) switch
        {
            (true, _, _) => "EndScreen",
            (_, true, _) => "PauseMenu",
            (_, _, true) when GamePhase == GamePhase.Setup && GlobalState.Instance.Day == 0 => "Tuto",
            (_, _, true) => "GamePause",
            _ when GamePhase == GamePhase.Setup => "GameSetup",
            _ => "GameRun"
        };
        if (_mixState == state)
            return;

        _mixState = state;
        GameAudio.SetMixState(this, state);
    }

    public double ProtestPhaseCompletion()
    {
        if (GamePhase == GamePhase.Setup)
            return 0;
        if (GamePhase == GamePhase.Evening)
            return 1;

        if (_protestPhaseDuration == 0)
            return 1;

        return Mathf.Clamp(PhaseCurrentTime / _protestPhaseDuration, 0, 1);
    }

    public double EveningPhaseCompletion()
    {
        if (GamePhase is GamePhase.Setup or GamePhase.Protest)
            return 0;

        if (_eveningPhaseDuration == 0)
            return 1;

        return Mathf.Clamp(PhaseCurrentTime / _eveningPhaseDuration, 0, 1);
    }
}
