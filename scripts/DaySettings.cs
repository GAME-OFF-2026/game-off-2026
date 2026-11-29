using Godot;
using Godot.Collections;

[GlobalClass]
public partial class DaySettings : Resource
{
    [Export] public uint NeutralCount { get; private set; } = 50;
    [Export] public uint FascistCount { get; private set; } = 3;
    [Export] public uint NeutralSpawnPeriod { get; private set; } = 30;
    [Export] public uint FascistSpawnPeriod { get; private set; } = 60;
    [Export] public bool TearGas { get; private set; }
    [Export] public Array<PlayerActionData> Actions { get; private set; } = [];
}