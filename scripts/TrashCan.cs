using System.Linq;
using Godot;

[GlobalClass]
public partial class TrashCan : AnimatedSprite2D
{
    private MobManager _mobManager;

    private double _litTimer;

    public override void _Ready()
    {
        _mobManager = GetParent().GetNode<MobManager>("%MobManager");
        Play();
    }

    public override void _Process(double delta)
    {
        if (_mobManager.CurrentMobs.Count(mob => IsInstanceValid(mob) && mob.IsProtesting) /
            (float)_mobManager.CurrentMobs.Count(mob => IsInstanceValid(mob) && mob.Data.Faction == Faction.Protester) >
            0.5)
            if (_mobManager.CurrentMobs.Any(
                    mob => IsInstanceValid(mob) && mob.IsProtesting && mob.GlobalPosition.DistanceSquaredTo(GlobalPosition) < 50 * 50
                ))
                _litTimer = 10;

        _litTimer -= delta;
        Visible = _litTimer > 0;
    }
}