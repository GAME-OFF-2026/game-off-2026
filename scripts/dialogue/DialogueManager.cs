using Godot;
using Godot.Collections;

[GlobalClass]
public partial class DialogueManager : Node
{
    private readonly PackedScene _characterScene = GD.Load<PackedScene>("res://dialogue/character_sprite.tscn");

    [Export] private TimelineVariant _barBackground;
    [Export] private TimelineVariant _tvBackground;
    [Export] private TimelineVariant _tvPresenter;
    [Export] private TimelineVariant _bar;
    [Export] private TimelineVariant _barTv;
    [Export] private Dictionary<string, Color> _nameColors = new();

    private Control _tvFrame;
    private TextureRect _tvVideo;
    private TextureRect _barTexture;
    private TextureRect _barTvTexture;

    [Export] private Array<DialogueDay> _dialoguePerDay = [new(), new(), new(), new()];

    [Export] private double _charactersPerSecond = 75;

    private Control _namePanel;
    private RichTextLabel _speakerNameLabel;
    private RichTextLabel _dialogueTextLabel;
    private TextureRect _background;
    private Node _charactersParent;

    private int _dialogueLineIndex;
    private int _dialogueSubLineIndex;
    private int _displayedLineIndex = -1;
    private double _timeSinceDialogueDisplayed;
    private string _ambientSound;

    private DialogueData CurrentDialogue =>
        _dialoguePerDay.Count < 1
            ? null
            : _dialoguePerDay[Mathf.Clamp(GlobalState.Instance.Day, 0, _dialoguePerDay.Count - 1)]
                .GetVariant(GlobalState.Instance.Timeline);

    private DialogueLine CurrentLine =>
        CurrentDialogue == null || _dialogueLineIndex < 0 || _dialogueLineIndex >= CurrentDialogue.Lines.Count
            ? null
            : CurrentDialogue.Lines[_dialogueLineIndex];

    private string CurrentText => CurrentLine == null ? null : $"{CurrentDialogue.TranslationKey}{_dialogueLineIndex}.{_dialogueSubLineIndex}";

    public override void _Ready()
    {
        GameAudio.SetMixState(this, "Dialogue");
        _namePanel ??= GetNode<Control>("PanelContainer/NamePanel");
        _speakerNameLabel ??= _namePanel.GetNode<RichTextLabel>("SpeakerName");
        _dialogueTextLabel ??= GetNode<RichTextLabel>("PanelContainer/DialogueText");
        _background ??= GetNode<TextureRect>("Background");
        _tvVideo ??= GetNode<TextureRect>("TvVideo");
        _tvFrame ??= GetNode<Control>("TvFrame");
        _barTexture ??= GetNode<TextureRect>("Bar");
        _barTvTexture ??= GetNode<TextureRect>("BarTv");
        _charactersParent ??= GetNode("Characters");

        DisplayDialogue();
        if (GlobalState.Instance.Day == 0 && CurrentDialogue != null)
            GameAudio.Play(this, "UI_NewPlayer");
    }

    public override void _ExitTree()
    {
        GameAudio.StopVoice(this);
        if (_ambientSound != null)
            GameAudio.Stop(this, _ambientSound);
    }

    public override void _Process(double delta)
    {
        if (_displayedLineIndex != _dialogueLineIndex)
            DisplayDialogue();

        if (_dialogueTextLabel.VisibleRatio < 1)
        {
            _timeSinceDialogueDisplayed += delta;
            _dialogueTextLabel.VisibleCharacters = (int)(_charactersPerSecond * _timeSinceDialogueDisplayed);
            if (_dialogueTextLabel.VisibleRatio >= 1)
                GameAudio.StopVoice(this);
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("Click") && CurrentDialogue != null)
        {
            GameAudio.Play(this, "UI_Click");
            if (_dialogueTextLabel.VisibleRatio < 1)
            {
                _dialogueTextLabel.VisibleRatio = 1;
                GameAudio.StopVoice(this);
                return;
            }

            _dialogueSubLineIndex++;
            while (CurrentText != null && Tr(CurrentText) == CurrentText)
            {
                _dialogueLineIndex++;
                _dialogueSubLineIndex = 0;
            }

            if (_dialogueLineIndex >= CurrentDialogue.Lines.Count)
            {
                GlobalState.Instance.EndDialoguePhase();
                return;
            }

            if (_displayedLineIndex == _dialogueLineIndex)
                UpdateText();
            else
                DisplayDialogue();
        }
    }

