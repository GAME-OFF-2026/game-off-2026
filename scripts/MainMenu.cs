using Godot;

[GlobalClass]
public partial class MainMenu : Control
{
	public override void _Ready()
	{
		GameAudio.SetMixState(this, "MainMenu");
		GameAudio.Play(this, "AMB_Bar_LP");
		var newGame = GetNode<Button>("%NewGameButton");
		var quit = GetNode<Button>("%QuitButton");
		GameAudio.BindButton(newGame, "UI_Bouton_Play");
		GameAudio.BindButton(quit, "UI_Click");
		newGame.Pressed += () =>
		{
			GameAudio.Play(this, "UI_StartingGame");
			GlobalState.Instance.StartNewGame();
		};
		quit.Pressed += () => GetTree().Quit();
		
		// English by default
		TranslationServer.SetLocale("en");
		OptionButton Language = GetNode<OptionButton>("%Language");
		GameAudio.BindButton(Language, "UI_Click");
		Language.AddItem("ENGLISH");
		Language.SetItemMetadata(0, "en");
		Language.AddItem("FRANCAIS");
		Language.SetItemMetadata(1, "fr");
		Language.Select(0);
		Language.ItemSelected += OnLanguageSelected;
	}

	public override void _ExitTree()
	{
		GameAudio.Stop(this, "AMB_Bar_LP");
	}

	private void OnLanguageSelected(long index)
	{
		
		string locale = GetNode<OptionButton>("%Language").GetSelectedMetadata().AsString();
		var cfg = new ConfigFile();
		cfg.SetValue("general", "locale", locale);
		TranslationServer.SetLocale(locale);
		cfg.Save("user://settings.cfg");
	}
	
}
