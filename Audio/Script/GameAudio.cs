using Godot;

public static class GameAudio
{
    private static Node Manager(Node source) => source.GetTree()?.Root.GetNodeOrNull<Node>("AudioScene");

    public static void Play(Node source, StringName sound) =>
        Manager(source)?.Call("play_sound", sound);

    public static void PlayAt(Node source, StringName sound, Vector2 position) =>
        Manager(source)?.Call("play_sound", sound, position);

    public static void FollowLoop(Node source, StringName sound, Vector2 position) =>
        Manager(source)?.Call("follow_loop", sound, position);

    public static void Stop(Node source, StringName sound) =>
        Manager(source)?.Call("stop_sound", sound);

    public static void BindButton(BaseButton button, StringName pressedSound)
    {
        button.MouseEntered += () =>
        {
            if (!button.Disabled)
                Play(button, "UI_Button_Hover");
        };
        button.Pressed += () => Play(button, pressedSound);
    }
}
