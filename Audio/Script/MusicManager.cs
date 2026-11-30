using Godot;

public partial class MusicManager : AudioStreamPlayer
{
	[Export] public AudioStream[] PhaseMusics;
	[Export] public float FadeOut = 1.5f;
	[Export] public float FadeIn = 2.0f;

	private GameManager _gameManager;
	private int _currentPhase = -1;
	private Tween _tween;

	public override void _Ready()
	{
		_gameManager = GetNode<GameManager>("%GameManager");
	}

	public override void _Process(double delta)
	{
        var phase = (int)_gameManager.GamePhase;
        if (phase == _currentPhase || phase >= PhaseMusics.Length)
            return;

		_currentPhase = phase;
		PlayPhase(phase);
	}

	private void PlayPhase(int phase)
	{
		_tween?.Kill();
		_tween = CreateTween();

		if (Playing)
			_tween.TweenProperty(this, "volume_linear", 0.0f, FadeOut);

		_tween.TweenCallback(Callable.From(() => StartPhase(phase)));
		_tween.TweenProperty(this, "volume_linear", 1.0f, FadeIn);
	}

	private void StartPhase(int phase)
	{
		if (phase < 0 || phase >= PhaseMusics.Length || PhaseMusics[phase] == null)
		{
			Stop();
			return;
		}

		Stream = PhaseMusics[phase];
		VolumeLinear = 0.0f;
		Play();
	}
}
