using Godot;

public partial class MusicManager : AudioStreamPlayer
{
	[Export] public AudioStream[] PhaseMusics;
	[Export] public float FadeOut = 1.5f;
	[Export] public float FadeIn = 2.0f;

	private GameManager _gameManager;
	private int _currentPhase = -1;
	private Tween _phaseTween;

	private GameManager FindGameManager()
	{
		if (IsInstanceValid(_gameManager))
			return _gameManager;

		_gameManager = GetTree().CurrentScene?.GetNodeOrNull<GameManager>("%GameManager");
		return _gameManager;
	}

	public override void _Process(double delta)
	{
		var gm = FindGameManager();
		int phase = gm != null ? (int)gm.GamePhase : -1;
		if (phase == _currentPhase) return;

		_currentPhase = phase;
		PlayPhase(phase);
	}

	private bool IsValidPhase(int phase) =>
		phase >= 0 && phase < PhaseMusics.Length && PhaseMusics[phase] != null;

	private void PlayPhase(int phase)
	{
		_phaseTween?.Kill();
		_phaseTween = CreateTween();

		if (Playing && IsValidPhase(phase) && PhaseMusics[phase] == Stream)
		{
			_phaseTween.TweenProperty(this, "volume_linear", 1.0f, FadeIn);
			return;
		}

		if (Playing)
			_phaseTween.TweenProperty(this, "volume_linear", 0.0f, FadeOut);

		_phaseTween.TweenCallback(Callable.From(() => StartPhase(phase)));
		_phaseTween.TweenProperty(this, "volume_linear", 1.0f, FadeIn);
	}

	private void StartPhase(int phase)
	{
		if (!IsValidPhase(phase))
		{
			Stop();
			return;
		}

		Stream = PhaseMusics[phase];
		VolumeLinear = 0.0f;
		Play();
	}
}