    private void UpdateText()
    {
        _timeSinceDialogueDisplayed = 0;
        _dialogueTextLabel.VisibleRatio = 0;

        var textData = Tr(CurrentText);
        var separator = textData.IndexOf('|');
        _dialogueTextLabel.Text = separator >= 0 ? textData[(separator + 1)..] : textData;
        _namePanel.Visible = separator >= 0;

        if (separator >= 0)
        {
            var sb = new StyleBoxFlat();
            sb.BgColor = _nameColors[textData[..separator]];
            _namePanel.AddThemeStyleboxOverride("panel", sb);
        }

        _speakerNameLabel.Text = separator >= 0 ? textData[..separator] : "";

        if (string.IsNullOrWhiteSpace(_dialogueTextLabel.Text))
            GameAudio.StopVoice(this);
        else
            GameAudio.StartVoice(this);
    }

    private void DisplayDialogue()
    {
        if (CurrentDialogue == null)
            return;
        if (_dialogueLineIndex >= CurrentDialogue.Lines.Count)
            return;
        if (!IsInstanceValid(_namePanel))
        {
            GD.PrintErr("_namePanel invalid");
            return;
        }

        if (!IsInstanceValid(_speakerNameLabel))
        {
            GD.PrintErr("_speakerNameLabel invalid");
            return;
        }

        if (!IsInstanceValid(_dialogueTextLabel))
        {
            GD.PrintErr("_dialogueTextLabel invalid");
            return;
        }

        if (!IsInstanceValid(_background))
        {
            GD.PrintErr("_background invalid");
            return;
        }

        if (!IsInstanceValid(_tvVideo))
        {
            GD.PrintErr("_tvVideo invalid");
            return;
        }

        if (!IsInstanceValid(_tvFrame))
        {
            GD.PrintErr("_tvFrame invalid");
            return;
        }

        var line = CurrentLine;
        _background.Texture = GetBackground(line.Background, GlobalState.Instance.Timeline);
        _barTvTexture.Visible = line.Background == BackgroundType.Bar;
        _barTvTexture.Texture = _barTv.GetVariant(GlobalState.Instance.Timeline);

        _tvFrame.Visible = line.Background == BackgroundType.Tv;
        _tvVideo.Visible = line.Background == BackgroundType.Tv;
        if (line.TvVideo != null)
            _tvVideo.Texture = line.TvVideo;

        var ambientSound = line.Background switch
        {
            BackgroundType.Bar when _background.Texture != null && _background.IsVisibleInTree() => "AMB_Bar_LP",
            BackgroundType.Tv when _tvFrame.IsVisibleInTree() => "AMB_TV_LP",
            _ => null
        };
        if (ambientSound != _ambientSound)
        {
            if (_ambientSound != null)
                GameAudio.Stop(this, _ambientSound);
            _ambientSound = ambientSound;
            if (_ambientSound != null)
                GameAudio.Play(this, _ambientSound);
        }

        _barTexture.Visible = line.Background == BackgroundType.Bar;
        _barTexture.Texture = _bar.GetVariant(GlobalState.Instance.Timeline);

        foreach (var child in _charactersParent.GetChildren())
            child.QueueFree();

        foreach (var character in line.Characters)
        {
            var newSprite = _characterScene.Instantiate<TextureRect>();
            newSprite.Texture = character.GetCharacterBody();
            newSprite.GetNode<TextureRect>("Head").Texture = character.GetCharacterHead();
            newSprite.Scale = new Vector2(character.Scale, character.Scale);
            newSprite.Position = new Vector2(character.X, character.Y);
            newSprite.ZIndex = _barTexture.ZIndex + (character.BehindBar ? -1 : 1);
            _charactersParent.AddChild(newSprite);
        }

        UpdateText();
        _displayedLineIndex = _dialogueLineIndex;
    }

    private Texture2D GetBackground(BackgroundType type, FutureTimeline timeline) =>
        type switch
        {
            BackgroundType.Bar => _barBackground?.GetVariant(timeline),
            BackgroundType.Tv => _tvBackground?.GetVariant(timeline),
            _ => null
        };
}