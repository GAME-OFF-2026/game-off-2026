using System.Collections.Generic;
using System.Linq;
using Godot;

[GlobalClass]
public partial class FascistStrategy : NeighbourBasedStrategy
{
    protected override Vector2 TickWithNeighbours(double delta, ICollection<Mob> protesters, ICollection<Mob> fascists, ICollection<Mob> neutrals)
    {
        if (fascists.Count == 0)
            return Mob.MobManager.CurrentMobs.Where(mob => IsInstanceValid(mob) && mob != Mob && mob.Data.Faction == Faction.Fascist)
                .MinBy(mob => mob.GlobalPosition.DistanceSquaredTo(Mob.GlobalPosition))
                ?.GlobalPosition ?? Mob.GlobalPosition;

        var nearestProtester = protesters.MinBy(mob => mob.GlobalPosition.DistanceSquaredTo(Mob.GlobalPosition));
        if (nearestProtester != null &&
            nearestProtester.GlobalPosition.DistanceSquaredTo(Mob.GlobalPosition) < 140 * 140)
            nearestProtester.MarkChargeThreat();

        foreach (var protester in protesters)
            if (protester.GlobalPosition.DistanceSquaredTo(Mob.GlobalPosition) < 40 * 40)
                protester.Damage(delta * Mob.Data.Dps);

        foreach (var placedItem in Mob.MobManager.PlacedItems)
            if (placedItem is Barricade barricade &&
                barricade.GlobalPosition.DistanceSquaredTo(Mob.GlobalPosition) < barricade.DamageRadius * barricade.DamageRadius)
                barricade.Health -= delta * Mob.Data.Dps;

        return nearestProtester?.GlobalPosition ?? new Vector2();
    }
}
