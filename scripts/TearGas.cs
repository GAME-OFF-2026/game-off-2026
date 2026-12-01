using Godot;

[GlobalClass]
public partial class TearGas : PlayerActionItem
{
    private MobManager _mobManager;
    private AnimatedSprite2D _sprite2D;

    public override void _Ready()
    {
        _mobManager = GetNode<MobManager>("/root/Main/MobManager");
        _sprite2D = GetNode<AnimatedSprite2D>("AnimatedSprite2D");
        _sprite2D.Play();
        _sprite2D.AnimationFinished += () => { _sprite2D.Play("loop"); };
    }

    public override void _Process(double delta)
    {
        base._Process(delta);
        foreach (var mob in _mobManager.CurrentMobs)
            if (mob.Data.Faction != Faction.Fascist && mob.GlobalPosition.DistanceSquaredTo(GlobalPosition) < 125 * 125)
            {
                mob.Damage(delta * 20);
                mob.MarkGasThreat();
            }
    }
}