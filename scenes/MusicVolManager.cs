using Godot;

public partial class MusicVolManager : HSlider
{
	public override void _Ready()
	{
		FocusMode = FocusModeEnum.None;

		var busIndex = AudioServer.GetBusIndex(MusicManager.UserBus);
		if (busIndex < 0)
		{
			Editable = false;
			GD.PushWarning($"Le curseur de musique est désactivé : bus {MusicManager.UserBus} introuvable.");
			return;
		}

		SetValueNoSignal(AudioServer.IsBusMute(busIndex)
			? 0.0
			: Mathf.DbToLinear(AudioServer.GetBusVolumeDb(busIndex)));
		ValueChanged += OnValueChanged;
	}

	private void OnValueChanged(double v)
	{
		var busIndex = AudioServer.GetBusIndex(MusicManager.UserBus);
		if (busIndex < 0)
			return;

		AudioServer.SetBusMute(busIndex, v <= 0.0);
		if (v > 0.0)
			AudioServer.SetBusVolumeDb(busIndex, Mathf.LinearToDb((float)v));
	}
}
