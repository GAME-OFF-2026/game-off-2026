using System.Collections.Generic;
using System.Linq;
using Godot;
using Godot.Collections;

public enum FutureTimeline
{
    Fascist = 0,
    Capitalist = 1,
    Liberal = 2,
    Leftist = 3
}

[GlobalClass]
public partial class GlobalState : Node
{
    private static readonly PackedScene MenuScene = GD.Load<PackedScene>("res://scenes/main_menu.tscn");
    private static readonly PackedScene DialogueScene = GD.Load<PackedScene>("res://scenes/dialogue.tscn");
    private static readonly PackedScene GameScene = GD.Load<PackedScene>("res://scenes/JeanMace.tscn");
    private static readonly PackedScene EndScene = GD.Load<PackedScene>("res://scenes/end_screen.tscn");

    private readonly Array<Array<int>> _scoreThresholds = [[2500], [6000, 8000], [10000, 12500, 15000]];
    private readonly Array<int> _scores = [];
    public readonly HashSet<FutureTimeline> FoundEndings = [];

    [Export] private Array<DaySettings> _daySettings =
    [
        GD.Load("res://day_settings/day1.tres") as DaySettings,
        GD.Load("res://day_settings/day2.tres") as DaySettings,
        GD.Load("res://day_settings/day3.tres") as DaySettings
    ];

    public uint TutorialStepIndex;

    private bool _isSwitchingScene;

    public static GlobalState Instance { get; private set; }

    public FutureTimeline Timeline => GetTimeline(_scoreThresholds, Day, TotalScore);

    public Array<int> CurrentScoreThresholds => Day >= 0 && Day < _scoreThresholds.Count ? _scoreThresholds[Day] : null;

    public int Day => _scores.Count;

    public int TotalScore => _scores.Sum();

    public DaySettings DaySettings => Day >= 0 && Day < _daySettings.Count ? _daySettings[Day] : null;

    public double GetDayProgress(int score)
    {
        if (Day < 0 || Day >= _scoreThresholds.Count)
            return 0;

        var thresholds = _scoreThresholds[Day];

        score += TotalScore;

        for (var i = 0; i <= thresholds.Count; i++)
            if (i == thresholds.Count || score < thresholds[i])
            {
                var prevPoint = i > 0 ? thresholds[i - 1] : 0;
                var nextPoint = i < thresholds.Count
                    ? thresholds[i]
                    : 2 * thresholds[i - 1];
                var progressToNext = Mathf.InverseLerp(prevPoint, nextPoint, score);
                var totalProgress = (i + progressToNext) / (thresholds.Count + 1);
                return totalProgress;
            }

        return 1;
    }

    public override void _Ready()
    {
        if (IsInstanceValid(Instance))
            GD.PrintErr("GlobalState instantiated twice");

        Instance = this;

        GetTree().SceneChanged += () =>
        {
            _isSwitchingScene = false;
            GetTree().SetPause(false);
        };
    }

    public void StartNewGame()
    {
        _scores.Clear();

        SwitchToScene(DialogueScene);
    }

    public void QuitToMenu()
    {
        _scores.Clear();
        GameAudio.Stop(this, "p1");

        SwitchToScene(MenuScene);
    }

    public void EndGamePhase(int finalScore)
    {
        _scores.Add(finalScore);
        SwitchToScene(DialogueScene);
    }

    public void EndDialoguePhase()
    {
        if (Day >= 3)
        {
            FoundEndings.Add(Timeline);
            SwitchToScene(EndScene);
            return;
        }

        SwitchToScene(GameScene);
    }

    private void SwitchToScene(PackedScene scene)
    {
        if (_isSwitchingScene)
        {
            GD.PrintErr("SwitchToScene call discarded: ", scene);
            return;
        }

        _isSwitchingScene = true;
        GetTree().ChangeSceneToPacked(scene);
    }

    private static FutureTimeline GetTimeline(Array<Array<int>> dayThresholds, int day, int score)
    {
        if (day < 1 || day > dayThresholds.Count)
            return FutureTimeline.Fascist;

        var thresholds = dayThresholds[day - 1];

        for (var i = 0; i < thresholds.Count; i++)
            if (score < thresholds[i])
                return (FutureTimeline)i;

        return (FutureTimeline)thresholds.Count;
    }
}
