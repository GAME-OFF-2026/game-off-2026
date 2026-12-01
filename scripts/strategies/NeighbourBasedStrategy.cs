using System.Collections.Generic;
using Godot;
using Godot.Collections;

public abstract partial class NeighbourBasedStrategy : MobStrategy
{
    private const float TickSeconds = 0.15f;

    [Export] public float ProtesterDetectionRange = 200;
    [Export] public float FascistDetectionRange = 300;

    private double _timeSinceLastUpdate;

    protected GameManager GameManager { get; private set; }

    public override void Init()
    {
        GameManager = Mob.GetNode<GameManager>("/root/Main/GameManager");
        _timeSinceLastUpdate = Utils.Rng.RandfRange(0, TickSeconds);
    }

    public sealed override Vector2? Tick(double delta)
    {
        var preTick = PreTick(delta);
        if (preTick.HasValue)
            return preTick.Value;

        _timeSinceLastUpdate += delta;

        if (_timeSinceLastUpdate > TickSeconds)
        {
            var numTicks = Mathf.FloorToInt(_timeSinceLastUpdate / TickSeconds);
            _timeSinceLastUpdate -= numTicks * TickSeconds;

            var protesters = new Array<Mob>();
            var fascists = new Array<Mob>();
            var neutrals = new Array<Mob>();

            foreach (var mob in Mob.MobManager.CurrentMobs)
            {
                if (mob == Mob || !IsInstanceValid(mob))
                    continue;

                if (mob.GlobalPosition.DistanceSquaredTo(Mob.GlobalPosition) <= ProtesterDetectionRange * ProtesterDetectionRange)
                    (mob.IsProtesting ? protesters : neutrals).Add(mob);

                if (mob.Data.Faction == Faction.Fascist &&
                    mob.GlobalPosition.DistanceSquaredTo(Mob.GlobalPosition) <= FascistDetectionRange * FascistDetectionRange)
                    fascists.Add(mob);
            }

            return TickWithNeighbours(numTicks * TickSeconds, protesters, fascists, neutrals);
        }

        return null;
    }

    protected virtual Vector2? PreTick(double delta) => null;

    protected abstract Vector2 TickWithNeighbours(double delta, ICollection<Mob> protesters, ICollection<Mob> fascists, ICollection<Mob> neutrals);
}