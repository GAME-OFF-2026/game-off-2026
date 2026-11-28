using Godot;

[GlobalClass]
public partial class MainMenu : Control
{
	public override void _Ready()
	{
		GetNode<Button>("%NewGameButton").Pressed += () => GlobalState.Instance.StartNewGame();
		GetNode<Button>("%QuitButton").Pressed += () => GetTree().Quit();
		
		// English by default
		TranslationServer.SetLocale("en");
		OptionButton Language = GetNode<OptionButton>("%Language");
		Language.AddItem("ENGLISH");
		Language.SetItemMetadata(0, "en");
		Language.AddItem("FRANCAIS");
		Language.SetItemMetadata(1, "fr");
		Language.Select(0);
		Language.ItemSelected += OnLanguageSelected;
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
