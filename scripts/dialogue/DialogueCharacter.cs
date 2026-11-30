using Godot;

[GlobalClass]
public partial class DialogueCharacter : Resource
{
    [Export] public TimelineVariant[] Body { get; private set; } = [];
    [Export] public TimelineVariant[] Head { get; private set; } = [];
}