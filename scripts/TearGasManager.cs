using System.Linq;
using Godot;

[GlobalClass]
public partial class TearGasManager : Node
{
    private PackedScene _tearGasScene = GD.Load<PackedScene>("res://mobs/tear_gas.tscn");

    private double _tearGasPeriod = 20;
    private double _timeSinceLastTearGas;

    private MobManager _mobManager;
    private GameManager _gameManager;

    public override void _Ready()
    {
        if (!GlobalState.Instance.DaySettings.TearGas)
        {
            QueueFree();
            return;
        }

        _mobManager = GetNode<MobManager>("%MobManager");
        _gameManager = GetNode<GameManager>("%GameManager");
    }

    public override void _Process(double delta)
    {
        if (_gameManager.GamePhase == GamePhase.Setup)
            return;

        _timeSinceLastTearGas += delta;
        if (_timeSinceLastTearGas >= _tearGasPeriod)
        {
            _timeSinceLastTearGas = 0;

            var biggestCluster = _mobManager.ProtesterClusters.MaxBy(c => c.Count);
            if (biggestCluster == null)
                return;

            var clusterCenter = new Vector2();
            foreach (var mob in biggestCluster)
                clusterCenter += mob.GlobalPosition / biggestCluster.Count;

            var newTearGas = _tearGasScene.Instantiate<PlayerActionItem>();
            newTearGas.GlobalPosition = clusterCenter;
            AddChild(newTearGas);
            newTearGas.IsPlaced = true;
            _mobManager.PlacedItems.Add(newTearGas);
            GameAudio.PlayAt(this, "SFX_Cops_Lacry", clusterCenter);
        }
    }
}
