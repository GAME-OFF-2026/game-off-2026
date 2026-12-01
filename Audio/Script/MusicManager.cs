using Godot;

public partial class MusicManager : AudioStreamPlayer
{
	[Export] public AudioStream[] PhaseMusics;
	[Export] public float FadeOut = 1.5f;
	[Export] public float FadeIn = 2.0f;
	[Export] public float TutorialGain = 0.3f;
	[Export] public float DuckTime = 0.4f;
	[Export] public float StartBusVolumeDb = -6.0f; 

	private GameManager _gameManager;
	private int _currentPhase = -1;
	private Tween _phaseTween;
	private Tween _duckTween;
	private float _phaseGain = 1.0f;
	private float _duckGain = 1.0f;
	private bool _ducked;

	public override void _Ready()
	{
		int idx = AudioServer.GetBusIndex("Mus");
		if (idx >= 0)
			AudioServer.SetBusVolumeDb(idx, StartBusVolumeDb);
	}
	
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
		if (phase != _currentPhase)
		{
			_currentPhase = phase;
			PlayPhase(phase);
		}

		bool tuto = gm != null && gm.TutorialPause;
		if (tuto != _ducked)
		{
			_ducked = tuto;
			Duck(tuto ? TutorialGain : 1.0f);
		}
	}

	private void ApplyGain() => VolumeLinear = _phaseGain * _duckGain;

	private void Duck(float target)
	{
		_duckTween?.Kill();
		_duckTween = CreateTween();
		_duckTween.TweenMethod(Callable.From<float>(v => { _duckGain = v; ApplyGain(); }),
			_duckGain, target, DuckTime);
	}

	private bool IsValidPhase(int phase) =>
		phase >= 0 && phase < PhaseMusics.Length && PhaseMusics[phase] != null;

	private void PlayPhase(int phase)
	{
		_phaseTween?.Kill();
		_phaseTween = CreateTween();

		// Même morceau déjà en cours : on ne le relance pas
		if (Playing && IsValidPhase(phase) && PhaseMusics[phase] == Stream)
		{
			_phaseTween.TweenMethod(Callable.From<float>(v => { _phaseGain = v; ApplyGain(); }),
				_phaseGain, 1.0f, FadeIn);
			return;
		}

		if (Playing)
			_phaseTween.TweenMethod(Callable.From<float>(v => { _phaseGain = v; ApplyGain(); }),
				_phaseGain, 0.0f, FadeOut);

		_phaseTween.TweenCallback(Callable.From(() => StartPhase(phase)));
		_phaseTween.TweenMethod(Callable.From<float>(v => { _phaseGain = v; ApplyGain(); }),
			0.0f, 1.0f, FadeIn);
	}

	private void StartPhase(int phase)
	{
		if (phase < 0 || phase >= PhaseMusics.Length || PhaseMusics[phase] == null)
		{
			Stop();
			return;
		}

		Stream = PhaseMusics[phase];
		_phaseGain = 0.0f;
		ApplyGain();
		Play();
	}
}
